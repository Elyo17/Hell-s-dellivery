> *Brouillon généré par IA — à relire, ajuster aux noms exacts de tes scripts et intégrer dans ta doc finale.*

## Implémentation

### Contrats partagés & état

Regroupés dans un même fichier (sans doublon `.cs` orphelin) pour éviter les collisions d'import/compilation dans Unity : `InteractionState`, `IHealthReader`, `InteractionContext` (`readonly struct` passé en `in`) et `IInteractable`.

```csharp
using UnityEngine;

public enum InteractionState
{
    None,
    Hovered,
    Focused,
    Selected,
    Locked
}

public interface IHealthReader
{
    float CurrentHealth { get; }
}

public readonly struct InteractionContext
{
    public readonly GameObject Instigator;
    public readonly GameObject SourceObject;
    public readonly int FrameCount;

    public InteractionContext(GameObject instigator, GameObject sourceObject = null)
    {
        Instigator = instigator;
        SourceObject = sourceObject != null ? sourceObject : instigator;
        FrameCount = Time.frameCount;
    }
}

public interface IInteractable
{
    InteractionState CurrentState { get; }
    bool CanInteract(in InteractionContext context);
    bool TryInteract(in InteractionContext context);
}

```

### Garde anti-double déclenchement (`InteractionFrameGuard`)

Maintient le dernier `Time.frameCount` traité et un `HashSet<int>` d'identifiants d'instance (`GetInstanceID()`). Toute seconde tentative sur la même cible durant la même frame est rejetée avant exécution.

```csharp
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Garde anti-double déclenchement sur une même frame (et anti-boucle simple).
/// </summary>
public sealed class InteractionFrameGuard
{
    private int _lastFrame = -1;
    private readonly HashSet<int> _seenTargetsInFrame = new HashSet<int>();

    public bool TryAcquire(Object target, int frameCount)
    {
        if (frameCount != _lastFrame)
        {
            _lastFrame = frameCount;
            _seenTargetsInFrame.Clear();
        }

        int id = target.GetInstanceID();
        return _seenTargetsInFrame.Add(id);
    }
}

```

### Classe de base (`BaseInteractable`)

Porte l'état sérialisé en lecture protégée (`CurrentState`, mutation via `SetState`), centralise `CanInteract` (blocage si `Locked` ou `Instigator` nul) et `TryInteract` (vérification, acquisition de frame, passage d'état, puis `OnInteract`).

```csharp
using UnityEngine;

public abstract class BaseInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private InteractionState state = InteractionState.None;

    private readonly InteractionFrameGuard _frameGuard = new InteractionFrameGuard();

    public InteractionState CurrentState => state;

    public virtual bool CanInteract(in InteractionContext context)
    {
        return state != InteractionState.Locked && context.Instigator != null;
    }

    public bool TryInteract(in InteractionContext context)
    {
        int frame = context.FrameCount > 0 ? context.FrameCount : Time.frameCount;

        if (!CanInteract(in context))
            return false;

        if (!_frameGuard.TryAcquire(this, frame))
            return false;

        SetState(InteractionState.Selected);
        OnInteract(in context);
        return true;
    }

    protected void SetState(InteractionState nextState)
    {
        state = nextState;
    }

    protected abstract void OnInteract(in InteractionContext context);
}

```

### Émetteur, relais, zones & prérequis

* **Émetteur raycast (`PlayerInteractor`)** : résout la cible au moment de l'entrée via le nouveau Input System / `GameInput`, lance le `Raycast`, vérifie `IInteractable`, puis construit un `InteractionContext(gameObject, gameObject)` à la volée (zéro allocation).
* **Relais & déclencheurs (`PressureSwitch`, `InteractionTriggerZone`)** : `PressureSwitch` conserve `context.Instigator` lors d'un relais objet → objet mais remplace `SourceObject` par `gameObject` pour tracer le saut ; `InteractionTriggerZone` assure la découverte spatiale par `Collider` trigger + filtrage `LayerMask`, sans registre central ni singleton.
* **Prérequis ciblés (`HeavyDoor`)** : lecture à la demande via `TryGetComponent<IHealthReader>()` sur `context.Instigator`, sans élargir `IInteractable` ni exposer l'état interne en `public` mutable.