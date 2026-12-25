namespace Content.Shared._Forge.Voice;

/// <summary>What one listener hears when one speaker talks.</summary>
public enum SpeechOutput : byte
{
    /// <summary>The speaker's message sound.</summary>
    Sound,

    /// <summary>The babble voice.</summary>
    Barks,

    Tts,
}

public static class SpeechOutputRules
{
    /// <summary>
    /// The speaker's choice, or the other voice when the listener has that one switched off, or the message sound when
    /// neither voice is available.
    /// </summary>
    public static SpeechOutput Choose(SpeechOutput preferred, bool barks, bool tts)
    {
        return preferred switch
        {
            SpeechOutput.Barks when barks => SpeechOutput.Barks,
            SpeechOutput.Barks when tts => SpeechOutput.Tts,
            SpeechOutput.Tts when tts => SpeechOutput.Tts,
            SpeechOutput.Tts when barks => SpeechOutput.Barks,
            _ => SpeechOutput.Sound,
        };
    }
}
