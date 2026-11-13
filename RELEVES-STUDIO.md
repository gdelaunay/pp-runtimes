# Relevés Power Apps Studio

Fichier en cours de consommation : une section traitée est documentée dans `canvas/docs/support.md` (comportement + limites) puis effacée d'ici ; ce qui reste est la spec des items à venir.

- **Date** : 2026-11-12
- **Environnement** : gd-dev « Développement » (`https://dev-gd.crm12.dynamics.com`)
- **App** : « Relevés » (canvas, tablette 1366×768, fr-FR), un écran par lot ; « Contrôles et thèmes modernes » désactivé (Paramètres → Mises à jour), sauf mention contraire
- **Lecture** : bouton `Copy(JSON(…))` en aperçu Studio, puis lecture du presse-papiers ; YAML lu par clic droit sur l'écran → Copier
- **Collage** : YAML écrit dans le presse-papiers, puis clic droit sur le canevas, Échap, clic, `Ctrl+V`

Verdicts : ✅ confirmée · ❌ contredite · ➕ comportement nouveau · ⛔ non relevé

## Données de test laissées sur gd-dev

Aucune. Les lignes `RS-photo` (`Projets pp`), `RS-form` (`Tâches pp`) et `RS-lk` ont été supprimées (compte relu à 0 par `Copy`). L'association N-N Essai `Enfant` ↔ `Grondin` a été retirée puis rétablie.

## Annexe : YAML des écrans de relevé

App « Relevés » (gd-dev), un écran par lot, obtenus par « Copier » sur l'écran dans l'arborescence. Screen13 (icônes) est généré : un Classic/Icon 64×64 par valeur de l'énumération Icon (180, liste dans canvas/reference/controls.json), nommé ic<Nom>, X: =10 + (i % 18) * 75, Y: =10 + floor(i / 18) * 70.

À coller par blocs : voir la méthode d'en-tête (YAML dans le presse-papiers, clic droit sur le canevas, Échap, clic, Ctrl+V).

### Screen12 : Classiques restants

