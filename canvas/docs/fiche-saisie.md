# Fiche de tests : rythme de la saisie et lignes d'une galerie

Quand une saisie atteint l'app (`Text` lu par les autres contrôles, `OnChange`), et combien de lignes une galerie charge d'abord. À relever dans Studio pour le front et le runtime de dev ([protocole](../frontend/protocol.md)) : le front envoie `input` et `change` selon ces règles.

## Où vérifier

Environnement **Développement** (`https://dev-gd.crm12.dynamics.com`, profil PAC « Sandbox Perso »), app de test dans la solution **PpTestPush**, en Play (aperçu Studio).

## App

- `App.OnStart` : `Set(nClassique, 0); Set(nDelai, 0); Set(nTouche, 0); Set(nPause, 0); Set(nSortie, 0); Set(varDefaut, "a"); ClearCollect(colGrand, ForAll(Sequence(500), {Id: Value, Nom: Text(Value, "000")}))`.

**Saisie classique** (`Classic/TextInput`), `OnChange` qui compte, un libellé qui lit `Text` et le compteur :

| Contrôle | Réglage | `OnChange` | Libellé à côté |
|---|---|---|---|
| `txtClassique` | `DelayOutput` : `false` | `Set(nClassique, nClassique + 1)` | `txtClassique.Text & " / " & nClassique` |
| `txtDelai` | `DelayOutput` : `true` | `Set(nDelai, nDelai + 1)` | `txtDelai.Text & " / " & nDelai` |

**Saisie moderne** (`ModernTextInput`) :

| Contrôle | `TriggerOutput` | `OnChange` | Libellé à côté |
|---|---|---|---|
| `txtTouche` | `Keypress` (défaut) | `Set(nTouche, nTouche + 1)` | `txtTouche.Text & " / " & nTouche` |
| `txtPause` | `Delayed` | `Set(nPause, nPause + 1)` | `txtPause.Text & " / " & nPause` |
| `txtSortie` | `FocusOut` | `Set(nSortie, nSortie + 1)` | `txtSortie.Text & " / " & nSortie` |

**Entrée changée par l'app** : `txtClassique.Default` et `txtTouche.Default` : `varDefaut` ; `btnDefaut` : `Set(varDefaut, varDefaut & "b")` ; `btnReset` : `Reset(txtClassique); Reset(txtTouche)`.

**Galerie** : `galGrand.Items` : `colGrand`, `lblNomG` dans le modèle (`ThisItem.Nom`) ; hors galerie, `lblCompteG` : `CountRows(galGrand.AllItems) & " / " & galGrand.AllItemsCount`.

## Cas

