// Description WADL d'un connecteur, telle que Studio l'enregistre dans le .msapr (WadlMetadata.WadlXml d'une source
// ServiceInfo) : types JSON (grammars/jsonTypes), opérations (resources), paramètres fixés par l'hôte (template : connectionId),
// absents des appels et remplis à l'exécution. Corps binaire (application/octet-stream : photo…) : un paramètre « body ».
using System.Xml.Linq;
using PpCanvas.Model;

namespace PpCanvas.Loading;

static class Wadl
{
    public static Connector Read(string name, string api, string xml)
    {
        var root = XDocument.Parse(xml).Root!;
        var types = new Dictionary<string, WadlType>(StringComparer.Ordinal);
        foreach (var t in Children(Child(Child(root, "grammars"), "jsonTypes")))
            if (Attr(t, "name") is { } typeName) types[typeName] = Type(t);

        var hidden = Descendants(Child(root, "template"), "modifyParams").Where(m => Attr(m, "attribute") == "fixed")
            .Select(m => Attr(m, "name")).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var resources = Child(root, "resources");
        var operations = new List<Operation>();
        foreach (var resource in Children(resources, "resource"))
            foreach (var method in Children(resource, "method"))
            {
                var request = Child(method, "request");
                var body = Child(request, "representation");
                var binary = body != null && Attr(body, "mediaType") == "application/octet-stream";
                if (body != null && !binary && Attr(body, "mediaType") != "application/json") continue;
                var parameters = Children(resource, "param").Concat(Children(request, "param")).Concat(Children(body, "param"))
                    .Where(p => Attr(p, "name") is { } n && !hidden.Contains(n))
                    .Select(p => new OperationParam(Attr(p, "name")!, Attr(p, "style") switch
                    {
                        "template" => ParamLocation.Path,
                        "header" => ParamLocation.Header,
                        "plain" => ParamLocation.Body,
                        _ => ParamLocation.Query,
                    }, ParamType(Attr(p, "type")),
                        // Corps binaire : son Content-Type a un défaut (image/jpeg), il devient optionnel
                        Attr(p, "required") == "true" && !(binary && Attr(p, "default") != null), Attr(p, "default")))
                    .ToList();
                // Corps binaire : un paramètre « body », premier des obligatoires (UpdateMyPhoto(AddMedia1.Media))
                if (binary) parameters.Insert(0, new OperationParam("body", ParamLocation.Binary, new WadlScalar("blob"), true, null));
                var response = Child(Child(method, "response"), "representation");
                WadlType? result = response == null ? null
                    : Attr(response, "dtype") == "image" ? new WadlScalar("image")
                    : Attr(response, "element") is { } element ? new WadlRef(Local(element))
                    : new WadlScalar("untypedObject");
                operations.Add(new Operation(Attr(method, "id")!, Attr(method, "name")!, Attr(resource, "path")!, parameters, result));
            }
        return new Connector(name, api, operations, types);
    }

    // Type nommé de jsonTypes : object (property : type ou typeRef), array (type ou typeRef), scalaire (nom de l'élément)
    static WadlType Type(XElement e) => e.Name.LocalName switch
    {
        "object" => new WadlObject([.. Children(e, "property").Where(p => Attr(p, "name") != null).Select(p => (Attr(p, "name")!, Reference(p)))]),
        "array" => new WadlArray(Reference(e)),
        var kind => new WadlScalar(kind),
    };

    static WadlType Reference(XElement e) => Attr(e, "typeRef") is { } r ? new WadlRef(r) : new WadlScalar(Attr(e, "type") ?? "untypedObject");

    // Type d'un paramètre : xs:… (scalaire), service:… (type nommé)
    static WadlType ParamType(string? type) => type?.Split(':') switch
    {
        ["xs", "int" or "integer" or "long" or "short"] => new WadlScalar("integer"),
        ["xs", "double" or "float" or "decimal" or "number"] => new WadlScalar("number"),
        ["xs", "boolean"] => new WadlScalar("boolean"),
        ["xs", "dateTime"] => new WadlScalar("dateTimeString"),
        ["xs", "date"] => new WadlScalar("dateString"),
        ["xs", _] => new WadlScalar("string"),
        [_, var name] => new WadlRef(name),
        _ => new WadlScalar("untypedObject"),
    };

    static string Local(string qualified) => qualified[(qualified.IndexOf(':') + 1)..];

    // Éléments et attributs par nom local : la WADL mêle plusieurs espaces de noms (wadl, siena)
    static XElement? Child(XElement? e, string name) => Children(e, name).FirstOrDefault();

    static IEnumerable<XElement> Children(XElement? e, string? name = null) =>
        e?.Elements().Where(c => name == null || c.Name.LocalName == name) ?? [];

    static IEnumerable<XElement> Descendants(XElement? e, string name) => e?.Descendants().Where(c => c.Name.LocalName == name) ?? [];

    static string? Attr(XElement e, string name) => e.Attributes().FirstOrDefault(a => a.Name.LocalName == name)?.Value;
}
