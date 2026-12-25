using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.TTS;
using Content.Shared._Forge.Voice;
using Content.Shared._WF.Voice;
using Content.Shared.Speech;
using Robust.Shared.Configuration;
using Robust.Shared.Player;

namespace Content.Server._Forge.Voice;

/// <summary>
/// Decides per listener whether a speaker is heard as barks, TTS or the message sound, so the three never overlap.
/// </summary>
public sealed partial class SpeechOutputSystem : EntitySystem
{
    /// <summary>Longer lines are not sent to TTS.</summary>
    public const int MaxTtsMessageChars = 200;

    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private INetConfigurationManager _netCfg = default!;

    public SpeechOutput Resolve(ICommonSession listener, EntityUid speaker, string message)
    {
        var hasVoice = TryComp<SpeechVoiceComponent>(speaker, out var voice);

        // Speakers nobody set up in the creator, such as NPCs, use TTS and fall back to barks.
        var preferred = SpeechOutput.Tts;
        if (hasVoice)
        {
            preferred = voice!.Voice.Enabled ? SpeechOutput.Barks
                : voice.Voice.Tts ? SpeechOutput.Tts
                : SpeechOutput.Sound;
        }

        var barks = (hasVoice || CompOrNull<SpeechComponent>(speaker)?.SpeechSounds != null)
                    && _netCfg.GetClientCVar(listener.Channel, SpeechVoiceCVars.Enabled);

        var tts = _cfg.GetCVar(ForgeCCVars.TTSEnabled)
                  && message.Length <= MaxTtsMessageChars
                  && CompOrNull<TTSComponent>(speaker)?.VoicePrototypeId != null
                  && _netCfg.GetClientCVar(listener.Channel, ForgeCCVars.LocalTTSEnabled);

        return SpeechOutputRules.Choose(preferred, barks, tts);
    }
}
