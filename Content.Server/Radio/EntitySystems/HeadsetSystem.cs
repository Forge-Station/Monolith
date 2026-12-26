using Content.Server.Chat.Systems;
using Content.Shared._Mono.Radio;
using Content.Shared.Inventory.Events;
using Content.Shared.Radio;
using Content.Shared.Radio.Components;
using Content.Server._EinsteinEngines.Language;
using Content.Shared.Chat;
using Content.Shared.Radio.EntitySystems;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Content.Shared._Forge.TTS;
using Content.Server._Forge.TTS;
using Robust.Shared.Configuration;

namespace Content.Server.Radio.EntitySystems;

public sealed partial class HeadsetSystem : SharedHeadsetSystem
{
    [Dependency] private INetManager _netMan = default!;
    [Dependency] private RadioSystem _radio = default!;
    [Dependency] private LanguageSystem _language = default!;

    // Forge-Change-Start
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly TTSSystem _tts = default!;
    [Dependency] private readonly INetConfigurationManager _cfg = default!;
    // Forge-Change-End
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<HeadsetComponent, RadioReceiveEvent>(OnHeadsetReceive);
        SubscribeLocalEvent<HeadsetComponent, EncryptionChannelsChangedEvent>(OnKeysChanged);

        SubscribeLocalEvent<WearingHeadsetComponent, EntitySpokeEvent>(OnSpeak);
    }

    private void OnKeysChanged(EntityUid uid, HeadsetComponent component, EncryptionChannelsChangedEvent args)
    {
        UpdateRadioChannels(uid, component, args.Component);
    }

    private void UpdateRadioChannels(EntityUid uid, HeadsetComponent headset, EncryptionKeyHolderComponent? keyHolder = null)
    {
        // make sure to not add ActiveRadioComponent when headset is being deleted
        if (!headset.Enabled || MetaData(uid).EntityLifeStage >= EntityLifeStage.Terminating)
            return;

        if (!Resolve(uid, ref keyHolder))
            return;

        if (keyHolder.Channels.Count == 0)
            RemComp<ActiveRadioComponent>(uid);
        else
        {
            var channels = new HashSet<ProtoId<RadioChannelPrototype>>();
            foreach (var channel in keyHolder.Channels)
                channels.Add(channel);
            EnsureComp<ActiveRadioComponent>(uid).Channels = channels;
        }
    }

    private void OnSpeak(EntityUid uid, WearingHeadsetComponent component, EntitySpokeEvent args)
    {
        if (args.Channel != null
            && TryComp(component.Headset, out EncryptionKeyHolderComponent? keys)
            && keys.Channels.Contains(args.Channel.ID))
        {
            _radio.SendRadioMessage(uid, args.Message, args.Channel, component.Headset);
            args.Channel = null; // prevent duplicate messages from other listeners.
        }
    }

    protected override void OnGotEquipped(EntityUid uid, HeadsetComponent component, GotEquippedEvent args)
    {
        base.OnGotEquipped(uid, component, args);
        if (component.IsEquipped && component.Enabled) {
            EnsureComp < WearingHeadsetComponent > (args.Equipee).Headset = uid;
            UpdateRadioChannels(uid, component);
        }
    }

    protected override void OnGotUnequipped(EntityUid uid, HeadsetComponent component, GotUnequippedEvent args)
    {
        base.OnGotUnequipped(uid, component, args);
        component.IsEquipped = false; // Forge-Change
        RemComp<WearingHeadsetComponent>(args.Equipee);
        // Forge-Change-Start
        if (component.Enabled)
            UpdateRadioChannels(uid, component);
        else
            RemComp<ActiveRadioComponent>(uid);
        // Forge-Change-End
    }

    public void SetEnabled(EntityUid uid, bool value, HeadsetComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return;

        if (component.Enabled == value)
            return;

        component.Enabled = value;
        Dirty(uid, component);

        if (!value)
        {
            RemCompDeferred<ActiveRadioComponent>(uid);

            if (component.IsEquipped)
                RemCompDeferred<WearingHeadsetComponent>(Transform(uid).ParentUid);
        }
        else if (component.IsEquipped)
        {
            EnsureComp<WearingHeadsetComponent>(Transform(uid).ParentUid).Headset = uid;
            UpdateRadioChannels(uid, component);
        }
    }

    private void OnHeadsetReceive(EntityUid uid, HeadsetComponent component, ref RadioReceiveEvent args)
    {
        // Forge-Change-Start
        // Resolve the speaker's voice for THIS message. If the source has no TTSComponent
        // (e.g. a shipyard console announcement), we must not fall back to the headset's
        // previously cached voice, otherwise it leaks the last speaker's voice.
        string? speakerVoiceId = null;

        if (TryComp(uid, out TTSComponent? headsetTts) && TryComp(args.MessageSource, out TTSComponent? speakerTts)) {
            speakerVoiceId = speakerTts.VoicePrototypeId;
            headsetTts.VoicePrototypeId = speakerVoiceId;
            Dirty(uid, headsetTts);
        }

        var parent = Transform(uid).ParentUid;

        if (TryComp(parent, out ActorComponent ? actor)) {
            var canUnderstand = _language.CanUnderstand(parent, args.Language.ID);

            var msg = new MsgChatMessage {
                Message = canUnderstand ? args.OriginalChatMsg : args.LanguageObfuscatedChatMsg
            };

            _netMan.ServerSendMessage(msg, actor.PlayerSession.Channel);

            var heardEv = new RadioMessageHeardEvent(uid, msg, args.Channel);

            RaiseLocalEvent(parent, ref heardEv);

            var radioNoiseEvent = new RadioNoiseEvent(GetNetEntity(uid), args.Channel.ID);

            RaiseNetworkEvent(radioNoiseEvent, actor.PlayerSession);

            if (parent != args.MessageSource && !string.IsNullOrEmpty(speakerVoiceId)) {
                _tts.OnlyPlayerTTS(uid, args.OriginalChatMsg.Message, speakerVoiceId, actor.PlayerSession, true, args.Language, isRadio: true, speaker: args.MessageSource);
            }

            return;
        }
        // Forge-Change-End
    }
}
