using UnityEngine;
using UnityEngine.InputSystem;

public class CarDriving : MonoBehaviour
{
    [SerializeField] private GameObject car;
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private AnimationCurve accelerationCurve = AnimationCurve.Linear(0, 0, 1, 1);
    [SerializeField] private float maxSpeed = 20f;
    [SerializeField] private float turnSpeed = 100f;
    [SerializeField] private float accelerationTime = 3f;
    [SerializeField] private float decelerationTime = 1.5f;

    private float _accelProgress;
    private float _currentSpeed;

    private void Awake()
    {
        if (car == null) car = gameObject;
    }

    private void OnEnable()
    {
        moveAction?.action.Enable();
    }

    private void OnDisable()
    {
        moveAction?.action.Disable();
    }

    private void Update()
    {
        Vector2 input = moveAction != null ? moveAction.action.ReadValue<Vector2>() : Vector2.zero;
        float throttle = input.y;
        float steer = input.x;

        if (Mathf.Abs(throttle) > 0.01f)
        {
            float sign = Mathf.Sign(throttle);
            // Si on inverse le sens, on repart proprement depuis 0
            if (Mathf.Abs(_currentSpeed) > 0.05f && Mathf.Sign(_currentSpeed) != sign)
                _accelProgress = Mathf.Max(0f, _accelProgress - Time.deltaTime / Mathf.Max(0.01f, decelerationTime));
            else
                _accelProgress = Mathf.Clamp01(_accelProgress + Time.deltaTime / Mathf.Max(0.01f, accelerationTime));

            float curveValue = Mathf.Max(0f, accelerationCurve.Evaluate(_accelProgress));
            _currentSpeed = sign * maxSpeed * curveValue;
        }
        else
        {
            _accelProgress = Mathf.Clamp01(_accelProgress - Time.deltaTime / Mathf.Max(0.01f, decelerationTime));
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, 0f, (maxSpeed / Mathf.Max(0.01f, decelerationTime)) * Time.deltaTime);
        }

        Transform carTransform = car.transform;
        carTransform.Translate(Vector3.forward * (_currentSpeed * Time.deltaTime), Space.Self);

        if (Mathf.Abs(_currentSpeed) > 0.1f)
        {
            float dir = Mathf.Sign(_currentSpeed);
            carTransform.Rotate(Vector3.up, steer * turnSpeed * dir * Time.deltaTime, Space.World);
        }
    }
}