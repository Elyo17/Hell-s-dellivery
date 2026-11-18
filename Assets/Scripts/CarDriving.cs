using UnityEngine;
using UnityEngine.InputSystem;

public class CarDriving : MonoBehaviour
{
    public GameObject car;
    public InputActionReference moveAction;
    public AnimationCurve accelerationCurve = AnimationCurve.Linear(0, 0, 1, 1);
    public float maxSpeed = 20f;
    public float turnSpeed = 100f;
    public float accelerationTime = 3f;

    private float timer = 0f;
    private float currentSpeed = 0f;

    void OnEnable()
    {
        if (moveAction != null)
            moveAction.action.Enable();
    }

    void OnDisable()
    {
        if (moveAction != null)
            moveAction.action.Disable();
    }

    void Start()
    {
        if (car == null)
            car = gameObject;
    }

    void Update()
    {
        Vector2 input = Vector2.zero;

        if (moveAction != null)
        {
            input = moveAction.action.ReadValue<Vector2>();
        }

        float inputVertical = input.y;
        float inputHorizontal = input.x;

        // Accélération avec la courbe
        if (inputVertical != 0f)
        {
            timer = Mathf.Clamp01(timer + Time.deltaTime / accelerationTime);
            float targetSpeed = inputVertical * maxSpeed * accelerationCurve.Evaluate(timer);
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, maxSpeed * Time.deltaTime);
        }
        else
        {
            timer = Mathf.Clamp01(timer - Time.deltaTime / accelerationTime);
            currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, (maxSpeed / accelerationTime) * Time.deltaTime);
        }

        // Déplacement et rotation
        car.transform.Translate(Vector3.forward * (currentSpeed * Time.deltaTime));

        if (Mathf.Abs(currentSpeed) > 0.1f)
        {
            float dir = currentSpeed > 0 ? 1f : -1f;
            car.transform.Rotate(Vector3.up, inputHorizontal * turnSpeed * dir * Time.deltaTime);
        }
    }
}
