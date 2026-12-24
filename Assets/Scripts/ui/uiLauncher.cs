using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Collections;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(UIDocument))]
public class uiLauncher : MonoBehaviour
{
    private RootBackgroundController rootControllerClass;
    private bool isMenuOpen = false;

    public static uiLauncher Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            gameObject.SetActive(false); // empêche OnEnable sur le doublon
            Destroy(gameObject);
            return;
        }

        Instance = this;
        transform.SetParent(null); // DontDestroyOnLoad exige un objet racine
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        Debug.Log($"uiLauncher sur '{name}', UIDocument : {GetComponent<UIDocument>() != null}", this);
        UIDocument rootUxml = GetComponent<UIDocument>();

        if (rootUxml == null)
        {
            Debug.Log("uxml document is null / not selected  mvc generator aborted");
            return;
        }


        VisualElement rootVisualElement = rootUxml.rootVisualElement;
        if (rootUxml == null || rootUxml.rootVisualElement == null)
        {
            Debug.LogError("[uiLauncher] UIDocument ou rootVisualElement null");
            return;
        }

        // init controller and data and view of root uxml
        rootControllerClass = new RootBackgroundController(rootUxml.rootVisualElement);

        Debug.Log("OnEnable called");
        GameInput.Actions.global.openMainMenu.performed += OnToggleMenu;
        Debug.Log("oepen menu biding toggle");
    }

    private void OnDisable()
    {
        GameInput.Actions.global.openMainMenu.performed -= OnToggleMenu;
    }

    public void OnToggleMenu(InputAction.CallbackContext context)
    {
        // On ne réagit qu'à la phase "Performed" pour éviter les doublons (Started/Canceled)
        if (!context.performed) return;
        Debug.Log("toggleMenu called , isMenuOpen :" + isMenuOpen);

        if (isMenuOpen)
        {
            rootControllerClass.Show();
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
        }
        else
        {
            rootControllerClass.Hide();
            UnityEngine.Cursor.lockState = CursorLockMode.Locked;
            UnityEngine.Cursor.visible = false;
        }
        isMenuOpen = !isMenuOpen;
    }
}
