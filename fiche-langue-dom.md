# Fiche langue — relevés DOM du player

Fiche de travail pour un relevé **sans contexte du dépôt**. Objet : les textes que Power Apps n'affiche pas à l'écran (noms accessibles, `aria-label`, `title`, placeholders) ou qu'une capture ne départage pas (« ... » ou « … », texte tronqué), en anglais, en français et en allemand. Ils ne se lisent que dans le DOM du player, une iframe d'un autre domaine que la page : il faut les DevTools. Rien ne se déduit de la doc : chaque réponse est un texte copié du DOM, sinon « non établi ».

## Terrain

App « Relevés », environnement « Développement » (gd-dev), player publié :

- `https://apps.powerapps.com/play/e/a6b6cf02-45d6-ebec-b3c6-24e59ed010fa/a/ce1172ca-98be-42b4-a415-cf4c7c87a618?ecran=LangueEN`
- même lien avec `?ecran=LangueEN2`

Si le player annonce une version plus récente (« Refresh »), rafraîchir.

Langue : celle du navigateur (Chrome → Paramètres → Langues, la langue en tête, relancer) ; vérifier `navigator.language` dans la console. Trois passes : `en-US`, `fr-FR`, `de-DE`.

## Lire le DOM de l'iframe

DevTools (F12) → Console → en haut à gauche, le sélecteur de contexte : choisir l'iframe du player (`apps.powerapps.com/.../player` ou le contexte qui contient `data-control-name`). Puis coller :

```js
copy([...document.querySelectorAll('[data-control-name]')].map(c => ({
  control: c.getAttribute('data-control-name'),
  texts: [...new Set([c, ...c.querySelectorAll('*')].flatMap(e => [
    e.getAttribute('aria-label') && 'aria-label=' + e.getAttribute('aria-label'),
    e.getAttribute('title') && 'title=' + e.getAttribute('title'),
    e.getAttribute('placeholder') && 'placeholder=' + e.getAttribute('placeholder'),
    e.getAttribute('aria-roledescription') && 'roledesc=' + e.getAttribute('aria-roledescription'),
    e.children.length === 0 && e.textContent.trim() && 'text=' + e.textContent.trim(),
  ]).filter(Boolean))],
})))
```

Le résultat est dans le presse-papiers (JSON) : le coller tel quel dans le rapport, une fois par écran et par état (ci-dessous). Si `data-control-name` n'existe pas, le noter et relever avec l'inspecteur (clic droit → Inspecter) sur chaque contrôle.

## Relevés

Chaque relevé dans les trois langues.

| # | Écran, contrôle | État | À relever |
|---|---|---|---|
| D1 | `LangueEN`, `dtSansDonnees`, `dtVide` | au chargement | texte exact (« This table isn't connected to any data », « No items to display ») |
| D2 | `LangueEN`, `frmSansItem`, `frmChargement` | au chargement | texte exact ; les deux affichent « Getting your data ... » : trois points ou `…` |
| D3 | `LangueEN`, `frmNom` | Nom vidé, puis bouton « Soumettre » | message de la carte (tronqué à l'écran : « Nom is required… »), et le bandeau du player (texte et `role`) |
| D4 | `LangueEN2`, `cmbB` | fermé, puis ouvert | placeholder de recherche, nom accessible du champ, du bouton chevron, de la liste, des options |
| D5 | `LangueEN2`, `dpB` | fermé | nom accessible du bouton (en français : « 12/11/2026. Ouvrir le calendrier pour sélectionner une date »), du champ |
| D6 | `LangueEN2`, `dpB` | calendrier ouvert | noms des boutons mois précédent / suivant, de la liste des années, des jours (`aria-label` d'un jour), des boutons « Ok » / « Cancel », jours de la semaine (abréviations et noms complets s'ils sont en `title`) |
| D7 | `LangueEN2`, `dpVideB` | fermé | placeholder (`12/31/2001` en anglais) et nom accessible |
| D8 | `LangueEN2`, `attB` | vide, puis un fichier ajouté (non enregistré) | textes et noms accessibles ; après ajout, le texte du fichier non enregistré (en français : « Non enregistré »), le bouton de suppression ; invite de dépôt pendant un glisser |
| D9 | `LangueEN2`, `galB` | au chargement, puis ligne 3 choisie | nom accessible de la liste (en français : « Galerie »), d'une ligne (« Élément 3 »), de la ligne choisie (« Élément 3. Sélectionné. ») ; boutons de navigation (« Afficher les éléments suivants / précédents ») |
| D10 | `LangueEN2`, `gridB` | au chargement | case d'en-tête (« Sélectionner toutes les lignes »), invite de recherche s'il y en a une, en-têtes et textes d'état |
| D11 | `LangueEN`, `lblNombre` (`Text: =1234.5`) | au chargement, en français | texte rendu : la capture montre `1234.5` alors que `lblNombre.Text` lu en formule vaut `1234,5` |

## Rapport

Un fichier `rapport-langue-dom.md` à la racine : une section par relevé, le JSON ou le texte copié par langue, la date.
