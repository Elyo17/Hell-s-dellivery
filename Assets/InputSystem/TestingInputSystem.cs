using UnityEngine;
using UnityEngine.InputSystem; // Indispensable pour le callback context

public class TestingInputSystem : MonoBehaviour
{
    // Option recommandée (apparaîtra tout en haut dans "Dynamic")
    public void Jump(InputAction.CallbackContext context)
    {
        Debug.Log("Jump exécuté !");
    }
}