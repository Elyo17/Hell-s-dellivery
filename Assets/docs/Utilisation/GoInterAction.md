## Utilisation

En pratique, l'usage tient en trois gestes :

1. **Côté cible** : faire hériter la cible de `BaseInteractable` (pas poser `BaseInteractable` directement, car la classe est `abstract`) et implémenter `OnInteract(in InteractionContext context)`.
2. **Côté appelant** : récupérer `IInteractable` via `TryGetComponent<IInteractable>()`, appeler `TryInteract(in context)` et **vérifier le `bool` retourné** (`true` = exécuté, `false` = refusé ou bloqué par la garde frame).
3. **Côté contexte** : construire `InteractionContext` à la volée (`new InteractionContext(instigator, sourceObject)`), puis le passer en `in`.

### 1. Exemple avec Raycast (joueur → cible)

```csharp
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PlayerRaycastInteractor : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float distance = 3f;
    [SerializeField] private LayerMask interactableMask = ~0;

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
            return;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, distance, interactableMask))
            return;

        if (!hit.collider.TryGetComponent(out IInteractable target))
            return;

        InteractionContext context = new InteractionContext(gameObject, gameObject);
        bool accepted = target.TryInteract(in context);

        if (!accepted)
            Debug.Log($"[Raycast] Refusé ou bloqué sur {hit.collider.name} (état={target.CurrentState}).");
    }
}

```

### 2. Exemple sans Raycast (`OnTriggerEnter` → GameObject / cible)

```csharp
using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class TriggerZoneInteractor : MonoBehaviour
{
    [SerializeField] private LayerMask allowedInstigators = ~0;
    [SerializeField] private GameObject targetObject;

    private void OnTriggerEnter(Collider other)
    {
        if (((1 << other.gameObject.layer) & allowedInstigators) == 0)
            return;

        if (targetObject == null || !targetObject.TryGetComponent(out IInteractable target))
            return;

        // other.gameObject = instigateur (qui entre dans la zone), gameObject = source (la zone)
        InteractionContext context = new InteractionContext(other.gameObject, gameObject);
        bool accepted = target.TryInteract(in context);

        if (!accepted)
            Debug.Log($"[Trigger] Refusé ou bloqué sur {targetObject.name} pour {other.name}.");
    }
}

```

### 3. Lien direct via l'Inspector (objet → objet, ex. levier → porte)

Quand la relation est topologique (ce levier ouvre cette porte précise), une `TriggerZone` n'a pas de sens : tu exposes le `GameObject` (ou `MonoBehaviour` cible) dans l'Inspector et tu résous `IInteractable` à l'appel.

```csharp
using UnityEngine;

public sealed class LeverSwitch : BaseInteractable
{
    [SerializeField] private GameObject linkedTargetObject;
    [SerializeField] private bool singleUse = true;

    protected override void OnInteract(in InteractionContext context)
    {
        if (linkedTargetObject == null)
        {
            Debug.LogWarning($"[LeverSwitch] {name} : aucune cible assignée.");
            return;
        }

        if (!linkedTargetObject.TryGetComponent(out IInteractable target))
        {
            Debug.LogWarning($"[LeverSwitch] {name} : {linkedTargetObject.name} n'implémente pas IInteractable.");
            return;
        }

        // On garde l'Instigator d'origine (le joueur), mais la SourceObject devient le levier
        InteractionContext relayContext = new InteractionContext(context.Instigator, gameObject);
        bool accepted = target.TryInteract(in relayContext);

        if (!accepted)
        {
            Debug.Log($"[LeverSwitch] Relais refusé ou bloqué vers {linkedTargetObject.name}.");
            return;
        }

        SetState(singleUse ? InteractionState.Locked : InteractionState.Focused);
    }
}

```

> **À ne pas faire dans la hiérarchie :** ne glisse **pas** le `GameObject` levier *dans* le `GameObject` porte (ni l'inverse) juste pour « faire le lien ». La hiérarchie Transform sert au placement, à la rotation et au cycle d'activation/désactivation — pas au câblage logique. Imbriquer deux objets interactifs crée vite des effets de bord (désactiver la porte désactive le levier, déplacer la porte déplace le levier, `GetComponentInParent` qui chope le mauvais `IInteractable`). Garde-les séparés dans la scène et relie-les par référence Inspector.

### Points de vigilance (avec exemples)

* **Multi-colliders / script pas sur le même GameObject que le `Collider`**
* *Mauvais cas* : le `BoxCollider` est sur l'enfant `DoorMesh`, mais `HeavyDoor` est sur le parent `DoorRoot` → `hit.collider.TryGetComponent(out IInteractable)` renvoie `false`.
* *Correctif* : garde `Collider` et `IInteractable` sur le même `GameObject`, ou résous explicitement en amont (`hit.collider.GetComponentInParent<IInteractable>()` si ta convention l'autorise).


* **Se fier à `CanInteract` au lieu du `bool` de `TryInteract`**
* *Mauvais cas* : faire `if (target.CanInteract(in ctx)) { target.TryInteract(in ctx); PlayOpenSound(); }` → si `InteractionFrameGuard` bloque le second appel sur la même frame, le son part quand même.
* *Correctif* : utiliser uniquement le retour de `TryInteract` :
```csharp
if (target.TryInteract(in context))
    PlayOpenSound();

```
