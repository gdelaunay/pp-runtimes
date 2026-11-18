# Relevés DOM — passe fine

Suite de [RELEVES.md](RELEVES.md) et de [RAPPORT-RELEVES.md](RAPPORT-RELEVES.md) : mêmes sections, mêmes numéros. Méthode : [.releves/dom.md](.releves/dom.md). Résultats dans `RAPPORT-RELEVES-DOM.md`.

App « Relevés » sur gd-dev, player `https://apps.powerapps.com/play/e/a6b6cf02-45d6-ebec-b3c6-24e59ed010fa/a/4721817e-487f-4ce2-9674-1384cf66edce`. L'écran de départ (`App.StartScreen`) est aujourd'hui `scrR5` : le changer dans Studio, ou naviguer par les boutons (`scrR1` « → R2 », `scrR2` « → R3 » / « ← R1 », `scrR3` « ← R2 », `scrR4` « ← R3 »). Tablette 1366×768, fr-FR.

Note : les bandeaux `Notify` sont dans la page hôte (pas dans l'iframe) et se lisent avec un simple JS sur `apps.powerapps.com` (déjà relevés, §1.1).

## 1. Fonctions, formulaires, données

1. `Notify` : fait au §1.1 du rapport (classes, couleurs, icônes, positions). Restent le padding, la hauteur de l'icône et le style du bouton « Fermer » (`div.ms-MessageBar`, page hôte).

## 2. Clavier et listes des classiques (`scrR2`)

1. `r2_1_lb` (`ListBox`) : hauteur des lignes ; couleurs sélection / survol / focus (cadre pointillé).
2. `r2_2_dd` (`Classic/DropDown`) : `aria-activedescendant` volet ouvert et fermé, bordure du volet, chevron, hauteur des lignes.
3. `r2_3_dp1` à `r2_3_dp5` (`Classic/DatePicker`) : largeur de l'icône, liste des années (clic sur l'année du calendrier), nom accessible complet, fond du jour courant (gris).
4. `r2_4_cb1` à `r2_4_cb4` (`Classic/ComboBox`) : survol et appui des lignes, puces (fond, ✕), hauteur du volet vide (`r2_4_cb3`).

## 3. Rendu des classiques (`scrR3`)

1. `r3_1_tg1` / `r3_1_tg2` (désactivés, `Default` vrai), `r3_1_tg3` (actif) : position de la poignée, couleur de piste, couleur d'appui (`PressedFill` ?). Bouton `r3_1_set` pour basculer `vTg`.
2. `r3_2_rt` (`Rating`, `ShowValue` vrai) : chercher un nœud texte de valeur (rien de visible au player).
3. `r3_3_tm` (`Timer`, 3 s, clic pour démarrer) : région live « Dernier état du minuteur » (texte, `aria-live`, moment du changement).
4. `r3_4_frm` (formulaire, carte Attachments, ligne « PJ » créée par `r3_4_mk`) : joindre un pdf, un docx et une image (geste manuel ou `upload_file`), puis lire l'icône selon le type, l'écart icône → nom, le rouge de la ligne d'erreur et le focus. Le formulaire est étroit (270 px) : l'élargir si besoin.
5. `r3_5_am` / `r3_5_am2` (`AddMedia`, le second avec `UseMobileCamera`) : envoyer un fichier non image et lire `Error` ; ajustement de l'image.
6. Survol et appui : `r3_6_sl` (`Classic/Slider`), `AddMedia`, carte Attachments. `Lookup` n'est pas posé.
7. `r3_7_dt` (`DataTable`, `SelectedColor` rouge, `Color` bleu) : couleur exacte du texte de la ligne sélectionnée (rouge vu au player) ; `AutoWidth` de la colonne Nom contre la colonne Code (`AutoWidth` faux, 100).
8. `DataGrid` : non posé.
9. Supposés : `r3_9_ic` (`Classic/Icon` rouge), `r3_9_html` (`HtmlViewer` désactivé, fond gris), `r3_9_arrow` (`BackArrow`), `r3_9_c1` / `r3_9_c2` (tirets / pointillés, 4 px), `r3_9_slv` (`Slider` vertical), `r3_9_gal` (galerie horizontale `ShowNavigation`) : géométrie et couleurs.

## 4. Modernes et conteneurs (`scrR4`)

2. `r4_2_cb` / `r4_2_cb2` (`ModernCombobox`) : bouton ✕ (taille, position, `aria-label`), cases à cocher en multiple.
5. `ModernButton` `Icon` / `Layout` : non posé.
6. `ModernCard` `Image` / `HeaderImage` : non posé.
7. `ModernInformationButton` : non posé.
8. `Header` (`Logo`, `UserImage`, `IsLogoVisible`, `Style`, marges) : non posé.
10. `FluidGrid` (arrêt de tabulation, `FocusedBorderThickness`) : non posé.
11. `r4_11_gc` (`GroupContainer` auto) : ombres `Semibold`, `Bold`, `ExtraBold` à poser (`DropShadow`).
12. `AutoHeight` dans un conteneur auto et une grille ; marges de `ModernLink` et `InteractiveText` : non posé.
13. Noms accessibles calculés des modernes posés (`r4_2_cb`, `r4_3_ni`, `r4_4_dp1` à `r4_4_dp3`, `r4_9_tb`).
14. `ModernDataGrid`, colonnes hors `Text`/`Value` : non posé.

## 6. Transitions

Rien n'est posé. À monter : deux écrans et `Navigate(écran, ScreenTransition.Fade | Cover | UnCover | CoverRight | UnCoverRight)`, une galerie avec `Transition` `Push` / `Pop`, et une `Image` externe lourde.

1. `ScreenTransition` : durée et mouvement (captures ou styles pendant l'animation).
2. `Transition` d'une galerie au survol et au clic.
3. Image externe en cours de téléchargement : mesures du contrôle avant la fin du chargement.
