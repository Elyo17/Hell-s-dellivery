using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.WSA;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovementTest : MonoBehaviour, PlayerInputAction.IWalkActions
{
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float jumpForce = 6f;

    private Rigidbody rb;
    private Vector3 moveInput;
    private bool callbacksRegistered;
    [SerializeField] private uiLauncher mainMenuLauncher;

    private PlayerInputAction inputs;

    private void Awake()
    {
        inputs =  GameInput.Actions;
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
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

        Vector3 forwardDir = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Vector3 rightDir = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
        Vector3 desiredDir = forwardDir * forward + rightDir * right;
        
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
        UnityEngine.Debug.Log("main menu launcher opening called");
        if (context.performed && rb != null)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
    }

    public void OnOpenMainMenu(InputAction.CallbackContext context)
    {
      UnityEngine.Debug.Log("main menu launcher opening called");
      if (mainMenuLauncher == null)
        {
            mainMenuLauncher = FindFirstObjectByType<uiLauncher>();
        }
        mainMenuLauncher?.OnToggleMenu(context);
    }

    public void OnMoveForward(InputAction.CallbackContext context) { }
    public void OnMoveBackward(InputAction.CallbackContext context) { }
    public void OnMoveToTheLeft(InputAction.CallbackContext context) { }
    public void OnMoveToTheRight(InputAction.CallbackContext context) { }
}


// i had trouble with reference TODO deplace to another file 
public static class GameInput
{
    private static readonly object _lock = new object();
    private static PlayerInputAction _actions;

    public static PlayerInputAction Actions
    {
        get
        {
            if (_actions == null)
            {
                lock (_lock)
                {
                    if (_actions == null)
                        _actions = new PlayerInputAction();
                }
            }
            return _actions;
        }
    }

    public static InputActionAsset Asset => Actions.asset;

    public static void ResetAllOverrides()
    {
        Asset?.RemoveAllBindingOverrides();
    }

    public static void SaveOverrides()
    {
        if (Asset == null) return;
        string overridesJson = Asset.SaveBindingOverridesAsJson();
        PlayerPrefs.SetString("GameInput_BindingOverrides", overridesJson);
        PlayerPrefs.Save();
    }

    public static void LoadOverrides()
    {
        if (Asset == null) return;
        string overridesJson = PlayerPrefs.GetString("GameInput_BindingOverrides", string.Empty);
        if (!string.IsNullOrWhiteSpace(overridesJson))
            Asset.LoadBindingOverridesFromJson(overridesJson);
    }

    public static void Dispose()
    {
        lock (_lock)
        {
            if (_actions == null) return;
            _actions.Dispose();
            _actions = null;
        }
    }
}