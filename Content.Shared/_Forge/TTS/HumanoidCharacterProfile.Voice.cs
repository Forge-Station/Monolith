using Content.Shared._Forge.TTS;
using Content.Shared.Humanoid;

namespace Content.Shared.Preferences;

public sealed partial class HumanoidCharacterProfile
{
    public string Voice { get; set; } = Humanoid.SharedHumanoidAppearanceSystem.DefaultVoice;

    public HumanoidCharacterProfile WithVoice(string voice)
    {
        return new(this) { Voice = voice };
    }

    /// <summary>Whether a voice prototype is offered for this sex. Unsexed voices and unsexed bodies fit anything.</summary>
    public static bool CanHaveVoice(TTSVoicePrototype voice, Sex sex)
    {
        return sex == Sex.Unsexed || voice.Sex == Sex.Unsexed || voice.Sex == sex;
    }
}
