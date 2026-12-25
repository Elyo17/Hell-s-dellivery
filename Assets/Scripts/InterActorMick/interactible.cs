using UnityEngine;



public sealed class HeavyDoor : BaseInteractable
{
    [SerializeField] private float requiredHealth = 50f;

    public override bool CanInteract(in InteractionContext context)
    {
        if (!base.CanInteract(in context))
            return false;

        if (context.Instigator == null)
            return false;

        return context.Instigator.TryGetComponent(out IHealthReader health)
               && health.CurrentHealth >= requiredHealth;
    }

    protected override void OnInteract(in InteractionContext context)
    {
        Debug.Log($"Porte ouverte par {context.Instigator.name}");
        SetState(InteractionState.Locked);
    }
}