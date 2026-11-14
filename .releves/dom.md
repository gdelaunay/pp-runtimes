# Consignes de relevés — DOM (Power Apps dans Chrome)

Instructions de mesure/interaction au player via les outils `browser_*` (archive de référence ; extraites de l'ancien `AGENTS.md` local). Le pendant côté Studio : [studio.md](studio.md).

Deux contextes, même approche CDP :

- **Studio** (`make.powerapps.com`) : l'éditeur est une iframe `authoring.<région>…powerapps.com` — même *site*, origine différente → pas de target attachable ; `browser_snapshot`/`browser_execute_js` ne voient que la coquille. **Ne pas** naviguer sur l'URL de la frame (l'éditeur ne démarre pas hors de sa coquille). JS dans la frame via `DOM.getNodeForLocation` → `DOM.resolveNode` → `Runtime.callFunctionOn` (le node résolu porte le contexte de **sa** frame).
- **Player publié** (`apps.powerapps.com/play/…`) : la frame `runtime-app.powerplatform.com` est un vrai target `iframe` → attachable. Ne joue que la **version publiée** : enregistrer → publier → recharger. Après une publication, le player peut servir l'ancienne version au premier chargement : recharger, puis « Actualiser » si la bannière apparaît. Valeurs runtime via des **labels témoins** posés dans l'app ; relevés consignés en tables markdown datées.

Clics et clavier traversent les frames (injection compositeur). `targetId` par session : les retrouver par **correspondance d'URL**, jamais en dur. Scripts temporaires dans le dossier temp de l'OS, pas dans le dépôt.

## Attacher le player + évaluer du JS (pattern réutilisable)

```js
const sess = daemon.session(daemon.current().targetId);
const t = (await sess.callBrowser('Target.getTargets')).data.targetInfos
  .find((t) => t.type === 'iframe' && t.url.includes('runtime-app.powerplatform.com'));
const a = await sess.callBrowser('Target.attachToTarget', { targetId: t.targetId, flatten: true });
const r = await sess.callOnTarget('Runtime.evaluate', { expression: expr, returnByValue: true, awaitPromise: true }, a.data.sessionId);
await sess.callBrowser('Target.detachFromTarget', { sessionId: a.data.sessionId });
```

Agir depuis le contexte de la frame : `el.click()` sur le **vrai `<button>` interne**, pas le wrapper `div[data-control-name]` (le wrapper ne déclenche rien). Champ contrôlé React : setter natif de `value` + `dispatchEvent(new Event('input', {bubbles:true}))`, sinon la valeur ne remonte pas. Viser un élément sans capture : `Accessibility.getFullAXTree({frameId})` → `backendDOMNodeId` → `DOM.getBoxModel` → centre en px CSS du viewport de premier plan, à passer tel quel à `browser_click`.

## Pièges de mesure / interaction

- **Échelle** : l'app est mise à l'échelle par un `transform`. `offsetWidth`/`clientHeight`/`scrollWidth`/`scrollHeight` sont en **px locaux (d'app)** ; seul `getBoundingClientRect` est en px écran. Facteur d'échelle = largeur écran de l'écran / 1366.
- **États hover/pressed pilotés en JS**, pas par pseudo-classes CSS : `CSS.forcePseudoState` reste sans effet → utiliser des événements souris trusted (`Input.dispatchMouseEvent`). Le focus se marque par une bordure, pas un `outline`.
- **Clics** : vérifier la cible par `elementFromPoint` avant de cliquer (des labels de lecture peuvent chevaucher le contrôle).
- **Scripts CDP courts** (< ~20 s) : une évaluation longue perd la session ; découper.
- Captures en dernier recours (visuel) : diviser les coordonnées lues par l'échelle annoncée par `browser_screenshot` avant `browser_click`. `DOM.enable` échoue ; les domaines activés par le harness suffisent.