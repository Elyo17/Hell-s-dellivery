using System;
using UnityEngine;

/// <summary>Source unique des réglages de contrôle, pour l'UI et le gameplay.</summary>
public static class ControlsSettings
{
    private const string PrefsKey = "controls";
    private static ControlsData _data;

    public static ControlsData Data => _data ??= Read();

    public static float MouseSensitivityX => Data.MouseSensXSlider;
    public static float MouseSensitivityY => Data.MouseSensYSlider;
    public static bool InvertY => Data.InvertYToggle;
    public static ActivationMode CrouchMode => Data.CrouchModeDropdown;
    public static ActivationMode SprintMode => Data.SprintModeDropdown;
    public static ActivationMode AimMode => Data.AimModeDropdown;

    public static void Load() => _data = Read();

    public static void Save()
    {
        PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    public static void ResetToDefault() => _data = new ControlsData();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _data = null;

    private static ControlsData Read()
    {
        string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
        if (string.IsNullOrWhiteSpace(json)) return new ControlsData();

        try
        {
            return JsonUtility.FromJson<ControlsData>(json) ?? new ControlsData();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[ControlsSettings] Sauvegarde illisible : {ex.Message}");
            return new ControlsData();
        }
    }
}