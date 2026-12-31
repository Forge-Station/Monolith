using Content.Client._Forge.TTS;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.TTS;
using Content.Shared.Humanoid;
using Robust.Shared.Configuration;

namespace Content.Client.Lobby.UI;

public sealed partial class HumanoidProfileEditor
{
    private TTSTab _ttsTab = default!;

    /// <summary>Fills the TTS section of the Voice tab.</summary>
    private void InitializeTts()
    {
        _ttsTab = new TTSTab { VerticalExpand = true };
        _ttsTab.OnVoiceSelected += OnTTSVoiceSelected;
        _ttsTab.OnPreviewRequested += OnTTSPreviewRequested;
        _ttsTab.OnAvailabilityChanged += UpdateTtsControls;
        TtsSection.AddChild(_ttsTab);

        VoiceSections.SetTabTitle(0, Loc.GetString("forge-voice-section-barks"));
        VoiceSections.SetTabTitle(1, Loc.GetString("forge-voice-section-tts"));
    }

    private void UpdateTtsControls()
    {
        var enabled = _cfgManager.GetCVar(ForgeCCVars.TTSEnabled);
        VoiceSections.SetTabVisible(1, enabled);
        _speechVoicePicker.SetTtsAvailable(enabled);
        // The tab header is only laid out again on request.
        VoiceSections.InvalidateMeasure();

        if (!enabled)
            VoiceSections.CurrentTab = 0;

        if (Profile != null)
            _ttsTab.UpdateControls(Profile, Profile.Sex);
    }

    private void OnTTSVoiceSelected(string voiceId)
    {
        SetVoice(voiceId);
        _ttsTab.SetSelectedVoice(voiceId);
    }

    private void SetVoice(string voiceId)
    {
        if (Profile == null)
            return;

        Profile = Profile.WithVoice(voiceId);
        SetDirty();
    }

    private void OnTTSPreviewRequested(string voiceId)
    {
        _entManager.System<TTSSystem>().RequestPreviewTTS(voiceId);
    }
}
