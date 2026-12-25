using UnityEngine;

public sealed class PressureSwitch : BaseInteractable
{
    [Header("Cible déclenchée (objet -> objet)")]
    [SerializeField] private MonoBehaviour linkedTargetBehaviour;
    [SerializeField] private bool singleUse = false;

    private IInteractable _linkedTarget;

    private void Awake()
    {
        _linkedTarget = linkedTargetBehaviour as IInteractable;
        if (linkedTargetBehaviour != null && _linkedTarget == null)
            Debug.LogWarning($"[PressureSwitch] {name} : linkedTargetBehaviour n'implémente pas IInteractable.");
    }

    public override bool CanInteract(in InteractionContext context)
    {
        if (!base.CanInteract(in context))
            return false;

        if (_linkedTarget != null && !_linkedTarget.CanInteract(in context))
        {
            Debug.Log($"[PressureSwitch] {name} : cible liée indisponible.");
            return false;
        }

        return true;
    }

    protected override void OnInteract(in InteractionContext context)
    {
        Debug.Log($"[PressureSwitch] {name} activé par {context.Instigator?.name} (source={context.SourceObject?.name}).");

        if (_linkedTarget != null)
        {
            // Relais objet -> objet : on garde l'Instigator d'origine, mais on indique la source relais
            InteractionContext relayContext = new InteractionContext(context.Instigator, gameObject);
            bool ok = _linkedTarget.TryInteract(in relayContext);
            Debug.Log($"[PressureSwitch] Relais vers {linkedTargetBehaviour.name} : {(ok ? "OK" : "REFUSÉ")}.");
        }

        // Retour d'état pour ne pas rester bloqué en Selected
        SetState(singleUse ? InteractionState.Locked : InteractionState.Focused);
    }
}