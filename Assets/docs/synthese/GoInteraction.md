## 4. Synthèse transversale — Système d'interaction 3D

### Mini-résumé de la décision (Partie 1)

* **Choix retenu** : Option D (hybride maison léger) avec contrat minimal `IInteractable`, base `BaseInteractable` (`InteractionState`), contexte `readonly struct InteractionContext` passé en `in`, garde anti-double frame (`InteractionFrameGuard`) et résolution dynamique (raycast ou `TriggerZone` filtrée par `LayerMask`, plus lien Inspector 1-à-1 sans imbrication de hiérarchie).
* **Justification principale** : éliminer les branchements `if/switch` par type d'objet côté émetteur et éviter le poids/couplage XRI ou un singleton de scène, tout en gardant un périmètre borné (pas de bus de routage multi-actions, exception assumée pour un appel direct 1-à-1).

### Inventaire des classes du système

* **Contrats & types partagés** : `InteractionState` (`enum`), `IHealthReader` (`interface`), `InteractionContext` (`readonly struct`), `IInteractable` (`interface`).
* **Garde & socle** : `InteractionFrameGuard`, `BaseInteractable` (`abstract MonoBehaviour`).
* **Émetteurs, relais & cibles** : `PlayerInteractor` / `PlayerRaycastInteractor`, `TriggerZoneInteractor` / `InteractionTriggerZone`, `LeverSwitch` / `PressureSwitch`, `HeavyDoor`.

### Liens entrants / sortants (autres systèmes)

* **Entrants** :
* **Inputs (`GameInput` / Input System)** : déclenche la tentative d'interaction côté joueur (remplace `UnityEngine.Input`).
* **Physique / Collisions Unity** : fournit `RaycastHit` ou `OnTriggerEnter` filtré par `LayerMask`.
* **Santé / États externes** : lecture ponctuelle via `IHealthReader` (`TryGetComponent` sur `Instigator`) sans élargir `IInteractable`.


* **Sortants** :
* **Cibles interactives (`IInteractable`)** : appel synchrone `TryInteract(in context)` avec propagation de `Instigator` et mise à jour de `SourceObject` sur les relais.
* **UI / Audio / Quêtes (à brancher)** : non couplés au cœur du système ; à raccorder via `bool` de retour de `TryInteract` ou `EventChannelSO` ponctuels.



### Note de maintenance & conventions

* **À croiser avant extension** : vérifier l'absence de doublons `.cs` pour les contrats partagés, la cohérence `Collider` / `IInteractable` sur la hiérarchie, et la mise à jour de la Partie 2 (tutoriels + tests) si un nouveau prérequis ou relais est ajouté.
* **Conventions locales** : si tu imposes une règle de nommage propre aux interactables ou aux calques (`LayerMask`), ajouter le bloc disclaimer système et la référencer dans `convention.md`.