using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
/*
/// <summary>
/// Instance UNIQUE et partagée de PlayerInputAction.
/// Le joueur ET l'UI de rebind doivent utiliser cette instance, sinon le rebind n'a aucun effet en jeu.
/// Les overrides sont chargés automatiquement à la première utilisation (donc au lancement du jeu).
/// </summary>
public static class GameInput
{
    private const string PrefsKey = "InputBindingOverrides";
    private static PlayerInputAction _instance;

    public static PlayerInputAction Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new PlayerInputAction();
                LoadOverrides();
            }
            return _instance;
        }
    }

    public static InputActionAsset Asset => Instance.asset;

    // Utile si "Enter Play Mode Options" (domain reload désactivé) est utilisé
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { _instance = null; }

    public static void SaveOverrides()
    {
        PlayerPrefs.SetString(PrefsKey, Asset.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
    }

    public static void LoadOverrides()
    {
        if (_instance == null) return;
        string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
        if (!string.IsNullOrEmpty(json))
            _instance.asset.LoadBindingOverridesFromJson(json);
    }

    public static void ResetOverrides()
    {
        Asset.RemoveAllBindingOverrides();
        PlayerPrefs.DeleteKey(PrefsKey);
        PlayerPrefs.Save();
    }
}

/// <summary>
/// Génère dynamiquement les lignes de keybindings dans le conteneur "KeybindingsContainer".
/// </summary>
public class KeybindingsUI
{
    // Mets true pour afficher aussi les bindings manette
    public static bool IncludeGamepad = false;

    private const string ContainerName = "KeybindingsContainer";

    // Noms d'affichage (clé = nom de l'action dans l'asset). Sinon on affiche le nom brut.
    private static readonly Dictionary<string, string> FriendlyNames = new Dictionary<string, string>
    {
        { "moveForward", "Avancer" },
        { "moveBackward", "Reculer" },
        { "moveToTheLeft", "Gauche" },
        { "moveToTheRight", "Droite" },
        { "jump", "Sauter" },
        { "interact", "Interagir" },
    };

    private class Row
    {
        public InputAction Action;
        public int BindingIndex;
        public Button Button;
    }

    private readonly VisualElement _container;
    private readonly List<Row> _rows = new List<Row>();
    private bool _rebinding;

    public KeybindingsUI(VisualElement root)
    {
        _container = root.Q<VisualElement>(ContainerName);
        if (_container == null)
            Debug.LogError($"[KeybindingsUI] Conteneur '{ContainerName}' introuvable.");
    }

    // ---------- Construction ----------

    public void Build()
    {
        if (_container == null) return;

        _container.Clear();
        _rows.Clear();

        foreach (var map in GameInput.Asset.actionMaps)
        {
            foreach (var action in map.actions)
            {
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var b = action.bindings[i];
                    if (b.isComposite) continue; // l'en-tête du composite n'est pas rebindable

                    bool gamepad = IsGamepad(b.effectivePath);
                    bool kbm = IsKeyboardMouse(b.effectivePath);
                    if (!kbm && !(gamepad && IncludeGamepad)) continue;

                    AddRow(action, i, gamepad);
                }
            }
        }
        Refresh();
    }

    private void AddRow(InputAction action, int index, bool gamepad)
    {
        var binding = action.bindings[index];

        string label = FriendlyNames.TryGetValue(action.name, out var friendly) ? friendly : action.name;
        if (binding.isPartOfComposite && !string.IsNullOrEmpty(binding.name))
            label += $" ({binding.name})";
        if (gamepad) label += " [Manette]";

        var row = new VisualElement();
        row.AddToClassList("option-row");

        var lbl = new Label(label);
        lbl.AddToClassList("option-label");

        var btn = new Button();
        btn.AddToClassList("keybind-button");
        btn.clicked += () => StartRebind(action, index, btn);

        row.Add(lbl);
        row.Add(btn);
        _container.Add(row);

        _rows.Add(new Row { Action = action, BindingIndex = index, Button = btn });
    }

    /// <summary>Met à jour le texte de tous les boutons (à appeler après Load / Reset).</summary>
    public void Refresh()
    {
        foreach (var r in _rows)
        {
            r.Button.text = InputControlPath.ToHumanReadableString(
                r.Action.bindings[r.BindingIndex].effectivePath,
                InputControlPath.HumanReadableStringOptions.OmitDevice);
        }
    }

    public void ResetToDefault()
    {
        if (_rebinding) return;
        GameInput.ResetOverrides();
        Refresh();
    }

    // ---------- Rebind ----------

    private void StartRebind(InputAction action, int index, Button btn)
    {
        if (_rebinding) return; // un seul rebind à la fois
        _rebinding = true;

        string oldPath = action.bindings[index].effectivePath;
        bool wasEnabled = action.enabled;
        action.Disable(); // obligatoire pendant un rebind

        btn.text = "Appuie sur une touche…";

        var op = action.PerformInteractiveRebinding(index)
            .WithCancelingThrough("<Keyboard>/escape")
            .WithControlsExcluding("<Mouse>/position")
            .WithControlsExcluding("<Mouse>/delta")
            .WithControlsExcluding("<Mouse>/scroll")
            .OnMatchWaitForAnother(0.1f);

        if (IsGamepad(oldPath)) op.WithControlsHavingToMatchPath("<Gamepad>");
        else op.WithControlsExcluding("<Gamepad>");

        op.OnComplete(o =>
            {
                ResolveConflicts(action, index, oldPath);
                Finish(o, action, wasEnabled, save: true);
            })
            .OnCancel(o => Finish(o, action, wasEnabled, save: false))
            .Start();
    }

    private void Finish(InputActionRebindingExtensions.RebindingOperation op, InputAction action, bool wasEnabled, bool save)
    {
        op.Dispose();
        if (wasEnabled) action.Enable();
        _rebinding = false;
        if (save) GameInput.SaveOverrides();
        Refresh();
    }

    /// <summary>
    /// Si la nouvelle touche est déjà utilisée ailleurs : on ÉCHANGE
    /// (l'autre action récupère l'ancienne touche de celle qu'on vient de rebinder).
    /// </summary>
    private void ResolveConflicts(InputAction action, int index, string oldPath)
    {
        string newPath = action.bindings[index].effectivePath;
        if (newPath == oldPath) return;

        foreach (var map in GameInput.Asset.actionMaps)
        {
            foreach (var other in map.actions)
            {
                for (int i = 0; i < other.bindings.Count; i++)
                {
                    if (other == action && i == index) continue;
                    var b = other.bindings[i];
                    if (b.isComposite) continue;
                    if (b.effectivePath == newPath)
                    {
                        other.ApplyBindingOverride(i, oldPath);
                        Debug.Log($"[KeybindingsUI] Conflit sur {newPath} : '{other.name}' reçoit {oldPath}");
                    }
                }
            }
        }
    }

    // ---------- Helpers ----------

    private static bool IsKeyboardMouse(string path) =>
        path != null && (path.StartsWith("<Keyboard>") || path.StartsWith("<Mouse>"));

    private static bool IsGamepad(string path) =>
        path != null && path.StartsWith("<Gamepad>");
}

*/