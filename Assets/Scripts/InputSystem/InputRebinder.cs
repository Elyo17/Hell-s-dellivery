using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

/// <summary>Écoute d'une nouvelle touche. Appelé uniquement par GameInput.</summary>
internal static class InputRebinder
{
    private const float TimeoutSeconds = 5f;

    private static InputActionRebindingExtensions.RebindingOperation _operation;
    private static readonly List<InputActionMap> _mapsToRestore = new List<InputActionMap>();

    public static void Start(InputAction action, int bindingIndex, bool gamepad,
        Action onApplied, Action onFinished)
    {
        Cancel(); // une seule écoute à la fois

        // Toutes les maps actives sont coupées pendant l'écoute
        foreach (InputActionMap map in action.actionMap.asset.actionMaps)
        {
            if (!map.enabled) continue;
            _mapsToRestore.Add(map);
            map.Disable();
        }

        _operation = action.PerformInteractiveRebinding(bindingIndex)
            .WithTimeout(TimeoutSeconds)
            .OnMatchWaitForAnother(0.1f)
            .OnComplete(_ =>
            {
                Finish();
                onApplied?.Invoke();
                onFinished?.Invoke();
            })
            .OnCancel(_ =>
            {
                Finish();
                onFinished?.Invoke();
            });

        if (gamepad)
        {
            _operation.WithControlsHavingToMatchPath("<Gamepad>")
                .WithControlsExcluding("<Gamepad>/leftStick")
                .WithControlsExcluding("<Gamepad>/rightStick")
                .WithCancelingThrough("<Gamepad>/start");
        }
        else
        {
            _operation.WithControlsHavingToMatchPath("<Keyboard>")
                .WithControlsHavingToMatchPath("<Mouse>")
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithCancelingThrough("<Keyboard>/escape");
        }

        _operation.Start();
    }

    public static void Cancel() => _operation?.Cancel(); // déclenche OnCancel

    private static void Finish()
    {
        _operation?.Dispose();
        _operation = null;
        foreach (InputActionMap map in _mapsToRestore) map.Enable();
        _mapsToRestore.Clear();
    }
}