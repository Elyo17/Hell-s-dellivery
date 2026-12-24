using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

/// <summary>
/// Retrouve les éléments de l'UXML et transmet leurs changements au contrôleur.
/// Les lignes de touches sont construites par KeybindingsUI.
/// </summary>
public class ControlsView
{
    private ControlsController _controller;

    public VisualElement root { get; private set; }
    public Slider MouseSensXSlider { get; private set; }
    public Slider MouseSensYSlider { get; private set; }
    public Toggle InvertYToggle { get; private set; }
    public DropdownField CrouchModeDropdown { get; private set; }
    public DropdownField SprintModeDropdown { get; private set; }
    public DropdownField AimModeDropdown { get; private set; }

    public Dictionary<string, VisualElement> InputFieldsByName { get; } = new Dictionary<string, VisualElement>(StringComparer.Ordinal);

    public void SetController(ControlsController controller) => _controller = controller;

    public void Bind(VisualElement root)
    {
        if (root == null) return;
        this.root = root;
        InputFieldsByName.Clear();

        MouseSensXSlider = Find<Slider>("MouseSensXSlider");
        MouseSensYSlider = Find<Slider>("MouseSensYSlider");
        InvertYToggle = Find<Toggle>("InvertYToggle");
        CrouchModeDropdown = Find<DropdownField>("CrouchModeDropdown");
        SprintModeDropdown = Find<DropdownField>("SprintModeDropdown");
        AimModeDropdown = Find<DropdownField>("AimModeDropdown");

        BindInputEvents();
    }

    private T Find<T>(string name) where T : VisualElement
    {
        T element = root.Q<T>(name);
        if (element != null) InputFieldsByName[name] = element;
        return element;
    }

    public void BindInputEvents()
    {
        if (_controller == null) return;

        MouseSensXSlider?.RegisterValueChangedCallback(evt => _controller.OnMouseSensXSliderChanged(evt.newValue));
        MouseSensYSlider?.RegisterValueChangedCallback(evt => _controller.OnMouseSensYSliderChanged(evt.newValue));
        InvertYToggle?.RegisterValueChangedCallback(evt => _controller.OnInvertYToggleChanged(evt.newValue));
        CrouchModeDropdown?.RegisterValueChangedCallback(evt => _controller.OnCrouchModeDropdownChanged(evt.newValue));
        SprintModeDropdown?.RegisterValueChangedCallback(evt => _controller.OnSprintModeDropdownChanged(evt.newValue));
        AimModeDropdown?.RegisterValueChangedCallback(evt => _controller.OnAimModeDropdownChanged(evt.newValue));
    }
}