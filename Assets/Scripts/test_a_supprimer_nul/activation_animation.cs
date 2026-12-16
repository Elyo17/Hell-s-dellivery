using UnityEngine;

public class activation_animation : MonoBehaviour
{
    [SerializeField] private Animator playerAnimator;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        playerAnimator.SetBool("IsInCar", true);
    }

    // Update is called once per frame
    void Update()
    {

    }
}
