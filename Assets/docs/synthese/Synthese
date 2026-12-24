### Partie 4 — Synthèse transversale (`4-synthese.md`)

#### 1. Mini-résumé de la Partie 1 (choix architecturaux + justification)

* **Architecture retenue** : Unity *Input System* avec génération de classe C# (`PlayerInputAction`), centralisé par la façade statique `GameInput` (persistance JSON des overrides dans `PlayerPrefs`, nettoyage `SubsystemRegistration`).
* **Pourquoi** : support natif multi-périphériques (clavier/souris/manette), typage vérifié à la compilation (pas de chaînes en dur), rebinding dynamique natif et isolation par `InputActionMap` (`global`, `walk`).
* **Arbitrages notables** :
* `ExclusiveOperationGuard` / `CancellationTokenSource` **écartés** au profit d'un `Cancel()` direct dans `InputRebinder` (ordre d'exécution et UI plus simples à maintenir).
* `MoverPlayer` utilise `CharacterController` + impulsion ponctuelle sur `Rigidbody` (contrôle FPS/TPS prévisible plutôt que simulation physique pure) et lit les actions en polling via `GameInput.Actions.walk` (compatible Option 4).



#### 2. Inventaire des classes du système

| Classe / Struct | Rôle | Visibilité / Statut |
| --- | --- | --- |
| `GameInput` | Point d'entrée unique : lifecycle `PlayerInputAction`, `TryFind`, rebind, resets, persistance `PlayerPrefs` (`input.bindingOverrides`). | `public static` — Actif |
| `InputRebinder` | Service d'écoute interactive : `RebindingOperation`, timeout `5s`, filtres clavier/souris/manette, coupure/restauration des maps. | `internal static` — Actif |
| `BindingInfo` | DTO immuable (`readonly struct`) exposant `Id`, `ActionName`, `PartName`, `Device`, `Display` à l'UI. | `public readonly struct` — Actif |
| `KeybindingsUI` | Construction UI Toolkit (`dynamicBindings`), sections Clavier/Souris et Manette, `Refresh()`, `ResetToDefault()`. | `public class` — Actif (`Prettify` temporaire) |
| `ControlsSettings` | Source unique des réglages hors-bindings (`MouseSensitivityX/Y`, `InvertY`, `SprintMode`, `CrouchMode`, `AimMode`) en JSON (`controls`). | `public static` — Actif |
| `MoverPlayer` | Consommateur gameplay (`CharacterController`) : déplacement, sprint Hold/Toggle, saut, caméra yaw/pitch et poussée des `Rigidbody`. | `public class` — Actif |

#### 3. Liens entrants / sortants avec les autres systèmes

| Direction | Système lié | Interface / Contrat | Point de vigilance / Collision potentielle |
| --- | --- | --- | --- |
| **Sortant** | Unity *Input System* | `PlayerInputAction` (`.inputactions` généré) | Ne pas laisser de map coupée si un rebind échoue ; `walk` est activé sans `Disable()` dans `MoverPlayer`. |
| **Sortant** | Persistance (`PlayerPrefs`) | Clés `"input.bindingOverrides"` et `"controls"` | Pas de conflit de clés ; `SaveOverrides()` uniquement sur validation ou reset. |
| **Entrant** | UI / Menu Options (UI Toolkit) | `KeybindingsUI` → `GameInput` (`GetRebindableBindings`, `StartRebind`, `CancelRebind`, `ResetBinding`, `ResetBindings`) | L'UI ne connaît pas `InputAction` ; appeler `CancelRebind()` à la fermeture du menu ou en pause. |
| **Entrant** | Gameplay Joueur | `MoverPlayer` → `GameInput.Actions.walk` + `ControlsSettings` | `Look()` dépend de `Cursor.lockState == Locked` (à coordonner avec le futur système Pause / UI). |
| **Entrant** | Physique (props dynamiques) | `MoverPlayer.OnControllerColliderHit` → `Rigidbody.AddForce(..., Impulse)` | Ignore les collisions par-dessus (`moveDirection.y < -0.3f`) et les corps kinématiques. |