> *Brouillon généré par IA — à relire, ajuster aux noms exacts de tes scripts et intégrer dans ta doc finale.*

# ADR-001 — Système d'interaction 3D (Option D : hybride léger)

* **Statut** : Accepté (MVP validé en scène)
* **Contexte** : Interactions 3D non-VR dans Unity (joueur → objet, relais objet → objet, et déclencheurs spatiaux sans raycast) sans dépendance XR Interaction Toolkit, compatible avec le nouveau Input System (`GameInput`), avec garde anti-double déclenchement sur une même frame et encapsulation sobre. Le problème central à éviter dès le départ est la multiplication des branchements par type (`if/switch` ou `TryGetComponent<Porte/Pont/Lumière>`) côté émetteur : chaque nouveau type d'objet forcerait à rouvrir les scripts appelants, alors qu'un contrat commun permet d'ajouter des cibles sans modifier le routage existant. Le périmètre reste volontairement borné : pas de bus de routage multi-actions complexe, avec exception assumée pour un appel direct 1-à-1 si un cas est vraiment hors-norme.

## Options considérées

### Option A — Interactor / Interactable (registre central / modèle XRI)

* **Fonctionnement** : séparation *Interactor* (liste de cibles valides, tri/priorité, filtres) vs *Interactable* (états `Hover`, `Focus`, `Select`, `Activate`) avec enregistrement/désenregistrement sur `OnEnable` / `OnDisable`.
* **Avantages** : vision globale du ciblage, gestion structurée des priorités et des états de visée (utile pour une visée tolérante manette).
* **Inconvénients** : très orientée XR Interaction Toolkit (demanderait de réécrire/adapter une grande partie du pipeline pour un jeu 3D non-VR), *boilerplate* lourd sur le cycle *hover / focus*, risque de *god object* ou de singleton caché, et vigilance obligatoire sur les doubles déclenchements (clic 3D + touche `Interact` sur la même frame).
* **Sources** : [Unity XR Interaction Toolkit — Architecture](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.4/manual/architecture.html).

### Option B — Event Channels (`ScriptableObject`) & Observer

* **Fonctionnement** : diffusion via des assets `ScriptableObject` (pattern Listener + `UnityEvent`) pour le découplage inter-scènes et la traçabilité des réactions secondaires.
* **Avantages** : découplage fort pour l'UI, l'audio ou les quêtes, inspection directe dans l'Inspector, et possibilité de cadrer l'ordonnancement/les conventions d'abonnés (avec nettoyage strict dans `OnDisable` / `OnDestroy`).
* **Inconvénients** : pas de ciblage natif, exécution synchrone côté émetteur (un listener lent bloque l'appelant), chaînes d'événements difficiles à tracer sans convention, et peu adapté pour exprimer un refus synchrone (`CanInteract`).
* **Sources** : [Unity — Use ScriptableObjects as Event Channels](https://unity.com/how-to/scriptableobjects-event-channels-game-code), [Unity Learn — Observer Pattern](https://learn.unity.com/course/design-patterns/tutorial/create-modular-and-maintainable-code-with-the-observer-pattern?version=6.0), [Game Programming Patterns — Observer](https://gameprogrammingpatterns.com/observer.html).

### Option C — Interfaces directes (`IInteractable`)

* **Fonctionnement** : contrats synchrones et typés appelés directement sur la cible (à mettre en balance avec les signaux/events selon qui possède la vérité de l'état).
* **Avantages** : signature explicite, compilation stricte, pas de registre global, et suppression des `if/switch` par type concret.
* **Inconvénients** : pas de machine d'états native, pas de garde anti-double frame intégrée, et risque de gonfler la signature si l'on y injecte trop de données spécifiques.
* **Sources** : [Unity Discussions — Interfaces vs Events](https://discussions.unity.com/t/interfaces-vs-events/748090) *(fil consulté sans lecture des commentaires)*.

### Option D — Hybride maison (retenue)

* **Fonctionnement** : synthèse d'un contrat minimal (`IInteractable`), d'une base `MonoBehaviour` (`BaseInteractable` + `enum InteractionState`), d'un contexte léger (`readonly struct InteractionContext` passé en `in`), d'une garde par frame (`InteractionFrameGuard`) et d'une résolution dynamique (raycast ou `TriggerZone` filtré par `LayerMask`). Les réactions secondaires peuvent s'appuyer ponctuellement sur des `EventChannelSO`.
* **Précision sur `InteractionContext` (correction C#)** : dans le MVP actuel, `InteractionContext` est un **`readonly struct`** (pas une classe ni un `struct` avec héritage — en C#, un `struct` ne peut pas hériter d'un autre `struct`). Il porte `Instigator` (qui a initié), `SourceObject` (dernier maillon de la chaîne, identique à l'instigateur au départ) et `FrameCount`. Si tu veux des données en plus sans alourdir `IInteractable`, tu passes plutôt par un contexte/interface dédiée ou une requête ciblée (`TryGetComponent` sur `Instigator`), pas par héritage de `struct`.
* **Avantages** :
* **Zéro `if/switch` par type d'objet** : une boucle ou un appel unique sur `IInteractable` suffit pour déclencher porte, pont, lumière ou ascenseur sans modifier l'émetteur ni dupliquer la liste des types connus.
* **Encapsulation saine** : `Instigator` + `SourceObject` couvrent le besoin courant sans exposer tout l'état interne en `public` mutable ; les prérequis spécifiques (`IHealthReader`) restent isolés via `TryGetComponent`.
* **Sécurité d'exécution** : `in` évite la copie inutile du `struct` en lecture seule, et `InteractionFrameGuard` bloque les doubles déclenchements sur la même frame.
* **Évolutivité maîtrisée** : le cas 1-à-1 très spécifique reste autorisé en exception assumée sans imposer un routeur lourd.


* **Inconvénients** :
* Un `null-check` (ou contrôle de référence Inspector) reste nécessaire sur les cibles câblées.
* Pas de routage multi-méthodes natif sur une même interface (si un objet doit exposer plusieurs actions distinctes, il faut soit une interface dédiée, soit un appel ciblé).
* Demande rigueur sur les noms de contrats/fichiers pour éviter les collisions de compilation dans Unity.



## Décision

Retenir **Option D** comme socle du MVP :

* `IInteractable` minimal (`CurrentState`, `CanInteract(in InteractionContext)`, `TryInteract(in InteractionContext)`).
* `InteractionContext` (`readonly struct`) passé en `in` avec `Instigator` (initiateur) et `SourceObject` (dernier maillon, identique à l'instigateur au départ).
* Prérequis ciblés via `TryGetComponent` (ex. `IHealthReader`), messages de refus/UI hors de l'interface obligatoire.
* Découverte par **raycast** (ciblage explicite) ou **zone trigger + `LayerMask`** (sans raycast ni singleton).
* Exclusion de `PlayerPrefs`, singletons de scène et auto-câblage par réflexion.


convention de nommage : 
gointeraction = game Objects inter actions( objet<->objet<->player le player est un objet)