# Consignes de relevés — Studio

Instructions de mesure dans Power Apps Studio et au player (archive de référence ; extraites de l'ancien `RELEVES-A-FAIRE.md`). Le pendant côté DOM/player : [dom.md](dom.md).

**Mission** : mesurer dans Studio et au player, **sans toucher au code** du dépôt. Le livrable est un rapport, `RELEVES-STUDIO.md` à la racine (recréé pour la passe, supprimé une fois consommé), qu'une autre session reprend **sans aucun contexte** pour implémenter.

**Accès** : Power Apps Studio dans Chrome, environnement gd-dev (`https://dev-gd.crm12.dynamics.com`, tables `pptst_`, relation N-N Essais pp ↔ Contacts). Les listes SharePoint sont sur GOULWEN-DEV (`https://syd-sandbox-gd.crm12.dynamics.com`, solution `PPRuntimeTests` seulement). Ne jamais écrire ailleurs.

**Méthode** :
- app canvas vierge tablette (1366×768), fr-FR ; une app par lot de relevés, nommée d'après lui ;
- contrôles posés par collage YAML : taper le YAML dans Paramètres → Général → Description, le copier, puis clic droit sur le canevas, Échap, clic, 1 s d'attente, `Ctrl+V`. 10 contrôles au plus par collage (le champ tronque vers 1 700 caractères) ;
- valeurs exactes : bouton `Copy(JSON(…))` au player puis lecture du presse-papiers, plutôt qu'un `Label` lu à l'écran ;
- rythme d'événements : compteur (`Set(n, n+1)`) ou Monitor ; requêtes réseau : Monitor ;
- look : DOM de l'iframe du player (`#fullscreen-app-host`) — tailles, couleurs, polices, padding, états normal / hover / pressed / focus / disabled ;
- un geste que les événements synthétiques ne font pas (glisser) : le demander à l'utilisateur ;
- un accès qui bloque (licence, contrôle indisponible) : le noter et passer, **ne jamais deviner une valeur**.

**Rapport** (`RELEVES-STUDIO.md`), autonome :
- en tête : date, environnement, app(s) créées, conditions (taille, format, langue, thème) ;
- une section par thème de mesure ;
- pour chaque mesure : la formule ou le YAML exact posé, la valeur exacte lue, comment elle a été lue ; tables markdown ;
- verdict face à l'hypothèse : ✅ confirmée, ❌ contredite, ➕ comportement nouveau, ⛔ non relevé (avec la raison) ;
- le YAML complet de chaque app de relevé (« Afficher code » sur l'écran), en annexe, pour la refaire ;
- aucune proposition de code : seulement ce qui a été observé.