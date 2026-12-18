using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class KeybindingsUI
{
    private readonly VisualElement _root;
    private readonly ControlsData _data;
    private readonly Action<string> _onRebindRequested;

    private readonly List<string> _actionNames = new List<string>();
    private readonly Dictionary<string, Button> _buttonsByAction = new Dictionary<string, Button>();

    private ControlsData _defaultData;
    private VisualElement _container;

    public KeybindingsUI(
        VisualElement root,
        ControlsData data,
        Action<string> onRebindRequested,
        IEnumerable<string> actionNames = null,
        TextAsset defaultBindingsJson = null)
    {
        _root = root;
        _data = data;
        _onRebindRequested = onRebindRequested;

        if (actionNames != null)
            _actionNames.AddRange(actionNames);

        LoadDefaultBindings(defaultBindingsJson);
    }

    public void SetActions(IEnumerable<string> actionNames)
    {
        _actionNames.Clear();
        if (actionNames != null)
            _actionNames.AddRange(actionNames);
    }

    public void LoadDefaultBindings(TextAsset defaultBindingsJson = null, string resourcesPath = "Input/default_bindings")
    {
        string json = defaultBindingsJson != null ? defaultBindingsJson.text : null;

        if (string.IsNullOrWhiteSpace(json) && !string.IsNullOrWhiteSpace(resourcesPath))
        {
            var asset = Resources.Load<TextAsset>(resourcesPath);
            if (asset != null)
                json = asset.text;
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            _defaultData = new ControlsData();
            return;
        }

        try
        {
            _defaultData = JsonUtility.FromJson<ControlsData>(json) ?? new ControlsData();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[KeybindingsUI] JSON par défaut invalide : {ex.Message}");
            _defaultData = new ControlsData();
        }
    }

    public void Build()
    {
        _container = _root?.Q<VisualElement>("dynamicBindings");
        if (_container == null)
        {
            Debug.LogWarning("[KeybindingsUI] VisualElement 'dynamicBindings' introuvable.");
            return;
        }

        if (_actionNames.Count == 0)
            PopulateActionNamesFromAsset(GameInput.Asset);

        _container.Clear();
        _buttonsByAction.Clear();

        foreach (string actionName in _actionNames)
        {
            if (string.IsNullOrWhiteSpace(actionName)) continue;

            var row = new VisualElement { name = $"row_{actionName}" };
            row.AddToClassList("option-row");

            var label = new Label(actionName);
            label.AddToClassList("option-label");

            var button = new Button { name = $"btn_{actionName}" };
            button.AddToClassList("keybind-button");
            button.RegisterCallback<ClickEvent>(_ => _onRebindRequested?.Invoke(actionName));

            row.Add(label);
            row.Add(button);
            _container.Add(row);

            _buttonsByAction[actionName] = button;
        }

        Refresh();
    }

    public void Refresh()
    {
        if (_data == null) return;

        foreach (var pair in _buttonsByAction)
        {
            string actionName = pair.Key;
            Button button = pair.Value;
            if (button == null) continue;

            string path = _data.GetBinding(actionName);
            if (string.IsNullOrEmpty(path))
                path = GetDefaultBinding(actionName);

            button.text = FormatBindingDisplay(path);
        }
    }

    public void UpdateBindingDisplay(string actionName, string pathOrDisplay)
    {
        if (string.IsNullOrEmpty(actionName)) return;

        if (!_buttonsByAction.TryGetValue(actionName, out var button) || button == null)
            button = _container?.Q<Button>($"btn_{actionName}");

        if (button != null)
            button.text = FormatBindingDisplay(pathOrDisplay);
    }

    public void ResetToDefault(InputActionAsset targetAsset = null)
    {
        if (_data == null) return;

        var asset = targetAsset ?? GameInput.Asset;
        asset?.RemoveAllBindingOverrides();

        _data.bindings.Clear();

        foreach (string actionName in _actionNames)
        {
            string defaultPath = GetDefaultBinding(actionName);
            if (string.IsNullOrEmpty(defaultPath)) continue;

            _data.SetBinding(actionName, defaultPath);

            var action = asset?.FindAction(actionName, throwIfNotFound: false);
            if (action != null && action.bindings.Count > 0)
            {
                action.RemoveBindingOverride(0);
                action.ApplyBindingOverride(0, defaultPath);
            }
        }

        Refresh();
    }

    public string GetDefaultBinding(string actionName)
    {
        return _defaultData?.GetBinding(actionName) ?? string.Empty;
    }

    private void PopulateActionNamesFromAsset(InputActionAsset asset)
    {
        _actionNames.Clear();
        if (asset == null) return;

        foreach (var map in asset.actionMaps)
        {
            foreach (var action in map.actions)
            {
                _actionNames.Add(action.name);
            }
        }
    }

    private static string FormatBindingDisplay(string pathOrDisplay)
    {
        if (string.IsNullOrWhiteSpace(pathOrDisplay))
            return "-";

        if (!pathOrDisplay.Contains("/"))
            return pathOrDisplay;

        try
        {
            return InputControlPath.ToHumanReadableString(
                pathOrDisplay,
                InputControlPath.HumanReadableStringOptions.OmitDevice);
        }
        catch
        {
            return pathOrDisplay;
        }
    }
}