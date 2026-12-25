using System.Text;
using Content.Server.Chat.Systems;
using Content.Server.Speech;
using Content.Shared._Forge.LivingNpc;
using Content.Shared._Forge.LivingNpc.Components;
using Content.Shared._Forge.LivingNpc.Prototypes;
using Content.Shared.Chat;
using Content.Shared.IdentityManagement;
using Content.Shared.Interaction;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Forge.LivingNpc;

public sealed partial class LivingNpcSocialSystem : EntitySystem
{
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private LivingNpcArrestSystem _arrest = default!;
    [Dependency] private LivingNpcMemorySystem _memory = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private static readonly string[] InsultStems =
    {
        "дурак", "дура", "идиот", "мудак", "мудил", "придур", "кретин", "тупиц", "дебил", "гандон", "гондон", "долбоеб",
        "долбаеб", "далбаеб", "далбоеб", "уебок", "уебищ", "уебан", "ублюд", "урод", "мраз", "подонок", "сволоч",
        "говнюк", "говноед", "хуесос", "выродок", "недоумок", "имбецил", "олух", "козлин",
        "idiot", "asshole", "moron", "bastard", "dumbass", "dickhead", "motherfuck", "shithead",
    };

    private static readonly string[] InsultWords =
    {
        "сука", "сучка", "сучара", "тупой", "тупая", "тупые", "лох", "лошара", "лохи", "козел", "чмо", "тварь",
        "мудень", "говно", "затрахаю", "заткнись", "stupid", "bitch", "dumb", "loser", "jerk",
    };

    /// <summary>Rude only to an officer. To a janitor it is the job.</summary>
    private static readonly string[] OfficerInsultWords = { "мусор", "мусора", "мент", "менты", "pig", "pigs" };

