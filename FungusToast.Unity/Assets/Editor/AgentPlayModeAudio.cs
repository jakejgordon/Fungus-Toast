using UnityEditor;
using UnityEditorInternal;

/// <summary>
/// Keeps coding agents' Play Mode sessions silent without touching builds or Jake's own play.
/// An agent enters Play Mode through the Unity CLI or MCP while another app (the agent's) has focus,
/// so when Play Mode starts with the Editor in the background, the Editor's audio is muted
/// (the same switch as the Game view's Mute Audio button) and the previous state comes back on exit.
/// Pressing Play yourself happens with the Editor focused, so it is untouched.
/// Agents can also call <see cref="MuteUntilPlayModeEnds"/> before <c>editor_play</c> to cover the
/// case where the Editor happens to be focused. Editor-only: nothing here ships in a player build.
/// Turn the automatic mute off from Fungus Toast > Mute Background Play Mode.
/// </summary>
[InitializeOnLoad]
public static class AgentPlayModeAudio
{
    private const string MenuPath = "Fungus Toast/Mute Background Play Mode";
    private const string AutoMutePrefKey = "FungusToast.AgentPlayModeAudio.AutoMute";
    private const string ActiveSessionKey = "FungusToast.AgentPlayModeAudio.Active";
    private const string PreviousMuteSessionKey = "FungusToast.AgentPlayModeAudio.PreviousMute";

    static AgentPlayModeAudio()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private static bool AutoMuteEnabled
    {
        get => EditorPrefs.GetBool(AutoMutePrefKey, true);
        set => EditorPrefs.SetBool(AutoMutePrefKey, value);
    }

    private static bool IsActive => SessionState.GetBool(ActiveSessionKey, false);

    /// <summary>
    /// Mutes Editor audio now and restores the previous state when Play Mode next ends.
    /// Safe to call more than once; for agents, call it right before <c>editor_play</c>.
    /// </summary>
    public static string MuteUntilPlayModeEnds()
    {
        if (!IsActive)
        {
            SessionState.SetBool(PreviousMuteSessionKey, EditorUtility.audioMasterMute);
            SessionState.SetBool(ActiveSessionKey, true);
        }

        EditorUtility.audioMasterMute = true;
        return "Editor audio muted until Play Mode ends.";
    }

    /// <summary>Restores the audio state saved by <see cref="MuteUntilPlayModeEnds"/>, if any.</summary>
    public static string RestoreAudio()
    {
        if (!IsActive)
        {
            return "Nothing to restore.";
        }

        EditorUtility.audioMasterMute = SessionState.GetBool(PreviousMuteSessionKey, false);
        SessionState.EraseBool(ActiveSessionKey);
        SessionState.EraseBool(PreviousMuteSessionKey);
        return EditorUtility.audioMasterMute ? "Editor audio restored (still muted)." : "Editor audio restored.";
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange change)
    {
        switch (change)
        {
            case PlayModeStateChange.ExitingEditMode:
                if (AutoMuteEnabled && !InternalEditorUtility.isApplicationActive)
                {
                    MuteUntilPlayModeEnds();
                }

                break;
            case PlayModeStateChange.EnteredPlayMode:
                // Re-assert after the domain reload in case the Game view reapplied its own setting.
                if (IsActive)
                {
                    EditorUtility.audioMasterMute = true;
                }

                break;
            case PlayModeStateChange.EnteredEditMode:
                RestoreAudio();
                break;
        }
    }

    [MenuItem(MenuPath, priority = 2000)]
    private static void ToggleAutoMute()
    {
        AutoMuteEnabled = !AutoMuteEnabled;
    }

    [MenuItem(MenuPath, true)]
    private static bool ToggleAutoMuteValidate()
    {
        Menu.SetChecked(MenuPath, AutoMuteEnabled);
        return true;
    }
}