| # | Étapes | Question | Résultat (Play) |
|---|---|---|---|
| 1 | Taper « abc » lentement dans `txtClassique`, sans quitter le champ | Le libellé suit à chaque touche ? `nClassique` augmente à chaque touche, ou pas avant de quitter le champ ? | Libellé : **suit à chaque touche** (a, ab, abc). `nClassique` : **0 pendant la frappe**, pas d'`OnChange` par touche |
| 2 | Suite du cas 1 : Entrée, puis Tab (ou clic ailleurs) | `OnChange` à Entrée, à la sortie, aux deux ? Une fois par sortie, même sans changement depuis la précédente ? | **À Entrée** (0 → 1). Tab ensuite : pas de second comptage. Sortie sans changement : rien. Saisie modifiée puis Tab (sans Entrée) : **à la sortie** (→ 2). Donc une fois par changement de valeur, à Entrée ou à la sortie |
| 3 | Taper « abc » vite dans `txtDelai`, puis attendre | Le libellé suit après une pause ? Délai approximatif (0,5 s, 1 s…) ? `nDelai` : comme le cas 1, ou à chaque mise à jour du texte ? | Libellé **suit après une courte pause** : après une frappe, les 2 premières captures montrent encore l'ancien texte, la 3ᵉ le nouveau (≈ 0,5 à 1 s ; mesure grossière, les captures durent ~0,5 s). `nDelai` : **comme le cas 1**, +1 à la sortie seulement |
| 4 | Taper « abc » lentement dans `txtTouche` | Le libellé suit à chaque touche ? `nTouche` augmente à chaque touche ? | Libellé : **suit à chaque touche**. `nTouche` : **0 pendant la frappe**, **+1 à la sortie** du champ. `.Text` valide sur `ModernTextInput` (`.Value` refusé par Studio) |
| 5 | Taper « abc » vite dans `txtPause`, puis attendre | Le libellé suit après une pause, délai approximatif ? `nPause` : une fois par pause ? | Libellé **suit après une pause** (absent aux 2 premières captures, présent après 1 s). `nPause` : **0 même après 3 s**, **+1 à la sortie** (pas à la pause) |
| 6 | Taper « abc » dans `txtSortie`, puis Entrée, puis Tab | Libellé et `nSortie` : rien avant la sortie ? Entrée compte comme une sortie ? | Libellé vide et `nSortie` = 0 avant la sortie. **Entrée ne compte pas** (rien ne change). Tab : libellé « abc » et `nSortie` = **1** |
| 7 | `btnDefaut` (rien tapé avant) | `txtClassique` et `txtTouche` affichent « ab » ? `OnChange` joué (compteurs) ? | Les deux affichent **« ab »** ; compteurs **inchangés** (0) : `OnChange` non joué |
| 8 | Taper « x » dans `txtClassique` et `txtTouche`, quitter le champ, puis `btnDefaut` | La saisie reste, ou l'entrée la remplace (« abb ») ? `OnChange` joué ? | « x » saisi en remplacement (Ctrl+A) puis sortie (compteurs +1 à la sortie). `btnDefaut` : **l'entrée remplace la saisie** (« ab », pas « abb »), compteurs **inchangés** : `OnChange` non joué |
| 9 | Suite du cas 8 : `btnReset` | Retour à `varDefaut` ? `OnChange` joué ? | Après le cas 8 les champs valaient déjà `varDefaut` : j'ai retapé « q » et quitté (compteurs +1), puis `btnReset` : **retour à « ab »** (`varDefaut`), compteurs **inchangés** : `OnChange` non joué |
| 10 | Ouvrir l'écran de la galerie, sans défiler | `lblCompteG` : 500, 100, autre ? | **500 / 500** dès l'ouverture (collection locale) |
| 11 | Défiler `galGrand` jusqu'en bas, lentement | Les lignes arrivent par paquets (indicateur de chargement) ? `lblCompteG` à la fin ? | Défilement fluide jusqu'à la ligne 500, **pas de paquets ni d'indicateur** ; `lblCompteG` **500 / 500 du début à la fin**. Table Dataverse > 100 lignes : non testé (la table n'a que 3 lignes) |
| 12 | Taper « abc » dans `txtTouche`, Entrée ; puis « d », Entrée, dans `txtPause` | Entrée joue `OnChange` (`nTouche`, `nPause` +1) sans quitter le champ, comme pour une saisie classique ? | **Non** : Entrée ne joue pas `OnChange` sur les entrées modernes. `nTouche` et `nPause` restent inchangés après Entrée (champ gardé), **+1 seulement à la sortie du champ**. Différent de la saisie classique (cas 2) |
| 13 | Table Dataverse **Projets** (`pptst_ppprojet`) : créer 150 lignes dédiées « PAG 001 » à « PAG 150 » (ne pas toucher aux autres), `galPag.Items` : `SortByColumns(Filter(Projets, StartsWith(pptst_nom, "PAG")), "pptst_nom")`, `lblComptePag` : `CountRows(galPag.AllItems) & " / " & galPag.AllItemsCount` ; ouvrir l'écran, puis défiler jusqu'en bas ; supprimer les lignes à la fin | `lblComptePag` à l'ouverture (100 ?), puis au défilement : les lignes arrivent par paquets, avec un indicateur ? | À l'ouverture : **100 / 100** (6 s plus tard, toujours 100). Au défilement, le compteur reste à 100 / 100 jusqu'à PAG 066 et passe à **150 / 150** quand la fenêtre atteint PAG 084–093 : **paquets de 100 puis le reste**, chargés avant la fin du premier. Pas d'indicateur de chargement visible dans les captures. Lignes créées avec un bouton (`ForAll(Sequence(150), Patch(…))`, ~35 s), supprimées avec `RemoveIf(…, StartsWith(pptst_nom, "PAG"))` ; table revenue à ses 3 lignes |

Reproduit par le runtime : cas « Entrée changée après une saisie » de l'app de test Runtime (cas 7 à 9) et `RecalcTests.ChangeOnlyWhenChanged` (cas 2). Cas 1 à 6 : règles d'envoi du front ([protocole](../frontend/protocol.md#ce-que-lui-doit-faire)). Cas 10 et 11 : une galerie sur une collection locale a toutes ses lignes, la fenêtre n'est qu'un affichage. Cas 12 : règle d'envoi du front ([protocole](../frontend/protocol.md#ce-que-lui-doit-faire)). Cas 13 : `RecalcTests.GalleryPaging` — une galerie sur une table de l'app charge 100 lignes, puis 100 de plus quand la fenêtre approche de la fin ([contrôles](engine/controls.md#galeries)). Reste à relever : une liste SharePoint, et le chargement quand `Items` change (recherche, tri).
