using System;

public enum ActivationMode { Hold, Toggle }

/// <summary>Réglages de contrôle sauvegardés. Les valeurs initiales sont les défauts.</summary>
[Serializable]
public class ControlsData
{
    public float MouseSensXSlider = 1f;
    public float MouseSensYSlider = 1f;
    public bool InvertYToggle = false;
    public ActivationMode CrouchModeDropdown = ActivationMode.Hold;
    public ActivationMode SprintModeDropdown = ActivationMode.Hold;
    public ActivationMode AimModeDropdown = ActivationMode.Hold;
}