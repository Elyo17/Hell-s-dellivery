using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

/// <summary>Section "Contrôles" des options : relie la vue aux réglages.</summary>
public class ControlsController : IUISectionController
{
    private readonly ControlsView _view;
    private readonly KeybindingsUI _keybinds;
    private readonly Dictionary<string, IUISectionController> _childControllers = new Dictionary<string, IUISectionController>();

    /* IsShown ne veut pas forcément dire visible à l'écran :
       un parent caché cache aussi ses enfants. */
    public bool IsShown { get; private set; }

    public ControlsController(VisualElement rootVisualElement)
    {
        _view = new ControlsView();
        _view.SetController(this);
        _view.Bind(rootVisualElement);

        SetChoices(_view.CrouchModeDropdown);
        SetChoices(_view.SprintModeDropdown);
        SetChoices(_view.AimModeDropdown);

        _keybinds = new KeybindingsUI(rootVisualElement);
        _keybinds.Build();
    }

    private static void SetChoices(DropdownField dropdown)
    {
        if (dropdown != null)
            dropdown.choices = new List<string>(Enum.GetNames(typeof(ActivationMode)));
    }

    // ------------------------------------------------ Load / Save / UpdateUi / Reset

    public void Load(bool LoadChildren = true)
    {
        ControlsSettings.Load();
        UpdateUi(false);

        if (!LoadChildren) return;
        foreach (var child in _childControllers.Values)
        {
            child.Load();
            child.UpdateUi();
        }
    }

    // Les touches sont sauvegardées par GameInput au moment du rebind
    public void Save(bool SaveChildren = true)
    {
        ControlsSettings.Save();

        if (!SaveChildren) return;
        foreach (var child in _childControllers.Values)
            child.Save(true);
    }

    public void UpdateUi(bool UpdateChildren = true)
    {
        ControlsData data = ControlsSettings.Data;
        _view.MouseSensXSlider?.SetValueWithoutNotify(data.MouseSensXSlider);
        _view.MouseSensYSlider?.SetValueWithoutNotify(data.MouseSensYSlider);
        _view.InvertYToggle?.SetValueWithoutNotify(data.InvertYToggle);
        _view.CrouchModeDropdown?.SetValueWithoutNotify(data.CrouchModeDropdown.ToString());
        _view.SprintModeDropdown?.SetValueWithoutNotify(data.SprintModeDropdown.ToString());
        _view.AimModeDropdown?.SetValueWithoutNotify(data.AimModeDropdown.ToString());
        _keybinds.Refresh();

        if (!UpdateChildren) return;
        foreach (var child in _childControllers.Values)
            child.UpdateUi();
    }

    public void ResetAllToDefault()
    {
        ControlsSettings.ResetToDefault();
        ControlsSettings.Save();
        _keybinds.ResetToDefault();
        UpdateUi(true);
    }

    // ------------------------------------------------ Visibilité

    public void Show()
    {
        IsShown = true;
        if (_view.root != null)
            _view.root.style.display = DisplayStyle.Flex;
    }

    public void Hide()
    {
        IsShown = false;
        _keybinds.CancelRebinding(); // ne pas rester en écoute menu fermé
        if (_view.root != null)
            _view.root.style.display = DisplayStyle.None;
    }

    public void HideAllChildren()
    {
        foreach (var child in _childControllers.Values)
            child.Hide();
    }

    // ------------------------------------------------ Callbacks de la vue

    public void OnMouseSensXSliderChanged(float value) => ControlsSettings.Data.MouseSensXSlider = value;
    public void OnMouseSensYSliderChanged(float value) => ControlsSettings.Data.MouseSensYSlider = value;
    public void OnInvertYToggleChanged(bool value) => ControlsSettings.Data.InvertYToggle = value;

    public void OnCrouchModeDropdownChanged(string value)
    {
        if (Enum.TryParse(value, out ActivationMode mode)) ControlsSettings.Data.CrouchModeDropdown = mode;
    }

    public void OnSprintModeDropdownChanged(string value)
    {
        if (Enum.TryParse(value, out ActivationMode mode)) ControlsSettings.Data.SprintModeDropdown = mode;
    }

    public void OnAimModeDropdownChanged(string value)
    {
        if (Enum.TryParse(value, out ActivationMode mode)) ControlsSettings.Data.AimModeDropdown = mode;
    }
}