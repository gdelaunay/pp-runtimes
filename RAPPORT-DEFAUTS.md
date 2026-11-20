# Rapport de relevé : valeurs par défaut de cinq contrôles modernes

- Date : 2026-11-20
- Studio : `v3.26112.12.388306728`
- « Contrôles et thèmes modernes » : **Activé** à l'origine (non modifié)
- Source choisie à l'insertion : aucune (la galerie de cartes pose `ModernCardGallerySample` ; le sélecteur de source a été fermé sans choix)

## 1. Galerie de cartes (`ModernCardGallery`)

Insérée par Insérer > Disposition > « Galerie de cartes » (badge « Aperçu »). Aucun enfant dans l'arborescence.

```yaml
- CardGallery1:
    Control: ModernCardGallery@1.1.0
    Properties:
      X: =40
      Y: =40
```

| Propriété | Formule par défaut |
|---|---|
| AccessibleLabel | `""` |
| CardBorderRadius | `16` |
| CardDropShadow | `DropShadow.Regular` |
| CardFill | vide |
| CardHeight | `200` |
| CardImagePlacement | `ImagePlacement.BeforeHeader` |
| CardImagePosition | `ImagePosition.Fill` |
| CardImageRatio | vide |
| CardLayoutDirection | `LayoutDirection.Vertical` |
| ContentLanguage | `""` |
| Default | vide |
| Description | `ThisItem.Body` |
| DescriptionColor | vide |
| DescriptionSize | `12` |
| DisplayMode | `DisplayMode.Edit` |
| EmptyStateText | `"Aucun élément"` |
| Fill | vide |
| Gap | `16` |
| GroupBy | `""` |
| HeaderImage | `ThisItem.HeaderImage` |
| HeaderImageAccessibleLabel | `""` |
| Height | `600` |
| Image | `ThisItem.Image` |
| ImageAccessibleLabel | `""` |
| ItemAccessibleLabel | `""` |
| Items | `ModernCardGallerySample` |
| LoadingStateText | `"Chargement"` |
| MaxColumns | `0` |
| MinCardWidth | `240` |
| OnChange | `false` |
| OnSelect | `false` |
| PaddingBottom | vide |
| PaddingLeft | vide |
| PaddingRight | vide |
| PaddingTop | vide |
| SelectedCardBorderColor | vide |
| SelectedCardBorderThickness | `2` |
| SelectedCardFill | vide |
| Selectable | `true` |
| SelectMultiple | `false` |
| ShowScrollbar | `true` |
| ShowSelector | `true` |
| Subtitle | `ThisItem.Subtitle` |
| SubtitleColor | vide |
| SubtitleSize | `14` |
| TabIndex | `0` |
| Title | `ThisItem.Title` |
| TitleColor | vide |
| TitleSize | `16` |
| Tooltip | `""` |
| Visible | `true` |
| Width | `680` |
| X | `40` |
| Y | `40` |

## 2. Table (`Table`)

Insérée par Insérer > Disposition > « Table » (badge « Aperçu »). Aucun enfant dans l'arborescence. Source : aucune choisie ; le contrôle affiche « Aucune donnée » / « Cette table n'est pas encore connectée à des données. »

```yaml
- Table1:
    Control: Table@1.0.278
    Properties:
      X: =60
      Y: =60
```

| Propriété | Formule par défaut |
|---|---|
| AccessibleLabel | `""` |
| BasePaletteColor | vide |
| ContentLanguage | `""` |
| DateOnlyFormat | `'PowerAppsOneGrid.DateOnlyFormat'.ShortDate` |
| DateTimeFormat | `'PowerAppsOneGrid.DateTimeFormat'.ShortDateTime` |
| DisplayMode | `DisplayMode.Edit` |
| EnableMultipleSelection | `"no"` |
| EnableRangeSelection | `"yes"` |
| EnableSorting | `"yes"` |
| Font | `""` |
| FontColor | vide |
| FontSize | `0` |
| FontWeight | `""` |
| HeaderFont | `""` |
| HeaderFontColor | vide |
| HeaderFontSize | `0` |
| HeaderFontWeight | `""` |
| Height | `If(Self.Y + 500 > Parent.Height; Parent.Height - Self.Y; 500)` |
| Items | vide |
| NoDataText | `""` |
| OnSelect | `false` |
| ParentId | vide |
| ReflowBehavior | `"Reflow"` |
| ShowAvatar | `"yes"` |
| ShowColumnHeaders | `"yes"` |
| ShowFooter | `"yes"` |
| Tooltip | `""` |
| Visible | `true` |
| Width | `If(Self.X + 800 > Parent.Width; Parent.Width - Self.X; 800)` |
| X | `60` |
| Y | `60` |

## 3. Carte de mesures (`ModernMetricCard`)

Insérée par Insérer > Affichage > « Carte de mesures » (badge « Aperçu »). Aucun enfant, aucune source demandée.

```yaml
- MetricCard1:
    Control: ModernMetricCard@1.0.0
    Properties:
      X: =80
      Y: =80
```

