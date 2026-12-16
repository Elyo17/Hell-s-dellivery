using UnityEngine;
using UnityEngine.InputSystem;

public class CameraGestion : MonoBehaviour
{
    public InputActionReference lookAction;
    public InputActionReference interactAction;

    public float sensitivity = 0.2f;
    public float maxInteractDistance = 5f;

    private float rotationX = 0f;
    private float rotationY = 0f;

    void OnEnable()
    {
        if (lookAction != null)
            lookAction.action.Enable();

        if (interactAction != null)
            interactAction.action.Enable();
    }

    void OnDisable()
    {
        if (lookAction != null)
            lookAction.action.Disable();

        if (interactAction != null)
            interactAction.action.Disable();
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        Vector3 currentRot = transform.localEulerAngles;
        rotationX = currentRot.x;
        rotationY = currentRot.y;
    }

    void Update()
    {
        // Rotation de la caméra avec l'action Look
        if (lookAction != null)
        {
            Vector2 lookInput = lookAction.action.ReadValue<Vector2>();

            rotationX -= lookInput.y * sensitivity;
            rotationX = Mathf.Clamp(rotationX, -80f, 80f);

            rotationY += lookInput.x * sensitivity;

            transform.localRotation = Quaternion.Euler(rotationX, rotationY, 0f);
        }

        // Raycast avec l'action Interact
        if (interactAction != null && (interactAction.action.triggered || interactAction.action.WasPressedThisFrame()))
        {
            Ray ray = new Ray(transform.position, transform.forward);
            Debug.DrawRay(ray.origin, ray.direction * maxInteractDistance, Color.red, 1f);

            if (Physics.Raycast(ray, out RaycastHit hit, maxInteractDistance))
            {
                Debug.Log("Raycast a touché : " + hit.collider.name);
            }
        }
    }
}
