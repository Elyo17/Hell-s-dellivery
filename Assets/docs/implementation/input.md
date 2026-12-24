# Partie 3 — Implémentation : Système d'Input & Déplacement Joueur

> **Périmètre** : `BindingInfo`, `GameInput`, `InputRebinder`, `KeybindingsUI`, et **`MoverPlayer`** (avec ancres de navigation et arbitrage *physique vs pratique*).
> **Arbitrage retenu** : conservation de l'architecture simple d'origine (sans `ExclusiveOperationGuard` ni `CancellationTokenSource`) pour garder l'ordre d'exécution et le cycle de vie UI lisibles.

---

## Ancres de navigation

* [1. Vue d'ensemble et diagrammes](https://www.google.com/search?q=%231-vue-densemble-et-diagrammes)
* [2. Design patterns pertinents (et ceux écartés)](https://www.google.com/search?q=%232-design-patterns-pertinents-et-ceux-%C3%A9cartes)
* [3. Détail des composants](https://www.google.com/search?q=%233-d%C3%A9tail-des-composants)
* [BindingInfo](https://www.google.com/search?q=%23bindinginfo)
* [GameInput](https://www.google.com/search?q=%23gameinput)
* [InputRebinder](https://www.google.com/search?q=%23inputrebinder)
* [KeybindingsUI](https://www.google.com/search?q=%23keybindingsui)
* [MoverPlayer](https://www.google.com/search?q=%23moverplayer)


* [4. Arbitrage : physique vs pratique (`MoverPlayer`)](https://www.google.com/search?q=%234-arbitrage--physique-vs-pratique-moverplayer)
* [5. Invariants et points de vigilance](https://www.google.com/search?q=%235-invariants-et-points-de-vigilance)

---

## 1. Vue d'ensemble et diagrammes

### Architecture modulaire (responsabilités)

```mermaid
flowchart LR
    MP[MoverPlayer\nCharacterController] -->|ReadValue / WasPressedThisFrame| GI[GameInput\nAPI statique & persistance]
    MP -->|SprintMode / Sens / InvertY| CS[ControlsSettings\nRéglages hors-bindings]
    UI[KeybindingsUI\nUI Toolkit] -->|GetRebindableBindings / StartRebind / Reset| GI
    GI -->|DTO| DTO[BindingInfo\nreadonly struct]
    GI -->|Start / Cancel| IR[InputRebinder\ninternal static]
    IR -->|Disable / Enable| Asset[PlayerInputAction\nUnity Input System]
    GI -->|Save / Load JSON| Prefs[(PlayerPrefs\ninput.bindingOverrides)]
    UI -.->|TODO table trad| Loc[Table de localisation]

```

### Séquence d'un rebind (avec préemption d'une écoute active)

```mermaid
sequenceDiagram
    actor Player
    participant UI as KeybindingsUI
    participant GI as GameInput
    participant IR as InputRebinder
    participant Asset as PlayerInputAction

    Player->>UI: Clic sur keyButton (bindingId)
    UI->>GI: StartRebind(bindingId, Refresh)
    GI->>IR: Start(action, index, gamepad, SaveOverrides, Refresh)
    IR->>IR: Cancel() -> coupe l'écoute précédente si active
    IR->>Asset: Désactive les InputActionMap actives (stockées dans _mapsToRestore)
    IR->>Asset: PerformInteractiveRebinding(index).Start()
    UI->>UI: keyButton.text = "..."

    alt Touche validée (OnComplete)
        Asset-->>IR: OnComplete
        IR->>IR: Finish() (Dispose + réactive les maps)
        IR->>GI: SaveOverrides() (PlayerPrefs)
        IR->>UI: Refresh()
    else Annulation / Timeout (OnCancel)
        Asset-->>IR: OnCancel
        IR->>IR: Finish() (Dispose + réactive les maps)
        IR->>UI: Refresh()
    end

```

---

## 2. Design patterns pertinents (et ceux écartés)

| Pattern / Approche | Statut | Rôle dans le système |
| --- | --- | --- |
| **DTO / Value Object** (`BindingInfo`) | **Retenu** | `readonly struct` immuable qui découple l'affichage UI des types `InputAction` / `InputBinding` d'Unity. |
| **Façade / Point d'entrée unique** (`GameInput`) | **Retenu** | Centralise l'initialisation paresseuse (`Actions`), la recherche (`TryFind`), les resets et la persistance JSON dans `PlayerPrefs`. |
| **Service interne / Encapsulation d'opération** (`InputRebinder`) | **Retenu** | Isole `RebindingOperation`, le timeout (`5s`), les filtres clavier/souris/manette et la restauration des `InputActionMap`. |
| **Composant moteur / Contrôleur cinématique** (`MoverPlayer`) | **Retenu** | Consomme `GameInput.Actions.walk` et `ControlsSettings` pour piloter un `CharacterController` FPS/TPS sans dépendre de l'UI. |
| **Garde d'opération exclusive + `CancellationTokenSource`** | **Écarté** | Jugé trop lourd sur l'ordre d'exécution et la synchronisation UI pour ce besoin ; le `Cancel()` direct dans `InputRebinder.Start()` suffit. |

---

## 3. Détail des composants

### BindingInfo

* Contrat de lecture pour `KeybindingsUI` : `Id`, `ActionName`, `PartName`, `Device`, `Display`.
* Évite d'exposer `UnityEngine.InputSystem` dans la couche de présentation.

### GameInput

* **Cycle de vie** : initialise `PlayerInputAction` au premier accès (`Actions`), charge les overrides JSON depuis `PlayerPrefs` (`input.bindingOverrides`), active `global` et `walk`.
* **Domain Reload** : `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` annule tout rebind en cours, désactive/dispose `_actions` et remet la référence à `null`.
* **Réinitialisation** : `ResetBinding` et `ResetBindings` coupent d'abord l'écoute (`CancelRebind()`), retirent les overrides natifs (`RemoveBindingOverride` / `RemoveAllBindingOverrides()`), puis sauvegardent. `defaut_binding.json` est obsolète.
* **Filtrage** : `GetRebindableBindings()` exclut `global`, les composites, les sticks, `/delta` et les bindings sans `ControlScheme` reconnu (`KeyboardMouse` / `Gamepad`).

### InputRebinder

* **Exclusivité simple** : `Start(...)` appelle `Cancel()` avant de lancer une nouvelle `RebindingOperation`.
* **Isolation des maps** : sauvegarde les `InputActionMap` actives dans `_mapsToRestore`, les coupe pendant l'écoute, puis les réactive dans `Finish()`.
* **Filtres & annulation** :
* Manette : `<Gamepad>`, exclusions `leftStick` / `rightStick`, annulation via `<Gamepad>/start`.
* Clavier/Souris : `<Keyboard>` et `<Mouse>`, exclusions `/position` et `/delta`, annulation via `<Keyboard>/escape`.
* Timeout : `5f`, `OnMatchWaitForAnother(0.1f)`.



### KeybindingsUI

* **Construction** : résout `dynamicBindings`, vide le conteneur et le dictionnaire `_buttons`, puis génère les sections `Clavier / souris` et `Manette`.
* **Affichage** : `Refresh()` met à jour le texte de chaque bouton (`"-"` si `Display` est vide). `Prettify` est un placeholder temporaire (`// TODO` : table de traduction FR/EN).

### MoverPlayer

* **Dépendance matérielle** : `[RequireComponent(typeof(CharacterController))]` ; attend une `cameraTransform` enfant pour le pitch.
* **Cycle d'inputs** : `OnEnable()` active `GameInput.Actions.walk` **sans** `OnDisable()` correspondant, car la map est partagée à l'échelle du jeu.
* **Mouvement (`Move()`)** : lit `walk.move` (`Vector2`), clamp la norme à `1f`, applique `sprintMultiplier` selon `ControlsSettings.SprintMode` (`Hold` / `Toggle`), gère l'ancrage au sol (`-2f`), le saut (`Mathf.Sqrt(jumpHeight * -2f * gravity)`) et la gravité (`-20f`).
* **Caméra (`Look()`)** : actif uniquement si `Cursor.lockState == CursorLockMode.Locked` et `cameraTransform != null`. Distingue souris (degrés/pixel) et manette (degrés/seconde * `Time.deltaTime`), applique `MouseSensitivityX` / `MouseSensitivityY`, `InvertY` et clamp `cameraPitch` sur `[-maxLookAngle, maxLookAngle]`.
* **Interaction physique ponctuelle (`OnControllerColliderHit`)** : applique une impulsion horizontale (`Impulse`) aux `Rigidbody` non-kinématiques heurtés latéralement (ignore le sol sous les pieds via `hit.moveDirection.y < -0.3f`).

---

## 4. Arbitrage : physique vs pratique (`MoverPlayer`)

Le choix retenu privilégie **la pratique et la prévisibilité gameplay** sur la simulation physique pure :

| Dimension | Approche « physique pure » (`Rigidbody`) | Approche retenue (`CharacterController` + impulsion) |
| --- | --- | --- |
| **Contrôle & réactivité** | Glissades, inertie parasites, pentes/escaliers plus délicats à calibrer. | Déplacements francs, arrêt net, saut et `isGrounded` déterministes. |
| **Intégration caméra FPS** | Nécessite souvent un suivi/interpolation supplémentaire pour éviter les micro-saccades. | Rotation yaw sur le corps + pitch clampé sur la caméra enfant, simple à auditer. |
| **Objets dynamiques** | Natif pour tout l'environnement. | Compromis via `OnControllerColliderHit` (`AddForce(..., ForceMode.Impulse)`), suffisant pour pousser des caisses/props. |
| **Limites connues** | Moins adapté à un feeling arcade/FPS strict. | Pas de réaction réaliste aux chocs externes (explosions, recul continu) sans couche dédiée ; `FixedUpdate()` est actuellement vide. |

---

## 5. Invariants et points de vigilance

1. **Une seule écoute active** : tout `Start`, `ResetBinding`, `ResetBindings` ou `ResetStatics` doit passer par `Cancel()` pour éviter deux `RebindingOperation` simultanées.
2. **Restauration garantie des maps** : `Finish()` doit toujours s'exécuter sur `OnComplete` et `OnCancel` ; `RebindingOperation` doit être `Dispose()` et mis à `null`.
3. **Ordre visuel côté UI** : dans `AddRow`, poser `"..."` après `StartRebind` fonctionne de manière synchrone, mais reste sensible à un `Refresh()` déclenché pendant l'ouverture ; garder une trace de l'ID en cours d'écoute côté UI si besoin de durcir l'affichage.
4. **Persistance** : `SaveOverrides()` n'est appelée que sur validation (`onApplied`) ou reset, jamais sur annulation/timeout.
5. **Cohérence des sensibilités dans `Look()`** : `sensX` et `sensY` sont calculés avec un fallback à `1f` si proches de `0`, mais les lignes `yaw` et `pitchDelta` multiplient encore directement par `ControlsSettings.MouseSensitivityX` / `MouseSensitivityY` (à aligner si un réglage à `0` doit vraiment couper la caméra).
6. **Bruit de log en production** : le `Debug.Log` dans `Look()` tourne à chaque frame ; à conditionner ou retirer avant build.


## 5. nomage

DISCLAMER A METTRE