| Propriété | Formule par défaut |
|---|---|
| AccessibleLabel | `""` |
| AutoHeight | `false` |
| BorderColor | vide |
| BorderStyle | `""` |
| BorderThickness | vide |
| ContentLanguage | `""` |
| Description | `"Septembre : Amérique du Nord"` |
| DescriptionFont | vide |
| DescriptionFontWeight | vide |
| DescriptionItalic | `false` |
| DescriptionSize | vide |
| DisplayMode | `DisplayMode.Edit` |
| DisplayText | `"128 450 $"` |
| DisplayTextFont | vide |
| DisplayTextFontWeight | vide |
| DisplayTextItalic | `false` |
| DisplayTextSize | vide |
| DropShadow | `DropShadow.Light` |
| Fill | vide |
| Height | `200` |
| HighlightColor | vide |
| HighlightPosition | `MetricCardHighlightPosition.Top` |
| OnSelect | `false` |
| Overflow | `Overflow.Hidden` |
| RadiusBottomLeft | `16` |
| RadiusBottomRight | `16` |
| RadiusTopLeft | `16` |
| RadiusTopRight | `16` |
| Title | `"Revenu mensuel"` |
| TitleFont | vide |
| TitleFontWeight | vide |
| TitleItalic | `false` |
| TitleSize | vide |
| Tooltip | `""` |
| TrendText | `" % de plus que le mois dernier"` |
| TrendType | `MetricCardTrendType.Positive` |
| TrendValue | `18,6` |
| Visible | `true` |
| Width | `250` |
| X | `80` |
| Y | `80` |

## 4. Groupe d'avatars (`ModernAvatarGroup`)

Inséré par Insérer > Affichage > « Groupe d'avatars » (badge « Aperçu »). Aucun enfant, aucune source demandée.

```yaml
- AvatarGroup1:
    Control: ModernAvatarGroup@1.3.0
    Properties:
      X: =100
      Y: =100
```

| Propriété | Formule par défaut |
|---|---|
| AccessibleLabel | `""` |
| Appearance | `AvatarColor.Brand` |
| AvatarSize | `32` |
| BasePaletteColor | vide |
| BorderColor | vide |
| BorderStyle | `""` |
| BorderThickness | vide |
| ContentLanguage | `""` |
| Default | vide |
| DisplayMode | `DisplayMode.Edit` |
| Gap | vide |
| Height | `64` |
| ItemColor | `ThisItem.color` |
| ItemImage | `ThisItem.image` |
| ItemInitials | `""` |
| ItemName | `ThisItem.name` |
| ItemPresence | `ThisItem.presence` |
| Items | `Table({name:"Ava Chen";image:"";color:"red";presence:"available"};{name:"Ben Ortiz";image:"";color:"blue";presence:"busy"};{name:"Cara Singh";image:"";color:"";presence:"away"};{name:"Dan Lee";image:"";color:"gold";presence:"do-not-disturb"};{name:"Eve Park";image:"";color:"pink";presence:"offline"})` |
| ItemTooltip | `ThisItem.name` |
| Layout | `AvatarGroupLayout.Stack` |
| MaxInlineItems | `5` |
| OnChange | `false` |
| OnSelect | `false` |
| OverflowButtonLabel | `""` |
| OverflowIndicator | `AvatarGroupOverflowIndicator.Count` |
| PaddingBottom | vide |
| PaddingLeft | vide |
| PaddingRight | vide |
| PaddingTop | vide |
| RadiusBottomLeft | vide |
| RadiusBottomRight | vide |
| RadiusTopLeft | vide |
| RadiusTopRight | vide |
| Shape | `AvatarShape.Circular` |
| ShowPresence | `true` |
| Tooltip | `""` |
| Visible | `true` |
| Width | `300` |
| X | `100` |
| Y | `100` |

## 5. Persona (`ModernPersona`)

Inséré par Insérer > Affichage > « Persona » (badge « Aperçu »). Aucun enfant, aucune source demandée.

```yaml
- Persona1:
    Control: ModernPersona@1.2.2
    Properties:
      X: =120
      Y: =120
```

| Propriété | Formule par défaut |
|---|---|
| AccessibleLabel | `""` |
| Align | `Align.Left` |
| Appearance | `AvatarColor.Brand` |
| BasePaletteColor | vide |
| BorderColor | vide |
| BorderStyle | `""` |
| BorderThickness | vide |
| Caption | `User().Email` |
| CaptionColor | vide |
| CaptionSize | `14` |
| Color | vide |
| ContentLanguage | `""` |
| Details | `""` |
| DetailsColor | vide |
| DetailsSize | `12` |
| DisplayMode | `DisplayMode.Edit` |
| Font | `""` |
| FontWeight | vide |
| Height | `75` |
| Image | `User().Image` |
| Italic | `false` |
| LineHeight | vide |
| Name | `User().FullName` |
| NameColor | vide |
| NameSize | `16` |
| OnSelect | `false` |
| OutOfOffice | `false` |
| PaddingBottom | `8` |
| PaddingLeft | `8` |
| PaddingRight | `8` |
| PaddingTop | `8` |
| Presence | `PresenceBadge.None` |
| RadiusBottomLeft | vide |
| RadiusBottomRight | vide |
| RadiusTopLeft | vide |
| RadiusTopRight | vide |
| Shape | `AvatarShape.Circular` |
| Size | `0` |
| Strikethrough | `false` |
| TextAlignment | `PersonaTextAlignment.Center` |
| TextPosition | `PersonaTextPosition.After` |
| Tooltip | `""` |
| Underline | `false` |
| VerticalAlign | `VerticalAlign.Middle` |
| Visible | `true` |
| Width | `220` |
| X | `120` |
| Y | `120` |

## Hors périmètre

- Recherche du volet Insérer : « Groupe d'avatars » saisi avec une apostrophe droite ne trouve rien (« Aucune correspondance trouvée ») ; « avatar » le trouve.
- Insertion de la galerie : le volet « Sélectionner une source de données » s'ouvre tout seul ; la source est facultative.
- Insertion de la table : même volet de source, facultatif ; en plus, le volet Propriétés affiche « Une nouvelle version de ce contrôle est disponible. » avec un bouton « Mettre à jour » (non cliqué).