    private static readonly string[] InsultPhrases =
    {
        "fuck you", "fuck off", "shut up", "screw you", "пошел ты", "пошла ты", "пошел нахуй", "пошел на хуй",
        "иди нахуй", "иди на хуй", "иди в жопу", "пошел в жопу", "закрой рот",
    };

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<LivingNpcComponent, ListenEvent>(OnListen);
        SubscribeLocalEvent<LivingNpcComponent, InteractHandEvent>(OnInteract);
    }

    private void OnInteract(Entity<LivingNpcComponent> ent, ref InteractHandEvent args)
    {
        if (args.Handled || !CanReply(ent) || ent.Comp.CurrentIntent == LivingNpcIntent.Arrest)
            return;

        if (!TryComp<LivingNpcMemoryComponent>(ent, out var memory) ||
            !TryComp<LivingNpcSocialComponent>(ent, out var social))
            return;

        _memory.NoteSeen(ent, memory, args.User);
        social.Greeted.Add(args.User);
        ent.Comp.ConversationPartner = args.User;
        ent.Comp.CurrentTarget = args.User;

        var name = Identity.Name(args.User, EntityManager, ent);
        var reputation = _memory.GetReputation(memory, args.User);
        var kind = reputation <= -0.35f
            ? LivingNpcSpeechKind.Insult
            : LivingNpcSpeechKind.Greeting;

        // Being poked is no insult, whatever they think of the visitor.
        ent.Comp.QueuedSpeech = PickLine(ent.Comp, kind, name);
        SwitchToConverse(ent.Comp, args.User);
        HurryReply(ent.Comp);
    }

    private void OnListen(Entity<LivingNpcComponent> ent, ref ListenEvent args)
    {
        if (args.Source == ent.Owner || !CanReply(ent))
            return;

        if (!TryComp<LivingNpcMemoryComponent>(ent, out var memory) ||
            !TryComp<LivingNpcSocialComponent>(ent, out var social))
            return;

        if (!InRange(ent, args.Source, social.ChatRange + 1.5f))
            return;

        _memory.NoteSeen(ent, memory, args.Source);
        memory.LastSpeaker = args.Source;
        memory.LastHeardPhrase = args.Message;

        if (AsksWhatFor(args.Message) && _arrest.TryExplain(ent, ent.Comp, args.Source))
            return;

        var kind = Classify(ent, args.Message);
        if (kind == LivingNpcSpeechKind.None)
            return;

        if (ent.Comp.CurrentIntent == LivingNpcIntent.Arrest)
        {
            if (_timing.CurTime < social.NextRetort)
                return;

            social.NextRetort = _timing.CurTime + TimeSpan.FromSeconds(_random.NextFloat(3f, 5f));
            _arrest.Retort(ent, ent.Comp, args.Source, kind == LivingNpcSpeechKind.Insult);
            return;
        }

        // Don't let every NPC in a crowd answer at once.
        var chance = kind == LivingNpcSpeechKind.NameCall || ent.Comp.ConversationPartner == args.Source
            ? 1f
            : 0.35f + ent.Comp.Personality.Extraversion * 0.5f;

        if (kind == LivingNpcSpeechKind.Other)
            chance *= 0.4f;

        // NPCs answering each other would never stop.
        var fromNpc = HasComp<ActiveLivingNpcComponent>(args.Source);
        if (fromNpc)
            chance *= 0.3f;

        // Whoever stands closest is the one spoken to. The others mostly leave the answer to them.
        if (!fromNpc)
        {
            var addressed = IsClosest(ent, args.Source, out var amongPlayers);
            if (addressed && (!amongPlayers || kind != LivingNpcSpeechKind.Other))
                chance = 1f;
            else if (!addressed && kind != LivingNpcSpeechKind.NameCall)
                chance *= 0.3f;
        }

        if (!_random.Prob(chance))
            return;

        var name = Identity.Name(args.Source, EntityManager, ent);
        QueueReply(ent, memory, args.Source, kind, name);
        SwitchToConverse(ent.Comp, args.Source);
        social.Greeted.Add(args.Source);
        if (!fromNpc)
            HurryReply(ent.Comp);
    }

    /// <summary>
    /// Whether no other living NPC is closer to the speaker, and whether a player is, who is more likely the one meant.
    /// </summary>
    private bool IsClosest(EntityUid uid, EntityUid speaker, out bool amongPlayers)
    {
        amongPlayers = false;
        var map = Transform(speaker).MapID;
        var origin = _transform.GetWorldPosition(speaker);
        var own = (_transform.GetWorldPosition(uid) - origin).LengthSquared();

        var npcs = EntityQueryEnumerator<ActiveLivingNpcComponent, TransformComponent>();
        while (npcs.MoveNext(out var other, out _, out var xform))
        {
            if (other != uid && other != speaker && xform.MapID == map
                && (_transform.GetWorldPosition(xform) - origin).LengthSquared() < own)
                return false;
        }

        var players = EntityQueryEnumerator<ActorComponent, TransformComponent>();
        while (players.MoveNext(out var other, out _, out var xform))
        {
            if (other == speaker || xform.MapID != map || !_mobState.IsAlive(other)
                || (_transform.GetWorldPosition(xform) - origin).LengthSquared() >= own)
                continue;

            amongPlayers = true;
            break;
        }

        return true;
    }

    /// <summary>Whether the brain is running and not busy saving its skin.</summary>
    private bool CanReply(Entity<LivingNpcComponent> ent)
    {
        return HasComp<ActiveLivingNpcComponent>(ent)
               && _mobState.IsAlive(ent.Owner)
               && ent.Comp.CurrentIntent is not (LivingNpcIntent.Flee or LivingNpcIntent.Fight);
    }

    /// <summary>Someone is waiting for an answer: the usual pause between lines shrinks to a natural beat.</summary>
    private void HurryReply(LivingNpcComponent npc)
    {
        var soon = _timing.CurTime + TimeSpan.FromSeconds(_random.NextFloat(0.6f, 1.6f));
        if (npc.NextUtterance > soon || npc.NextUtterance <= _timing.CurTime)
            npc.NextUtterance = soon;
    }

    public bool TrySay(EntityUid uid, LivingNpcComponent npc, string message)
    {
        return _timing.CurTime >= npc.NextUtterance && SayNow(uid, npc, message);
    }

    /// <summary>Says something without waiting for the pause between lines to pass.</summary>
    public bool SayNow(EntityUid uid, LivingNpcComponent npc, string message)
    {
        if (string.IsNullOrWhiteSpace(message) || !_mobState.IsAlive(uid))
            return false;

        _chat.TrySendInGameICMessage(uid, message, InGameICChatType.Speak, false);
        var gap = MathHelper.Lerp(
            4.5f,
            14f,
            1f - npc.Personality.Extraversion);
        npc.NextUtterance = _timing.CurTime + TimeSpan.FromSeconds(gap + _random.NextFloat(0f, 4f));
        npc.Mood.SocialNeed = Math.Clamp(npc.Mood.SocialNeed - 0.18f, 0f, 1f);
        npc.Mood.Happiness = Math.Clamp(npc.Mood.Happiness + 0.03f, 0f, 1f);
        npc.QueuedSpeech = null;
        return true;
    }

    public bool TryEmote(EntityUid uid, LivingNpcComponent npc, string emoteId)
    {
        if (string.IsNullOrWhiteSpace(emoteId) || _timing.CurTime < npc.NextEmote)
            return false;

        _chat.TryEmoteWithChat(uid, emoteId, ignoreActionBlocker: true);
        npc.NextEmote = _timing.CurTime + TimeSpan.FromSeconds(6f + _random.NextFloat(0f, 8f));
        return true;
    }

    public bool TryCustomEmote(EntityUid uid, LivingNpcComponent npc, string locId)
    {
        if (_timing.CurTime < npc.NextEmote)
            return false;

        _chat.TrySendInGameICMessage(uid, Loc.GetString(locId), InGameICChatType.Emote, false);
        npc.NextEmote = _timing.CurTime + TimeSpan.FromSeconds(8f + _random.NextFloat(0f, 6f));
        return true;
    }

    public string? PickLine(LivingNpcComponent npc, LivingNpcSpeechKind kind, string? name = null)
    {
        return name == null ? PickLine(npc, kind, Array.Empty<(string, object)>()) : PickLine(npc, kind, ("name", name));
    }

    public string? PickLine(LivingNpcComponent npc, LivingNpcSpeechKind kind, params (string, object)[] args)
    {
        if (!_prototypes.TryIndex(npc.DialogueId, out var dialogue))
            return null;

        var lines = kind switch
        {
            LivingNpcSpeechKind.Greeting => dialogue.Greetings,
            LivingNpcSpeechKind.Farewell => dialogue.Farewells,
            LivingNpcSpeechKind.HowAreYou => dialogue.HowAreYou,
            LivingNpcSpeechKind.Thanks => dialogue.Thanks,
            LivingNpcSpeechKind.Insult => dialogue.Insults,
            LivingNpcSpeechKind.Help => dialogue.Help,
            LivingNpcSpeechKind.Work => dialogue.Work,
            LivingNpcSpeechKind.Hunger => dialogue.Hunger,
            LivingNpcSpeechKind.Fear => dialogue.Fear,
            LivingNpcSpeechKind.Anger => dialogue.Anger,
            LivingNpcSpeechKind.SmallTalk => dialogue.SmallTalk,
            LivingNpcSpeechKind.NpcChat => dialogue.NpcChat,
            LivingNpcSpeechKind.ArrestOrder => dialogue.ArrestOrder,
            LivingNpcSpeechKind.ArrestFlee => dialogue.ArrestFlee,
            LivingNpcSpeechKind.ArrestResist => dialogue.ArrestResist,
            LivingNpcSpeechKind.ArrestSentence => dialogue.ArrestSentence,
            LivingNpcSpeechKind.ArrestReason => dialogue.ArrestReason,
            LivingNpcSpeechKind.ArrestLost => dialogue.ArrestLost,
            LivingNpcSpeechKind.ArrestNoCell => dialogue.ArrestNoCell,
            LivingNpcSpeechKind.ArrestHush => dialogue.ArrestHush,
            LivingNpcSpeechKind.Release => dialogue.Release,
            LivingNpcSpeechKind.ReleaseBye => dialogue.ReleaseBye,
            LivingNpcSpeechKind.Reply => dialogue.Replies.Count > 0 ? dialogue.Replies : dialogue.SmallTalk,
            LivingNpcSpeechKind.Idle => dialogue.Idle,
            _ => dialogue.Idle,
        };

        if (lines.Count == 0)
            lines = dialogue.Idle;
        if (lines.Count == 0)
            return null;

        return Loc.GetString(_random.Pick(lines), args);
    }

    /// <summary>Whether this is somebody asking what they are being arrested for.</summary>
    public static bool AsksWhatFor(string message)
    {
        var words = SplitWords(message);
        return HasWord(words, "почему", "why") || HasPhrase(words, "за что", "в чем дело", "what for", "what did i do");
    }

    /// <summary>Guesses what was said to the NPC. Works on whole words, so that one word inside another means nothing.</summary>
    public LivingNpcSpeechKind Classify(Entity<LivingNpcComponent> npc, string message)
    {
        var words = SplitWords(Unstutter(message));
        if (words.Count == 0)
            return LivingNpcSpeechKind.None;

        // Rudeness first: "hi, idiot" is not a greeting.
        if (HasStem(words, InsultStems)
            || HasWord(words, InsultWords)
            || HasComp<LivingNpcSecurityComponent>(npc) && HasWord(words, OfficerInsultWords)
            || HasPhrase(words, InsultPhrases))
            return LivingNpcSpeechKind.Insult;

        if (HasWord(words, "помоги", "помогите", "спасите")
            || HasPhrase(words, "на помощь", "help me", "need help")
            || words.Count <= 2 && HasWord(words, "help"))
            return LivingNpcSpeechKind.Help;

        if (HasPhrase(words, "как дела", "как ты", "как вы", "как жизнь", "как сам", "how are you", "what's up", "whats up", "how's it going"))
            return LivingNpcSpeechKind.HowAreYou;

        if (HasStem(words, "благодар") || HasWord(words, "спасибо", "спс", "thanks", "thx") || HasPhrase(words, "thank you"))
            return LivingNpcSpeechKind.Thanks;

        if (HasStem(words, "здравствуй", "приветств")
            || HasWord(words, "привет", "здарова", "хай", "ку", "hello", "howdy", "hi", "hey", "yo")
            || HasPhrase(words, "доброе утро", "добрый день", "добрый вечер", "good morning", "good evening"))
            return LivingNpcSpeechKind.Greeting;

        // "Пока" also means "while", so it is a goodbye only in a short line.
        if (HasWord(words, "прощай", "прощайте", "bye", "goodbye")
            || HasPhrase(words, "до встречи", "до свидания", "see you")
            || words.Count <= 3 && HasWord(words, "пока", "удачи"))
            return LivingNpcSpeechKind.Farewell;

        var ownName = SplitWords(MetaData(npc).EntityName);
        if (ownName.Count > 0 && ownName[0].Length > 2 && words.Contains(ownName[0]))
            return LivingNpcSpeechKind.NameCall;

        return LivingNpcSpeechKind.Other;
    }

    public void QueueReply(
        Entity<LivingNpcComponent> npc,
        LivingNpcMemoryComponent memory,
        EntityUid source,
        LivingNpcSpeechKind kind,
        string name)
    {
        if (kind == LivingNpcSpeechKind.Insult)
        {
            npc.Comp.Mood.Anger = Math.Clamp(npc.Comp.Mood.Anger + 0.2f * npc.Comp.Personality.Temper, 0f, 1f);
            npc.Comp.Mood.Happiness = Math.Clamp(npc.Comp.Mood.Happiness - 0.12f, 0f, 1f);
            _memory.GetOrCreate(memory, source).Reputation =
                Math.Clamp(_memory.GetReputation(memory, source) - 0.2f, -1f, 1f);
        }
        else if (kind is LivingNpcSpeechKind.Greeting or LivingNpcSpeechKind.Thanks or LivingNpcSpeechKind.HowAreYou)
        {
            npc.Comp.Mood.Happiness = Math.Clamp(npc.Comp.Mood.Happiness + 0.06f, 0f, 1f);
            npc.Comp.Mood.SocialNeed = Math.Clamp(npc.Comp.Mood.SocialNeed - 0.1f, 0f, 1f);
            _memory.NoteTalk(npc, memory, source);
        }
        else if (kind == LivingNpcSpeechKind.Help)
        {
            npc.Comp.Mood.Fear = Math.Clamp(npc.Comp.Mood.Fear + 0.08f, 0f, 1f);
        }

        var replyKind = kind switch
        {
            LivingNpcSpeechKind.Greeting => LivingNpcSpeechKind.Greeting,
            LivingNpcSpeechKind.Farewell => LivingNpcSpeechKind.Farewell,
            LivingNpcSpeechKind.HowAreYou => LivingNpcSpeechKind.HowAreYou,
            LivingNpcSpeechKind.Thanks => LivingNpcSpeechKind.Thanks,
            LivingNpcSpeechKind.Insult => LivingNpcSpeechKind.Insult,
            LivingNpcSpeechKind.Help => LivingNpcSpeechKind.Help,
            _ => LivingNpcSpeechKind.Reply,
        };

        npc.Comp.QueuedSpeech = PickLine(npc.Comp, replyKind, name);
        npc.Comp.ConversationPartner = source;
    }

    private void SwitchToConverse(LivingNpcComponent npc, EntityUid partner)
    {
        npc.CurrentIntent = LivingNpcIntent.Converse;
        npc.CurrentTarget = partner;
        npc.IntentStartedAt = _timing.CurTime;
    }

    private bool InRange(EntityUid uid, EntityUid other, float range)
    {
        var a = _transform.GetWorldPosition(uid);
        var b = _transform.GetWorldPosition(other);
        return (a - b).LengthSquared() <= range * range;
    }

    /// <summary>
    /// Undoes the stutter of the stunned, "St-stu-upid", or nothing a suspect says would be understood.
    /// </summary>
    private static string Unstutter(string text)
    {
        var result = new StringBuilder();
        foreach (var word in text.Split(' '))
        {
            var stutters = false;
            for (var i = 1; i + 1 < word.Length && !stutters; i++)
            {
                stutters = word[i] == '-' && char.ToLowerInvariant(word[i - 1]) == char.ToLowerInvariant(word[i + 1]);
            }

            if (result.Length > 0)
                result.Append(' ');

            if (!stutters)
            {
                result.Append(word);
                continue;
            }

            var last = '-';
            foreach (var symbol in word)
            {
                var lower = char.ToLowerInvariant(symbol);
                if (lower == '-' || lower == last)
                    continue;

                result.Append(lower);
                last = lower;
            }
        }

        return result.ToString();
    }

    private static List<string> SplitWords(string text)
    {
        var words = new List<string>();
        var word = new StringBuilder();
        foreach (var symbol in text)
        {
            if (char.IsLetterOrDigit(symbol) || symbol == '\'' && word.Length > 0)
            {
                var lower = char.ToLowerInvariant(symbol);
                word.Append(lower == 'ё' ? 'е' : lower);
                continue;
            }

            if (word.Length > 0)
                words.Add(word.ToString());
            word.Clear();
        }

        if (word.Length > 0)
            words.Add(word.ToString());

        return words;
    }

    private static bool HasWord(List<string> words, params string[] options)
    {
        foreach (var option in options)
        {
            if (words.Contains(option))
                return true;
        }

        return false;
    }

    private static bool HasStem(List<string> words, params string[] stems)
    {
        foreach (var word in words)
        {
            foreach (var stem in stems)
            {
                if (word.StartsWith(stem, StringComparison.Ordinal))
                    return true;
            }
        }

        return false;
    }

    private static bool HasPhrase(List<string> words, params string[] phrases)
    {
        var text = $" {string.Join(' ', words)} ";
        foreach (var phrase in phrases)
        {
            if (text.Contains($" {phrase} ", StringComparison.Ordinal))
                return true;
        }

        return false;
    }
}

public enum LivingNpcSpeechKind : byte
{
    None,
    Greeting,
    Farewell,
    HowAreYou,
    Thanks,
    Insult,
    Help,
    NameCall,
    Work,
    Hunger,
    Fear,
    Anger,
    SmallTalk,
    NpcChat,
    ArrestOrder,
    ArrestFlee,
    ArrestResist,
    ArrestSentence,
    ArrestReason,
    ArrestLost,
    ArrestNoCell,
    ArrestHush,
    Release,
    ReleaseBye,
    Reply,
    Idle,
    Other,
}
