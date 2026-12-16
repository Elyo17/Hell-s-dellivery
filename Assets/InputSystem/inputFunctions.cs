using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovementTest : MonoBehaviour, PlayerInputAction.IWalkActions
{
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float jumpForce = 6f;

    private PlayerInputAction inputs;
    private Rigidbody rb;
    private Vector3 moveInput;
    private bool callbacksRegistered;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        RegisterCallbacksOnce();
    }

    private void OnEnable()
    {
        RegisterCallbacksOnce();
        if (inputs != null)
        {
            inputs.walk.Enable();
        }
    }

    private void OnDisable()
    {
        inputs?.walk.Disable();
    }

    private void OnDestroy()
    {
        if (callbacksRegistered && inputs != null)
        {
            inputs.walk.RemoveCallbacks(this);
            callbacksRegistered = false;
        }
        inputs?.Dispose();
        inputs = null;
    }

    private void RegisterCallbacksOnce()
    {
        if (inputs == null)
        {
            inputs = new PlayerInputAction();
        }

        if (!callbacksRegistered)
        {
            inputs.walk.AddCallbacks(this);
            callbacksRegistered = true;
        }
    }

    private void Update()
    {
        if (inputs == null) return;

        float forward = (inputs.walk.moveForward.IsPressed() ? 1f : 0f)
                      - (inputs.walk.moveBackward.IsPressed() ? 1f : 0f);
        float right = (inputs.walk.moveToTheRight.IsPressed() ? 1f : 0f)
                    - (inputs.walk.moveToTheLeft.IsPressed() ? 1f : 0f);

        Vector3 desiredDir = (transform.forward * forward + transform.right * right);
        if (desiredDir.sqrMagnitude > 1f)
            desiredDir.Normalize();

        moveInput = desiredDir * moveSpeed;
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = new Vector3(moveInput.x, rb.linearVelocity.y, moveInput.z);
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.performed && rb != null)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
    }

    public void OnMoveForward(InputAction.CallbackContext context) { }
    public void OnMoveBackward(InputAction.CallbackContext context) { }
    public void OnMoveToTheLeft(InputAction.CallbackContext context) { }
    public void OnMoveToTheRight(InputAction.CallbackContext context) { }
}