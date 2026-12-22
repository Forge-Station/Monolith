using System.Numerics;

namespace Content.Client._WF.Voice; // Partial of the Wolfgate synthesizer, so the namespace is theirs.

/// <summary>Russian letters. Without them Cyrillic text renders as silence.</summary>
public sealed partial class SpeechVoiceSynth
{
    // The Russian "ы" has no English counterpart.
    private static readonly Vector3 Yery = new(340, 1500, 2350);

    private static readonly Consonant Kh = Make(SoundKind.Fricative, 400, 1400, 2400, 1800, 1200, 0.45f);
    private static readonly Consonant Zh = Make(SoundKind.Fricative, 300, 1700, 2500, 2800, 1500, 0.3f, true);
    private static readonly Consonant Sh = Make(SoundKind.Fricative, 300, 1700, 2500, 2800, 1500, 0.6f);
    private static readonly Consonant Shch = Make(SoundKind.Fricative, 300, 2100, 2800, 3800, 1800, 0.6f);
    private static readonly Consonant Ts = Make(SoundKind.Affricate, 300, 1700, 2600, 6000, 2000, 0.5f);
    private static readonly Consonant Ch = Make(SoundKind.Affricate, 300, 2000, 2700, 2800, 1500, 0.4f);

    private static bool IsSpokenLetter(char c)
    {
        return char.IsAsciiLetter(c) || IsRussianLetter(c);
    }

    private static bool IsRussianLetter(char c)
    {
        return c is >= 'А' and <= 'я' or 'Ё' or 'ё';
    }

    /// <summary>The hard and soft signs are part of their word but have no sound of their own.</summary>
    private static bool IsSilentLetter(char c)
    {
        return c is 'ъ' or 'ь' or 'Ъ' or 'Ь';
    }

    /// <summary>
    /// Whether "е", "ё", "ю" or "я" following this character is said with a leading "y": after a vowel or a sign,
    /// as opposed to after a consonant.
    /// </summary>
    private static bool Iotates(char previous)
    {
        return IsSilentLetter(previous) ||
               char.ToLowerInvariant(previous) is 'а' or 'е' or 'ё' or 'и' or 'о' or 'у' or 'ы' or 'э' or 'ю' or 'я';
    }

    private static Blip RussianLetter(char c, bool iotated)
    {
        var onset = iotated ? Y : Silent;

        return c switch
        {
            'а' => Syllable(Silent, Ah),
            'о' => Syllable(Silent, Oh),
            'у' => Syllable(Silent, Oo),
            'э' => Syllable(Silent, Eh),
            'ы' => Syllable(Silent, Yery),
            'и' => Syllable(Silent, Ee),
            'е' => Syllable(onset, Eh),
            'ё' => Syllable(onset, Oh),
            'ю' => Syllable(onset, Oo),
            'я' => Syllable(onset, Ah),
            'й' => Glide(Y),
            'б' => Stop(B),
            'п' => Stop(P),
            'д' => Stop(D),
            'т' => Stop(T),
            'г' => Stop(G),
            'в' => Held(V),
            'ф' => Held(F),
            'з' => Held(Z),
            'с' => Held(S),
            'ж' => Held(Zh),
            'ш' => Held(Sh),
            'щ' => Held(Shch),
            'х' => Held(Kh),
            'ц' => Held(Ts),
            'ч' => Held(Ch),
            'м' => Held(M),
            'н' => Held(N),
            'л' => Glide(L),
            'р' => Glide(R),
            _ => Stop(K),
        };
    }
}
