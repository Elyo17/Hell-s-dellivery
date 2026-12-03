using System.Drawing;
using UnityEngine;
using UnityEngine.InputSystem;

public class MoverPlayer : MonoBehaviour
{

    [Header("Inputs")]
    public InputActionReference moveAction; // C'est le vector2 avec Z/Q/S/D
    public InputActionReference lookAction;// Ceci est le vector2 avec le Mouse Delta
    public InputActionReference jumpAction;// Button : Espace / A
    public InputActionReference sprintAction;// Button : Shift / clic stick gauche

    [Header("Références")]
    [SerializeField] private Transform cameraTransform;// Pour la caméra enfant

    [Header("Réglages")]
    [SerializeField] private float speed = 3.0f;
    [SerializeField] private float sprintMultiplier = 1.8f;
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float gamepadSensitivity = 180f; // en degrés par seconde
    [SerializeField] private float maxLookAngle = 85f;

    [Header("Saut / Gravité")]
    [SerializeField] private float jumpHeight = 1.2f;
    [SerializeField] private float gravity = -20f;

    private CharacterController characterController;
    private float cameraPitch = 0f; //angle vertical de la caméra
    private float verticalVelocity = 0f;

    // raph

    public float pickupDistance = 3f;


    // test
    public InputActionReference takeActionRef;
    public InputActionReference lightActionRef;

    public GameObject goLife;
    private TMPro.TextMeshProUGUI _tLife;
    private bool Light = true;
    public GameObject goLight;
    // fin test
    private GameObject colis;

    GameObject colisRegarde;
    GameObject colisMission;









    void OnEnable()
    {
        moveAction.action.Enable();
        lookAction.action.Enable();
        jumpAction.action.Enable();
        sprintAction.action.Enable();
        // test 
        takeActionRef.action.performed += ActionColis;
        takeActionRef.action.Enable();
        lightActionRef.action.performed += ActionLight;
        lightActionRef.action.Enable();
        // fin test
    }

    void OnDisable()
    {
        moveAction.action.Disable();
        lookAction.action.Disable();
        jumpAction.action.Disable();
        sprintAction.action.Disable();
        //test
        takeActionRef.action.performed -= ActionColis;
        lightActionRef.action.performed -= ActionLight;
        //fin test
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        characterController = GetComponent<CharacterController>();

        //Il va cacher et verrouiller le curseur au centre de l'écran
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    //Update is called once per frame
    void Update()
    {
        Move();
        Look();
        UpdateOutline();
        //test
        if (colis != null) _tLife.text = "vie du colis : " + (colis.GetComponent<ColisManager>().Life).ToString() + " %";
        //fin test
    }

    void Move()
    {
        Vector2 stickdirection = moveAction.action.ReadValue<Vector2>();

        // Move character
        Vector3 moveDirection = transform.forward * stickdirection.y + transform.right * stickdirection.x;
        moveDirection = Vector3.ClampMagnitude(moveDirection, 1f);

        // Sprint : tant que la touche est maintenue
        float currentSpeed = sprintAction.action.IsPressed() ? speed * sprintMultiplier : speed;
        Vector3 horizontalVelocity = moveDirection * currentSpeed;

        // Gravité + saut
        if (characterController.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f; // petite force vers le bas pour rester collé au sol
        }

        if (jumpAction.action.WasPressedThisFrame() && characterController.isGrounded)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;

        // Mouvement final
        Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
        characterController.Move(velocity * Time.deltaTime);
    }

    void Look()
    {
        Vector2 lookInput = lookAction.action.ReadValue<Vector2>();

        bool isGamepad = lookAction.action.activeControl?.device is Gamepad;

        Vector2 rotation;
        if (isGamepad)
        {
            // Stick : vitesse de rotation (degrés/seconde), indépendante du framerate
            rotation = lookInput * gamepadSensitivity * Time.deltaTime;
        }
        else
        {
            // Souris : le delta est déjà le mouvement de la frame, pas de deltaTime
            rotation = lookInput * mouseSensitivity;
        }

        // Gauche / droite
        transform.Rotate(Vector3.up, rotation.x);

        // Haut / bas
        cameraPitch -= rotation.y;
        cameraPitch = Mathf.Clamp(cameraPitch, -maxLookAngle, maxLookAngle);
        cameraTransform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }









    //**************** gestion des colis *****************

    public void ActionColis(InputAction.CallbackContext callbackContext)
    {
        if (colis != null) Drop();
        else PickUp();
    }

    public void ActionLight(InputAction.CallbackContext callbackContext)
    {
        if (Light == false)
        {
            goLight.SetActive(true);
            Light = true;
        }
        else
        {
            goLight.SetActive(false);
            Light = false;
        }
    }

    void PickUp()
    {
        if (Physics.Raycast(cameraTransform.position, cameraTransform.forward, out RaycastHit hit, pickupDistance))
        {
            if (hit.collider.CompareTag("Colis"))
            {
                Rigidbody rb = hit.collider.GetComponentInParent<Rigidbody>();

                if (rb != null)
                {
                    colis = rb.gameObject;

                    rb.isKinematic = true;
                    rb.useGravity = false;

                    colis.transform.SetParent(cameraTransform);
                    colis.transform.localPosition = new Vector3(0.5f, -0.3f, 1f);
                    colis.transform.localRotation = Quaternion.identity;
                    goLife.SetActive(true);

                    colis.GetComponent<ColisManager>().SetOutline(false, true);

                    //test
                    //fin test
                }
            }

        }
    }
    void Drop()
    {
        colis.transform.SetParent(null);

        Rigidbody rb = colis.GetComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = true;

        rb.AddForce(((cameraTransform.forward + Vector3.up * 0.3f).normalized) * 5f, ForceMode.Impulse);
        colis.GetComponent<ColisManager>().SetOutline(false, false);

        //test
        goLife.SetActive(false);
        //fin test
        colis = null;
    }

    public GameObject getColis() { return colis; }







    void UpdateOutline()
    {
        if (colis == null)
        {
            GameObject nouveauColis = null;

            if (Physics.Raycast(cameraTransform.position, cameraTransform.forward, out RaycastHit hit, pickupDistance))
            {
                if (hit.collider.CompareTag("Colis"))
                {
                    ColisManager cm = hit.collider.GetComponent<ColisManager>();

                    if (cm != null)
                        nouveauColis = hit.collider.gameObject;
                }
            }

            if (nouveauColis == colisRegarde)
                return;

            if (colisRegarde != null)
                colisRegarde.GetComponent<ColisManager>().SetOutline(false, false);

            colisRegarde = nouveauColis;

            if (colisRegarde != null)
                colisRegarde.GetComponent<ColisManager>().SetOutline(true, false);
        }
    }

    public void enterCar()
    {
        if (colisMission != null) colisMission.GetComponent<ColisManager>().SetOutline(false, true);
    }

    public void exitCar()
    {
        if (colisMission != null) colisMission.GetComponent<ColisManager>().SetOutline(false, false);
    }

    public void setColisMission(GameObject c) { colisMission = c; }








}
