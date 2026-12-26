using Content.Client._WF.Voice;
using Content.Shared._WF.Voice;
using NUnit.Framework;

namespace Content.Tests._Forge.Voice;

/// <summary>Russian text must be voiced: the synthesizer used to treat only Latin letters as speech.</summary>
[TestFixture]
public sealed class SpeechVoiceCyrillicTest
{
    private static int Render(string text)
    {
        return new SpeechVoiceSynth().Render(text, new SpeechVoice(), false, new SpeechVoiceBuffers());
    }

    [Test]
    public void EveryRussianLetterIsVoiced(
        [Values("а", "б", "в", "г", "д", "е", "ё", "ж", "з", "и", "й", "к", "л", "м", "н", "о", "п", "р", "с", "т",
            "у", "ф", "х", "ц", "ч", "ш", "щ", "ы", "э", "ю", "я", "Ё", "Я")]
        string letter)
    {
        Assert.That(Render(letter), Is.GreaterThan(0));
    }

    [Test]
    public void SignsAddNoSound()
    {
        Assert.That(Render("конь"), Is.EqualTo(Render("кон")));
        Assert.That(Render("ъь"), Is.Zero);
    }
}
