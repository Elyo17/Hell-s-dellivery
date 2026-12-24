using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Affiche une ligne par touche configurable. Ne connaît que GameInput.</summary>
public class KeybindingsUI
{
    private readonly VisualElement _container;
    private readonly Dictionary<Guid, Button> _buttons = new Dictionary<Guid, Button>();

    public KeybindingsUI(VisualElement root)
    {
        _container = root?.Q<VisualElement>("dynamicBindings");
    }

    public void Build()
    {
        if (_container == null)
        {
            Debug.LogWarning("[KeybindingsUI] 'dynamicBindings' introuvable.");
            return;
        }

        _container.Clear();
        _buttons.Clear();

        IReadOnlyList<BindingInfo> bindings = GameInput.GetRebindableBindings();
        AddSection("Clavier / souris", GameInput.KeyboardMouse, bindings);
        AddSection("Manette", GameInput.Gamepad, bindings);
        Refresh();
    }

    private void AddSection(string title, string device, IReadOnlyList<BindingInfo> bindings)
    {
        var header = new Label(title);
        header.AddToClassList("option-section-title");
        _container.Add(header);

        foreach (BindingInfo binding in bindings)
        {
            if (binding.Device == device) AddRow(binding);
        }
    }

    private void AddRow(BindingInfo binding)
    {
        Guid id = binding.Id;
        string name = Prettify(binding.ActionName);
        if (binding.PartName.Length > 0) name += $" ({binding.PartName})";

        var row = new VisualElement();
        row.AddToClassList("option-row");

        var label = new Label(name);
        label.AddToClassList("option-label");

        var keyButton = new Button();
        keyButton.AddToClassList("keybind-button");
        keyButton.clicked += () =>
        {
            GameInput.StartRebind(id, Refresh);
            keyButton.text = "..."; // après l'annulation d'une éventuelle écoute précédente
        };

        var resetButton = new Button(() =>
        {
            GameInput.ResetBinding(id);
            Refresh();
        }) { text = "Reset" };
        resetButton.AddToClassList("keybind-reset-button");

        row.Add(label);
        row.Add(keyButton);
        row.Add(resetButton);
        _container.Add(row);
        _buttons[id] = keyButton;
    }

    public void Refresh()
    {
        foreach (BindingInfo binding in GameInput.GetRebindableBindings())
        {
            if (_buttons.TryGetValue(binding.Id, out Button button))
                button.text = string.IsNullOrEmpty(binding.Display) ? "-" : binding.Display;
        }
    }

    public void CancelRebinding() => GameInput.CancelRebind();

    public void ResetToDefault()
    {
        GameInput.ResetBindings();
        Refresh();
    }

    // TODO remplace prettify by a traduction table that has proper name and traduction in anglish /french etc...
    // "moveForward" -> "Move forward"
    private static string Prettify(string name)
    {
        if (string.IsNullOrEmpty(name)) return string.Empty;

        var text = new StringBuilder().Append(char.ToUpper(name[0]));
        for (int i = 1; i < name.Length; i++)
        {
            if (char.IsUpper(name[i])) text.Append(' ');
            text.Append(char.ToLower(name[i]));
        }
        return text.ToString();
    }
}   