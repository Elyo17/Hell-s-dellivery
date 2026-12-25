using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PlayerInteractor : MonoBehaviour, IHealthReader
{
    [Header("Ciblage")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float interactDistance = 3f;
    [SerializeField] private LayerMask interactableMask = ~0;

    [Header("État local (exemple)")]
    [SerializeField] private float currentHealth = 75f;

    public float CurrentHealth => currentHealth;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;
    }

    private void Update()
    {
        // Remplace par ton GameInput si tu as déjà ton wrapper d'entrée
        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
            return;

        if (playerCamera == null)
        {
            Debug.LogWarning("[PlayerInteractor] Aucune caméra assignée.");
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactableMask))
        {
            Debug.Log("[PlayerInteractor] Aucune cible à portée.");
            return;
        }

        if (!hit.collider.TryGetComponent(out IInteractable target))
        {
            Debug.Log($"[PlayerInteractor] {hit.collider.name} n'est pas interactif.");
            return;
        }

        InteractionContext context = new InteractionContext(gameObject, gameObject);
        Debug.Log($"[PlayerInteractor] Tentative sur {hit.collider.name} (état={target.CurrentState}, frame={context.FrameCount}).");

        if (!target.CanInteract(in context))
        {
            Debug.Log($"[PlayerInteractor] Interaction refusée par {hit.collider.name}.");
            return;
        }

        bool accepted = target.TryInteract(in context);
        Debug.Log($"[PlayerInteractor] Résultat sur {hit.collider.name} : {(accepted ? "OK" : "BLOQUÉ / DOUBLE FRAME")}.");
    }
}