```yaml
Screens:
  Screen12:
    Properties:
      Fill: =RGBA(234, 234, 234, 1)
      LoadingSpinnerColor: =RGBA(164, 38, 44, 1)
    Children:
      - cDD:
          Control: Classic/DropDown@2.3.1
          Properties:
            Items: =["a", "b", "c"]
            Items.Value: =Value
            OnChange: =Set(nDD, nDD + 1)
            X: =10
            Y: =10
      - cCB:
          Control: Classic/CheckBox@2.1.0
          Properties:
            OnCheck: =Set(nCBon, nCBon + 1)
            OnUncheck: =Set(nCBoff, nCBoff + 1)
            X: =10
            Y: =60
      - cTG:
          Control: Classic/Toggle@2.1.0
          Properties:
            OnChange: =Set(nTG, nTG + 1)
            OnCheck: =Set(nTGon, nTGon + 1)
            OnUncheck: =Set(nTGoff, nTGoff + 1)
            X: =10
            Y: =110
      - cRD:
          Control: Classic/Radio@2.3.0
          Properties:
            Items: =["x", "y", "z"]
            Items.Value: =Value
            OnChange: =Set(nRD, nRD + 1)
            X: =10
            Y: =160
      - cSL:
          Control: Classic/Slider@2.1.0
          Properties:
            OnChange: =Set(nSL, nSL + 1)
            X: =10
            Y: =290
      - cDP:
          Control: Classic/DatePicker@2.6.0
          Properties:
            OnChange: =Set(nDP, nDP + 1)
            X: =10
            Y: =350
      - cCMB:
          Control: Classic/ComboBox@2.4.0
          Properties:
            Items: =["p", "q", "r"]
            OnChange: =Set(nCMB, nCMB + 1)
            X: =10
            Y: =410
      - cRT:
          Control: Rating@2.1.0
          Properties:
            OnChange: =Set(nRT, nRT + 1)
            X: =350
            Y: =10
      - cLB:
          Control: ListBox@2.2.0
          Properties:
            Items: =["l1", "l2", "l3"]
            Items.Value: =Value
            OnChange: =Set(nLB, nLB + 1)
            X: =350
            Y: =60
      - cTM:
          Control: Timer@2.1.0
          Properties:
            OnTimerEnd: =Set(nTMe, nTMe + 1)
            OnTimerStart: =Set(nTMs, nTMs + 1)
            X: =350
            Y: =200
      - cHT:
          Control: HtmlViewer@2.1.0
          Properties:
            HtmlText: ="<p>par <b>gras</b> <i>it</i> <a href='https://example.com'>lien</a></p><script>x=1</script><div style='color:red;font-size:30px'>rouge</div><img src='https://upload.wikimedia.org/wikipedia/commons/4/47/PNG_transparency_demonstration_1.png' width='40'>"
            X: =350
            Y: =260
      - cCI:
          Control: Circle@2.3.0
          Properties:
            X: =700
            Y: =10
      - cAR:
          Control: Arrow@2.3.0
          Properties:
            X: =700
            Y: =120
      - lc0:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="DD " & "sel=" & cDD.Selected.Value & " st=" & cDD.SelectedText.Value & " n=" & nDD & " w=" & cDD.Width & " h=" & cDD.Height & " sz=" & cDD.Size
            Width: =660
            X: =700
            Y: =250
      - lc1:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="CB " & "val=" & cCB.Value & " txt=" & cCB.Text & " n=" & nCBon & "/" & nCBoff & " w=" & cCB.Width & " h=" & cCB.Height & " cs=" & cCB.CheckboxSize & " sz=" & cCB.Size
            Width: =660
            X: =700
            Y: =278
      - lc2:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="TG " & "val=" & cTG.Value & " tt=" & cTG.TrueText & " ft=" & cTG.FalseText & " n=" & nTG & "/" & nTGon & "/" & nTGoff & " w=" & cTG.Width & " h=" & cTG.Height & " sv=" & cTG.ShowLabel
            Width: =660
            X: =700
            Y: =306
      - lc3:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="RD " & "sel=" & cRD.Selected.Value & " def=" & cRD.Default & " lay=" & Text(cRD.Layout) & " rs=" & cRD.RadioSize & " n=" & nRD & " w=" & cRD.Width & " h=" & cRD.Height & " sz=" & cRD.Size
            Width: =660
            X: =700
            Y: =334
      - lc4:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="SL " & "val=" & cSL.Value & " min=" & cSL.Min & " max=" & cSL.Max & " lay=" & Text(cSL.Layout) & " sv=" & cSL.ShowValue & " n=" & nSL & " w=" & cSL.Width & " h=" & cSL.Height
            Width: =660
            X: =700
            Y: =362
      - lc5:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="DP " & "sd=" & cDP.SelectedDate & " fmt=" & cDP.Format & " ie=" & cDP.IsEditable & " n=" & nDP & " w=" & cDP.Width & " h=" & cDP.Height
            Width: =660
            X: =700
            Y: =390
      - lc6:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="CMB " & "sel=" & cCMB.Selected.Value & " n2=" & CountRows(cCMB.SelectedItems) & " n=" & nCMB & " w=" & cCMB.Width & " h=" & cCMB.Height
            Width: =660
            X: =700
            Y: =418
      - lc7:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="RT " & "val=" & cRT.Value & " max=" & cRT.Max & " def=" & cRT.Default & " n=" & nRT & " w=" & cRT.Width & " h=" & cRT.Height
            Width: =660
            X: =700
            Y: =446
      - lc8:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="LB " & "sel=" & cLB.Selected.Value & " n2=" & CountRows(cLB.SelectedItems) & " sm=" & cLB.SelectMultiple & " n=" & nLB & " w=" & cLB.Width & " h=" & cLB.Height
            Width: =660
            X: =700
            Y: =474
      - lc9:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="TM " & "val=" & cTM.Value & " dur=" & cTM.Duration & " rep=" & cTM.Repeat & " as=" & cTM.AutoStart & " ap=" & cTM.AutoPause & " txt=" & cTM.Text & " s/e=" & nTMs & "/" & nTMe & " w=" & cTM.Width & " h=" & cTM.Height
            Width: =660
            X: =700
            Y: =502
      - lc10:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="HT " & "w=" & cHT.Width & " h=" & cHT.Height & " sz=" & cHT.Size
            Width: =660
            X: =700
            Y: =530
      - lc11:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="CI " & "w=" & cCI.Width & " h=" & cCI.Height & " fill=" & JSON(cCI.Fill)
            Width: =660
            X: =700
            Y: =558
      - lc12:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="AR " & "w=" & cAR.Width & " h=" & cAR.Height & " fill=" & JSON(cAR.Fill)
            Width: =660
            X: =700
            Y: =586
```
