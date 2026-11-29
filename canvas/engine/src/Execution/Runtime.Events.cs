// Événements de l'UI, chacun une action (un lot publié à la fin). Cible : contrôle ou propriété, avec l'instance de composant et
// les identités des lignes des galeries qui l'englobent, de l'externe à l'interne (cmpA/txtNom.Text#@3, btnOk#@3) ; galerie
// seule : sa ligne (galItems#@3). Renvoient l'erreur, null si tout va bien
using System.Globalization;
using Microsoft.PowerFx.Types;
using PpCanvas.Model;
using PpCanvas.Typing;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    // Action de l'UI en cours : une seule fin d'action, après elle
    bool _acting;

    // Saisie seule, sans OnChange (frappe dans un champ) : sortie d'un contrôle de saisie (Text, Value, Checked, SelectedDate…)
    public Task<string?> InputAsync(string target, FormulaValue value) => ActAsync(target, true, async (e, property) =>
    {
        // Saisie d'une sortie sans entrée associée : la recherche d'un ComboBox (`SearchText`, gardée après fermeture)
        var search = e.Control == "Classic/ComboBox" && property == "SearchText";
        if (e.Control == null || !(search || Inputs.TryGetValue(e.Control, out var io) && io.Output == property) || PropertyType(e, property) is not { } type)
            return Error(T($"{target} : pas la sortie d'un contrôle de saisie"), null);
        if (await InFormViewAsync(e)) return FormulaValue.New(true);
        await SetInputAsync(e, property, await KeyAsync(e, property), Coerce(FromInput(value, type), type));
        return FormulaValue.New(true);
    });

    // Saisie validée (Entrée, sortie du champ) : OnChange (OnCheck / OnUncheck pour une sortie booléenne), seulement si la sortie
    // a changé depuis le dernier OnChange, ou depuis l'entrée (vérifié dans Power Apps)
    public Task<string?> ChangeAsync(string target) => ActAsync(target, false, async (e, _) =>
    {
        if (e.Control == null || !Inputs.TryGetValue(e.Control, out var io) || PropertyType(e, io.Output) is not { } type)
            return await ChangeAsync(e, FormulaValue.NewBlank());
        if (await InFormViewAsync(e)) return FormulaValue.New(true);
        var key = await KeyAsync(e, io.Output);
        var value = await PropertyAsync(e, io.Output, type);
        var text = Canonical(value);
        var last = _committed.TryGetValue(key, out var committed) ? committed
            : await EntryAsync(e, io.Output) is { } entry ? Canonical(Coerce(entry, type)) : null;
        if (text == last) return FormulaValue.New(true);
        _committed[key] = text;
        return await ChangeAsync(e, value);
    });

    // Fichiers d'un contrôle de dépôt, chacun (nom, URI appres://) : AddMedia prend le dernier (Media, FileName) puis joue
    // OnChange ; Attachments prend la liste entière (Attachments, dans l'ordre) puis joue OnAddFile si un fichier est
    // apparu, OnUndoRemoveFile si une pièce enregistrée (d'Items) revient, OnRemoveFile si un a disparu (le × : retiré sans
    // confirmation, relevé)
    // Codes lus par un lecteur de codes-barres (l'UI scanne avec la caméra du navigateur, écart assumé : le player web ne scanne
    // pas) : BarcodeReader écrit Barcodes (Value, Type de chaque code), puis OnScan et OnChange (doc Microsoft) ; aucun code :
    // scan annulé, OnCancel. Barcode (legacy, sans événement) : Text, le dernier code lu
    public Task<string?> ScanAsync(string target, IReadOnlyList<(string Value, string Type)> codes) => ActAsync(target, false, async (e, _) =>
    {
        if (e.Control is not ("BarcodeReader" or "Barcode")) return Error(T($"{target} : pas un lecteur de codes-barres"), null);
        if (await InFormViewAsync(e)) return FormulaValue.New(true);
        if (e.Control == "Barcode")
        {
            if (codes.Count > 0) await SetInputAsync(e, "Text", await KeyAsync(e, "Text"), FormulaValue.New(codes[^1].Value));
            return FormulaValue.New(true);
        }
        if (codes.Count == 0) return await RunAsync(e, "OnCancel");
        var record = Types.BarcodesType.ToRecord();
        var rows = codes.Select(c => FormulaValue.NewRecordFromFields(record, new NamedValue("Value", FormulaValue.New(c.Value)), new NamedValue("Type", FormulaValue.New(c.Type))));
        await SetInputAsync(e, "Barcodes", await KeyAsync(e, "Barcodes"), FormulaValue.NewTable(record, rows));
        return await RunAsync(e, "OnScan") is ErrorValue error ? error : await RunAsync(e, "OnChange");
    });

    // Écran ouvert depuis le panneau de l'hôte : Navigate sans transition, comme le ferait l'app
    public Task<string?> NavigateAsync(string screen) => ActAsync(screen, false, async (e, _) =>
        e.Kind != ElementKind.Screen ? Error(T($"{screen} : pas un écran"), null)
            : await EvalAsync(null, $"Navigate('{e.Name.Replace("'", "''")}')", true, null));

    // Enregistrement d'un Microphone (l'UI enregistre avec le micro du navigateur) : sans audio, il démarre (OnStart) ; avec,
    // il s'arrête : Audio (data URI, WebM au player web, relevé), puis OnStop
    public Task<string?> RecordAsync(string target, string? audio) => ActAsync(target, false, async (e, _) =>
    {
        if (e.Control != "Microphone") return Error(T($"{target} : pas un microphone"), null);
        if (audio == null) return await RunAsync(e, "OnStart");
        await SetInputAsync(e, "Audio", await KeyAsync(e, "Audio"), FormulaValue.New(audio));
        return await RunAsync(e, "OnStop");
    });

    // Flux d'une caméra (relevé : `Stream` une image PNG par `StreamRate` millisecondes, `OnStream` à chaque image) ; la
    // liste des caméras du navigateur arrive avec la première (`AvailableDevices` : Name = libellé, Id = index)
    public Task<string?> StreamAsync(string target, string value, IReadOnlyList<(string Name, string Id)>? devices) => ActAsync(target, false, async (e, _) =>
    {
        if (e.Control != "Camera") return Error(T($"{target} : pas une caméra"), null);
        if (devices is { Count: > 0 } && PropertyType(e, "AvailableDevices") is TableType table)
        {
            var record = table.ToRecord();
            await SetInputAsync(e, "AvailableDevices", await KeyAsync(e, "AvailableDevices"), FormulaValue.NewTable(record,
                devices.Select(d => FormulaValue.NewRecordFromFields(record,
                    new NamedValue("Name", FormulaValue.New(d.Name)), new NamedValue("Id", FormulaValue.New(d.Id))))));
        }
        await SetInputAsync(e, "Stream", await KeyAsync(e, "Stream"), FormulaValue.New(value));
        return await RunAsync(e, "OnStream");
    });

    // Position et état du suivi d'un contrôle Geolocation (l'UI suit la position du navigateur, écart assumé : le player web
    // échoue) : les sorties données (latitude, isTracking, trackingStatus…), converties à leur type ; aucune autre n'est écrite
    public Task<string?> LocateAsync(string target, IReadOnlyDictionary<string, FormulaValue> values) => ActAsync(target, false, async (e, _) =>
    {
        if (e.Control != "Geolocation") return Error(T($"{target} : pas un contrôle de géolocalisation"), null);
        foreach (var (property, value) in values)
            if (GeoOutputs.ContainsKey(property) && PropertyType(e, property) is { } type)
                await SetInputAsync(e, property, await KeyAsync(e, property), Coerce(FromInput(value, type), type));
        return FormulaValue.New(true);
    });

    public Task<string?> FilesAsync(string target, IReadOnlyList<(string Name, string Value)> files) => ActAsync(target, false, async (e, _) =>
    {
        if (await InFormViewAsync(e)) return FormulaValue.New(true);
        // Caméra : un clic prend la photo (data URI PNG, relevé ; vide sans flux), puis OnSelect
        if (e.Control == "Camera")
        {
            await SetInputAsync(e, "Photo", await KeyAsync(e, "Photo"), FormulaValue.New(files.Count > 0 ? files[^1].Value : ""));
            return await RunAsync(e, "OnSelect");
        }
        // Stylet : le dessin en data URI PNG à la taille du contrôle (relevé), après chaque trait ; aucun événement
        if (e.Control == "PenInput")
        {
            await SetInputAsync(e, "Image", await KeyAsync(e, "Image"), FormulaValue.New(files.Count > 0 ? files[^1].Value : ""));
            return FormulaValue.New(true);
        }
        // Stylet natif : capture validée (data URI PNG) → Result, Status « ok » ; aucun fichier : annulée, Result vide, Status
        // « cancelled » (forme d'après la doc des sorties) ; aucun événement
        if (e.Control == "NativePenInput")
        {
            var ok = files.Count > 0;
            await SetInputAsync(e, "Result", await KeyAsync(e, "Result"), FormulaValue.New(ok ? files[^1].Value : ""));
            await SetInputAsync(e, "Status", await KeyAsync(e, "Status"), FormulaValue.New(ok ? "ok" : "cancelled"));
            await SetInputAsync(e, "ErrorCode", await KeyAsync(e, "ErrorCode"), FormulaValue.New(""));
            return FormulaValue.New(true);
        }
        if (e.Control == "AddMedia")
        {
            if (files.Count == 0) return FormulaValue.New(true);
            var (name, value) = files[^1];
            await SetInputAsync(e, "Media", await KeyAsync(e, "Media"), FormulaValue.New(value));
            await SetInputAsync(e, "FileName", await KeyAsync(e, "FileName"), FormulaValue.New(name));
            return await RunAsync(e, "OnChange");
        }
        if (e.Control == "Attachments" || e.Control == "ModernAttachments") return await AttachmentsAsync(e, target, files);
        return Error(T($"{target} : pas un dépôt de fichiers"), null);
    });

    // Pièces jointes (contrôle classique et moderne) : le front envoie la liste entière, dans l'ordre ; le retour compare
    // l'avant et l'après pour OnAddFile, OnRemoveFile et OnUndoRemoveFile
    async Task<FormulaValue> AttachmentsAsync(Element e, string target, IReadOnlyList<(string Name, string Value)> files)
    {
        if (e.Control == "ModernAttachments") return await ModernAttachmentsAsync(e, target, files);
        if (PropertyType(e, "Attachments") is not TableType type) return Error(T($"{target} : pas un dépôt de fichiers"), null);
        var before = (await PropertyAsync(e, "Attachments", type) as TableValue)?.Rows
            .Select(r => r.IsValue && r.Value.GetField("Value") is StringValue s ? s.Value : null).ToHashSet() ?? [];
        var record = type.ToRecord();
        var rows = files.Select(f => FormulaValue.NewRecordFromFields(record, new NamedValue("Name", FormulaValue.New(f.Name)), new NamedValue("Value", FormulaValue.New(f.Value))));
        await SetInputAsync(e, "Attachments", await KeyAsync(e, "Attachments"), FormulaValue.NewTable(record, rows));
        var after = files.Select(f => f.Value).ToHashSet();
        // Pièce enregistrée (venue d'Items) qui revient : retrait annulé (« Undo remove » au player)
        var saved = (await EntryAsync(e, "Attachments") as TableValue)?.Rows
            .Select(r => r.IsValue && r.Value.GetField("Value") is StringValue s ? s.Value : null).ToHashSet() ?? [];
        var back = after.Except(before).ToList();
        if (back.Any(v => !saved.Contains(v)) && await RunAsync(e, "OnAddFile") is ErrorValue error) return error;
        if (back.Any(saved.Contains) && await RunAsync(e, "OnUndoRemoveFile") is ErrorValue undoError) return undoError;
        return before.Except(after).Any() ? await RunAsync(e, "OnRemoveFile") : FormulaValue.New(true);
    }

    // Pièces jointes modernes (relevé) : `Name` reste vide sur un fichier déposé (JSON de la ligne : {"Value":"appres://
    // blobmanager/…"}), et garde celui que porte `Items` pour une pièce venue de là ; au-delà de `MaxAttachments`, les
    // fichiers en trop sont refusés, `LastError` porte le message, le nom du premier refusé et `Kind` 11, puis `OnError`
    async Task<FormulaValue> ModernAttachmentsAsync(Element e, string target, IReadOnlyList<(string Name, string Value)> files)
    {
        if (PropertyType(e, "Attachments") is not TableType type) return Error(T($"{target} : pas un dépôt de fichiers"), null);
        var current = (await PropertyAsync(e, "Attachments", type) as TableValue)?.Rows
            .Where(r => r.IsValue).Select(r => Text(r.Value, "Value")).ToList() ?? [];
        var saved = (await EntryAsync(e, "Attachments") as TableValue)?.Rows.Where(r => r.IsValue).Select(r => r.Value).ToList() ?? [];
        var max = (int)(PropertyType(e, "MaxAttachments") is NumberType number ? (await PropertyAsync(e, "MaxAttachments", number))?.ToObject() as double? ?? 10 : 10);
        var kept = files.Take(Math.Max(0, max)).ToList();
        var refused = files.Skip(kept.Count).ToList();
        var record = type.ToRecord();
        var rows = kept.Select(f => FormulaValue.NewRecordFromFields(record,
            new NamedValue("Name", saved.FirstOrDefault(r => Text(r, "Value") == f.Value)?.GetField("Name") ?? FormulaValue.New("")),
            new NamedValue("Value", FormulaValue.New(f.Value))));
        await SetInputAsync(e, "Attachments", await KeyAsync(e, "Attachments"), FormulaValue.NewTable(record, rows));
        if (refused.Count > 0)
        {
            await SetInputAsync(e, "LastError", await KeyAsync(e, "LastError"), FormulaValue.NewRecordFromFields(Types.AttachmentErrorType,
                new NamedValue("Message", FormulaValue.New(T($"Le nombre maximal de pièces jointes a été atteint."))),
                new NamedValue("Source", FormulaValue.New(refused[0].Name)),
                new NamedValue("Kind", FormulaValue.New(11d))));
            return await RunAsync(e, "OnError");
        }
        var after = kept.Select(f => f.Value).ToHashSet();
        var back = after.Except(current).ToList();
        if (back.Any(v => saved.All(r => Text(r, "Value") != v)) && await RunAsync(e, "OnAddFile") is ErrorValue error) return error;
        if (back.Any(v => saved.Any(r => Text(r, "Value") == v)) && await RunAsync(e, "OnUndoRemoveFile") is ErrorValue undoError) return undoError;
        return current.Except(after).Any() ? await RunAsync(e, "OnRemoveFile") : FormulaValue.New(true);
    }

    // Texte d'un champ d'un enregistrement (vide s'il manque)
    static string Text(RecordValue record, string field) =>
        record.Type.FieldNames.Contains(field) && record.GetField(field) is StringValue s ? s.Value : "";

    // Choix dans une liste (DropDown, ComboBox…) : lignes de Items désignées par leur identité (Selected : la première ;
    // SelectedItems pour une liste à choix multiple), puis OnChange si la sélection a changé
    public Task<string?> PickAsync(string target, IReadOnlyList<string> ids) => ActAsync(target, false, true, async (e, _) =>
    {
        if (Checks(e))
        {
            var rows = await LinesAsync(e);
            if (ids.FirstOrDefault(id => rows.IndexOf(id) == 0) is { } absent) return Error(T($"{target} : ligne {absent} introuvable"), null);
            var changed = await CheckAsync(e, ids);
            // Table OneGrid : OnSelect, seulement quand la sélection compte une ligne (relevé, code du player)
            if (e.Control == "Table") return (await CheckedIdsAsync(e)).Length == 1 ? await RunAsync(e, "OnSelect") : FormulaValue.New(true);
            // Galerie de cartes : chaque clic joue OnSelect (même carte ou choix déjà fait compris), puis OnChange si la
            // sélection a changé (relevé : select=1 change=1, re-clic select=2 change=1, autre carte select=3 change=2)
            if (e.Control == "ModernCardGallery" && await RunAsync(e, "OnSelect") is ErrorValue selectError) return selectError;
            return changed ? await RunAsync(e, "OnChange") : FormulaValue.New(true);
        }
        if (e.Control == null || !Selections.TryGetValue(e.Control, out var list)) return Error(T($"{target} : pas une liste"), null);
        if (await InFormViewAsync(e)) return FormulaValue.New(true);
        var lines = await LinesAsync(e);
        if (ids.FirstOrDefault(id => lines.IndexOf(id) == 0) is { } missing) return Error(T($"{target} : ligne {missing} introuvable"), null);
        var records = ids.Select(id => lines.Records[lines.IndexOf(id) - 1]).ToList();
        var (property, other) = list.Kind == Pick.Table || Multiple(e) ? ("SelectedItems", "Selected") : ("Selected", "SelectedItems");
        if (PropertyType(e, property) is not { } type) return Error(T($"{target}.{property} : propriété inconnue"), null);
        var before = await SelectedIdsAsync(e);
        var otherKey = await KeyAsync(e, other);
        if (_overrides.ContainsKey(otherKey)) RemoveInput(otherKey);
        var key = await KeyAsync(e, property);
        _overrides[key] = type is TableType table ? FormulaValue.NewTable(table.ToRecord(), records.Select(r => Conform(r, table.ToRecord())))
            : records.Count > 0 ? Coerce(records[0], type) : FormulaValue.NewBlank(type);
        InputChanged(key);
        // Toolbar : chaque clic d'un bouton joue OnSelect, même ligne ou non (relevé : Self.Selected.ItemKey)
        if (e.Control == "Toolbar") return await RunAsync(e, "OnSelect");
        return (await SelectedIdsAsync(e)).SequenceEqual(before) ? FormulaValue.New(true) : await RunAsync(e, "OnChange");
    });

    // Type d'une propriété de l'élément, lisible en formule ou non ; null si elle n'existe pas
    FormulaType? PropertyType(Element e, string property) =>
        _types.Properties.TryGetValue(e.Name, out var type) && type.FieldNames.Contains(property) ? type.GetFieldType(property) : null;

    // Clic : OnSelect du contrôle, qui sélectionne sa ligne ; galerie : sélectionne la ligne, puis son OnSelect
    public Task<string?> SelectAsync(string target) => ActAsync(target, false, (e, _) => SelectAsync(e, null, null));

    // rowless : la cible est le contrôle lui-même, même galerie (pick, sort), sans ligne
    Task<string?> ActAsync(string target, bool withProperty, Func<Element, string, Task<FormulaValue>> action) => ActAsync(target, withProperty, false, action);

    async Task<string?> ActAsync(string target, bool withProperty, bool rowless, Func<Element, string, Task<FormulaValue>> action)
    {
        if (Target(target, withProperty, rowless) is not { } t) return T($"{target} : cible inconnue");
        FormulaValue result = FormulaValue.New(true);
        bool found;
        _acting = true;
        _overflow = false;
        _actionEvaluations = 0;
        try { found = await InRowsAsync(t.Rows, t.Instances, async () => result = await action(t.Element, t.Property)); }
        finally { _acting = false; }
        await SettleAsync();
        return !found ? T($"{target} : ligne introuvable") : result is ErrorValue error ? Errors(error) : null;
    }

    // Date saisie en texte ISO (l'UI n'envoie que du texte, des nombres et des booléens)
    static FormulaValue FromInput(FormulaValue value, FormulaType type) =>
        value is StringValue s && DateTime.TryParse(s.Value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date)
            ? type == FormulaType.Date ? FormulaValue.NewDateOnly(date.Date) : type == FormulaType.DateTime ? FormulaValue.New(date) : value
            : value;

    // Élément, propriété, instance et lignes d'une cible ; null si elle ne désigne rien
    (Element Element, string Property, (Element, string)[] Rows, Element[] Instances)? Target(string target, bool withProperty, bool rowless = false)
    {
        var hash = target.IndexOf('#');
        var head = hash < 0 ? target : target[..hash];
        string[] ids = hash < 0 ? [] : target[(hash + 1)..].Split('#');
        Element? instance = null;
        if (head.IndexOf('/') is var slash and >= 0)
        {
            if (!_elements.TryGetValue(head[..slash], out instance)) return null;
            head = head[(slash + 1)..];
        }
        var dot = head.IndexOf('.');
        if (withProperty != dot >= 0) return null;
        var (name, property) = dot < 0 ? (head, "") : (head[..dot], head[(dot + 1)..]);
        if (!_elements.TryGetValue(name, out var e) || InDefinition(e) != (instance != null)
            || instance != null && Definition(instance)?.Name != e.Screen) return null;
        // Galeries englobantes : propriété, ou contrôle (galerie : la sienne d'abord), puis celles de l'instance, de l'interne à
        // l'externe (hors de l'instance : Enclosing ne les voit pas encore)
        var inner = withProperty || rowless || !IsGallery(e) ? Enclosing(e, property) : Outers(e);
        var galleries = inner.Concat(instance == null ? [] : Enclosing(instance, "")).Reverse().ToList();
        if (galleries.Count != ids.Length) return null;
        return (e, property, [.. galleries.Zip(ids)], instance == null ? [] : [instance]);
    }

    IEnumerable<Element> Outers(Element g)
    {
        for (Element? x = g; x != null; x = OuterGallery(x)) yield return x;
    }
}
