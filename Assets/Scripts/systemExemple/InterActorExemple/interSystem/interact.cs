using System.Collections.Generic;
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