## Partie — Utilisation (ce qui compte vraiment)

### 1. Lire une action continue (`Move`, `Look`)

```csharp
Vector2 move = GameInput.Actions.walk.move.ReadValue<Vector2>();
Vector2 look = GameInput.Actions.walk.look.ReadValue<Vector2>();

```

### 2. Lire une action ponctuelle (`Jump`, `Sprint` en mode Toggle)

```csharp
if (GameInput.Actions.walk.jump.WasPressedThisFrame() && characterController.isGrounded)
{
    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
}

```

### 3. Respecter les réglages non-binding (`ControlsSettings`)

```csharp
bool useToggle = ControlsSettings.SprintMode == ActivationMode.Toggle;
bool invertY = ControlsSettings.InvertY;

```

### 4. Couper / réinitialiser proprement les bindings (hors UI)

```csharp
GameInput.CancelRebind();   // si une pause / cinématique est ouverte
GameInput.ResetBindings();  // retour défaut + sauvegarde PlayerPrefs

```

