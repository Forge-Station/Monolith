using Content.Shared._Forge.Voice;
using NUnit.Framework;

namespace Content.Tests._Forge.Voice;

[TestFixture]
public sealed class SpeechOutputRulesTest
{
    [TestCase(SpeechOutput.Barks, true, true, SpeechOutput.Barks)]
    [TestCase(SpeechOutput.Barks, false, true, SpeechOutput.Tts)]
    [TestCase(SpeechOutput.Barks, false, false, SpeechOutput.Sound)]
    [TestCase(SpeechOutput.Tts, true, true, SpeechOutput.Tts)]
    [TestCase(SpeechOutput.Tts, true, false, SpeechOutput.Barks)]
    [TestCase(SpeechOutput.Tts, false, false, SpeechOutput.Sound)]
    [TestCase(SpeechOutput.Sound, true, true, SpeechOutput.Sound)]
    public void ListenerSettingsPickTheOutput(SpeechOutput preferred, bool barks, bool tts, SpeechOutput expected)
    {
        Assert.That(SpeechOutputRules.Choose(preferred, barks, tts), Is.EqualTo(expected));
    }
}
