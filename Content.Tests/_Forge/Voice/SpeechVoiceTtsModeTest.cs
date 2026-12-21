using Content.Shared._WF.Voice;
using NUnit.Framework;

namespace Content.Tests._Forge.Voice;

/// <summary>A character speaks with barks or with TTS, never both.</summary>
[TestFixture]
public sealed class SpeechVoiceTtsModeTest
{
    [Test]
    public void TtsTurnsBarksOff()
    {
        var voice = new SpeechVoice { Tts = true }.Clamped();

        Assert.That(voice.Enabled, Is.False);
        Assert.That(voice.Tts, Is.True);
    }

    [Test]
    public void BarksAreTheDefault()
    {
        var voice = new SpeechVoice().Clamped();

        Assert.That(voice.Enabled, Is.True);
        Assert.That(voice.Tts, Is.False);
    }
}
