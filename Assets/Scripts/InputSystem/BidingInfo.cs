using System;

/// <summary>Description d'un binding, telle que l'affichage la voit.</summary>
public readonly struct BindingInfo
{
    public Guid Id { get; }
    public string ActionName { get; }
    public string PartName { get; }   // "up", "down"... ou vide
    public string Device { get; }     // "KeyboardMouse" ou "Gamepad"
    public string Display { get; }    // texte de la touche

    public BindingInfo(Guid id, string actionName, string partName, string device, string display)
    {
        Id = id;
        ActionName = actionName;
        PartName = partName;
        Device = device;
        Display = display;
    }
}