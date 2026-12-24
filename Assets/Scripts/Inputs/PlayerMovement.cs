using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class MoverPlayer : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private Transform cameraTransform; // caméra enfant

    [Header("Réglages")]
    [SerializeField] private float speed = 3.0f;
    [SerializeField] private float sprintMultiplier = 1.8f;
    [SerializeField] private float mouseSensitivity = 0.1f;   // degrés par pixel
    [SerializeField] private float gamepadSensitivity = 180f; // degrés par seconde
    [SerializeField] private float maxLookAngle = 85f;

    [Header("Saut / Gravité")]
    [SerializeField] private float jumpHeight = 1.2f;
    [SerializeField] private float gravity = -20f;

    [SerializeField] private float pushForce = 2.5f;

private void OnControllerColliderHit(ControllerColliderHit hit)
{
    Rigidbody body = hit.collider.attachedRigidbody;
    if (body == null || body.isKinematic) return;

    // Évite de pousser vers le bas quand on marche sur un objet
    if (hit.moveDirection.y < -0.3f) return;

    Vector3 pushDir = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z).normalized;
    body.AddForce(pushDir * pushForce, ForceMode.Impulse);
}

    private CharacterController characterController;
    private float cameraPitch;
    private float verticalVelocity;
    private bool sprintToggled;

    private void Awake() => characterController = GetComponent<CharacterController>();

    // Pas de Disable() : les actions sont partagées par tout le jeu
    private void OnEnable() => GameInput.Actions.walk.Enable();

    private void Update()
    {
        Move();
        Look();
    }

    private void FixedUpdate()
    {
    }

    private void Move()
    {
        var walk = GameInput.Actions.walk;
        Vector2 input = walk.move.ReadValue<Vector2>();

        Vector3 direction = transform.forward * input.y + transform.right * input.x;
        direction = Vector3.ClampMagnitude(direction, 1f);

        float currentSpeed = IsSprinting(walk.sprint) ? speed * sprintMultiplier : speed;

        if (characterController.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f; // reste collé au sol

        if (walk.jump.WasPressedThisFrame() && characterController.isGrounded)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = direction * currentSpeed + Vector3.up * verticalVelocity;
        characterController.Move(velocity * Time.deltaTime);
    }

    // Respecte le réglage Hold / Toggle du menu
    private bool IsSprinting(InputAction sprint)
    {
        if (ControlsSettings.SprintMode == ActivationMode.Hold)
        {
            sprintToggled = false;
            return sprint.IsPressed();
        }

        if (sprint.WasPressedThisFrame()) sprintToggled = !sprintToggled;
        return sprintToggled;
    }

    private void Look()
    {
      
        if (Cursor.lockState != CursorLockMode.Locked || cameraTransform == null) return;

        float sensX = Mathf.Approximately(ControlsSettings.MouseSensitivityX, 0f) ? 1f : ControlsSettings.MouseSensitivityX;
        float sensY = Mathf.Approximately(ControlsSettings.MouseSensitivityY, 0f) ? 1f : ControlsSettings.MouseSensitivityY;

        InputAction look = GameInput.Actions.walk.look;
        Vector2 rawDelta = look.ReadValue<Vector2>();
        Debug.Log($"Move={GameInput.Actions.walk.move.ReadValue<Vector2>()} Look={rawDelta} Pitch={cameraPitch} Cam={(cameraTransform ? cameraTransform.name : "NULL")}");
        bool isGamepad = look.activeControl?.device is Gamepad;
        float baseSens = isGamepad ? gamepadSensitivity * Time.deltaTime : mouseSensitivity;

        float yaw = rawDelta.x * baseSens * ControlsSettings.MouseSensitivityX;
        float pitchDelta = rawDelta.y * baseSens * ControlsSettings.MouseSensitivityY;

        // Rotation autour de l'axe vertical (gauche / droite)
        transform.Rotate(Vector3.up, yaw, Space.World);

        // Rotation autour de l'axe horizontal des yeux (haut / bas)
        cameraPitch += ControlsSettings.InvertY ? pitchDelta : -pitchDelta;
        cameraPitch = Mathf.Clamp(cameraPitch, -maxLookAngle, maxLookAngle);
        cameraTransform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }
}