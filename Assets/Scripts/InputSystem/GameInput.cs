using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Point d'entrée unique du système d'input : actions, rebinding et persistance.
/// Initialisé au premier accès.
/// </summary>
public static class GameInput
{
    public const string KeyboardMouse = "KeyboardMouse"; // noms des control schemes
    public const string Gamepad = "Gamepad";
    private const string PrefsKey = "input.bindingOverrides";

    private static PlayerInputAction _actions;

    public static PlayerInputAction Actions
    {
        get
        {
            if (_actions == null) Initialize();
            return _actions;
        }
    }

    private static void Initialize()
    {
        _actions = new PlayerInputAction();
        LoadOverrides();
        _actions.global.Enable();
        _actions.walk.Enable();
    }

    // Nettoie l'état static si le "Domain Reload" est désactivé dans l'éditeur
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        if (_actions == null) return;
        InputRebinder.Cancel();
        _actions.Disable();
        _actions.Dispose();
        _actions = null;
    }

    public static IReadOnlyList<BindingInfo> GetRebindableBindings()
    {
        var result = new List<BindingInfo>();
        InputActionMap global = Actions.global.Get(); // map non configurable

        foreach (InputActionMap map in Actions.asset.actionMaps)
        {
            if (map == global) continue;

            foreach (InputAction action in map.actions)
            {
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    InputBinding binding = action.bindings[i];
                    string device = DeviceOf(binding);
                    // Ignore les en-têtes de composite, les sticks et la visée souris (fixes)
                    if (binding.isComposite || device == null || binding.path.EndsWith("Stick")
                        || binding.path.EndsWith("/delta")) continue;

                    string part = binding.isPartOfComposite ? binding.name : string.Empty;
                    result.Add(new BindingInfo(binding.id, action.name, part, device,
                        action.GetBindingDisplayString(i)));
                }
            }
        }
        return result;
    }

    /// <param name="onFinished">Appelé que le rebind aboutisse ou soit annulé.</param>
    public static void StartRebind(Guid bindingId, Action onFinished)
    {
        if (!TryFind(bindingId, out InputAction action, out int index)) return;
        bool gamepad = DeviceOf(action.bindings[index]) == Gamepad;
        InputRebinder.Start(action, index, gamepad, SaveOverrides, onFinished);
    }

    public static void CancelRebind() => InputRebinder.Cancel();

    public static void ResetBinding(Guid bindingId)
    {
        CancelRebind();
        if (!TryFind(bindingId, out InputAction action, out int index)) return;
        action.RemoveBindingOverride(index);
        SaveOverrides();
    }

    public static void ResetBindings()
    {
        CancelRebind();
        Actions.asset.RemoveAllBindingOverrides();
        SaveOverrides();
    }

    private static string DeviceOf(InputBinding binding)
    {
        if (string.IsNullOrEmpty(binding.groups)) return null;
        if (binding.groups.Contains(KeyboardMouse)) return KeyboardMouse;
        return binding.groups.Contains(Gamepad) ? Gamepad : null;
    }

    private static bool TryFind(Guid id, out InputAction action, out int index)
    {
        foreach (InputActionMap map in Actions.asset.actionMaps)
        {
            foreach (InputAction candidate in map.actions)
            {
                for (int i = 0; i < candidate.bindings.Count; i++)
                {
                    if (candidate.bindings[i].id != id) continue;
                    action = candidate;
                    index = i;
                    return true;
                }
            }
        }
        action = null;
        index = -1;
        return false;
    }

    private static void SaveOverrides()
    {
        PlayerPrefs.SetString(PrefsKey, _actions.asset.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
    }

    private static void LoadOverrides()
    {
        string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
        if (string.IsNullOrEmpty(json)) return;

        try
        {
            _actions.asset.LoadBindingOverridesFromJson(json);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[GameInput] Rebinds illisibles : {ex.Message}");
        }
    }
}