using System.Linq;
using System.Text.RegularExpressions;
using Content.Shared._Mono.Company;
using Content.Shared._NF.Bank;
using Content.Shared._WG.Biotype; // WOLFGATE(Biotype)
using Content.Shared._WG.ChatFont; // WOLFGATE(ChatFont)
using Content.Shared._WG.TypingBubble; // WOLFGATE(TypingBubble)
using Content.Shared._WG.Voice; // WOLFGATE(Voice)
using Content.Shared._WG.BloodColour; // WOLFGATE(BloodColour)
using Content.Shared._WG.EmoteVoices; // WOLFGATE(EmoteVoices)
using Content.Shared._WG.LegStyle; // WOLFGATE(LegStyle)
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Roles;
using Content.Shared.Traits;
using Robust.Shared.Collections;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared.Preferences
{
    /// <summary>
    /// Character profile. Looks immutable, but uses non-immutable semantics internally for serialization/code sanity purposes.
    /// </summary>
    [DataDefinition]
    [Serializable, NetSerializable]
    public sealed partial class HumanoidCharacterProfile : ICharacterProfile
    {
        private static readonly Regex RestrictedNameRegex = new(@"[^A-Za-z0-9 '\-]");
        private static readonly Regex ICNameCaseRegex = new(@"^(?<word>\w)|\b(?<word>\w)(?=\w*$)");

        public const int MaxNameLength = 32;
        public const int MaxLoadoutNameLength = 32;
        public const int MaxDescLength = 4096; // WOLFGATE(Humanoid): was 512

        public const int DefaultBalance = 75000;

        //private readonly Dictionary<string, JobPriority> _jobPriorities; // Frontier: commented out during merge.
        //private readonly List<string> _antagPreferences; // Frontier: commented out during merge.
        //private readonly List<string> _traitPreferences; // Frontier: commented out during merge.

        /// <summary>
        /// Job preferences for initial spawn.
        /// </summary>
        [DataField]
        private Dictionary<ProtoId<JobPrototype>, JobPriority> _jobPriorities = new()
        {
            {
                GameTicker.FallbackOverflowJob, JobPriority.High
            }
        };

        /// <summary>
        /// Antags we have opted in to.
        /// </summary>
        [DataField]
        private HashSet<ProtoId<AntagPrototype>> _antagPreferences = new();

        /// <summary>
        /// Enabled traits.
        /// </summary>
        [DataField]
        private HashSet<ProtoId<TraitPrototype>> _traitPreferences = new();

        /// <summary>
        /// <see cref="_loadouts"/>
        /// </summary>
        public IReadOnlyDictionary<string, RoleLoadout> Loadouts => _loadouts;

        [DataField]
        private Dictionary<string, RoleLoadout> _loadouts = new();

        [DataField]
        public string Name { get; set; } = "John Doe";

        /// <summary>
        /// Detailed text that can appear for the character if <see cref="CCVars.FlavorText"/> is enabled.
        /// </summary>
        [DataField]
        public string FlavorText { get; set; } = string.Empty;

        /// <summary>
        /// Associated <see cref="SpeciesPrototype"/> for this profile.
        /// </summary>
        [DataField]
        public ProtoId<SpeciesPrototype> Species { get; set; } = SharedHumanoidAppearanceSystem.DefaultSpecies;

        [DataField]
        public int Age { get; set; } = 18;

        [DataField]
        public Sex Sex { get; private set; } = Sex.Male;

        [DataField]
        public Gender Gender { get; private set; } = Gender.Male;

        [DataField] // Frontier: Bank balance
        public int BankBalance { get; private set; } = DefaultBalance; // Frontier: Bank balance

        /// <summary>
        /// <see cref="Appearance"/>
        /// </summary>
        public ICharacterAppearance CharacterAppearance => Appearance;

        /// <summary>
        /// Stores markings, eye colors, etc for the profile.
        /// </summary>
        [DataField]
        public HumanoidCharacterAppearance Appearance { get; set; } = new();

        /// <summary>
        /// When spawning into a round what's the preferred spot to spawn.
        /// </summary>
        [DataField]
        public SpawnPriorityPreference SpawnPriority { get; private set; } = SpawnPriorityPreference.None;

        /// <summary>
        /// <see cref="_jobPriorities"/>
        /// </summary>
        public IReadOnlyDictionary<ProtoId<JobPrototype>, JobPriority> JobPriorities => _jobPriorities;

        /// <summary>
        /// <see cref="_antagPreferences"/>
        /// </summary>
        public IReadOnlySet<ProtoId<AntagPrototype>> AntagPreferences => _antagPreferences;

        /// <summary>
        /// <see cref="_traitPreferences"/>
        /// </summary>
        public IReadOnlySet<ProtoId<TraitPrototype>> TraitPreferences => _traitPreferences;

        /// <summary>
        /// If we're unable to get one of our preferred jobs do we spawn as a fallback job or do we stay in lobby.
        /// </summary>
        [DataField]
        public PreferenceUnavailableMode PreferenceUnavailable { get; private set; } =
            PreferenceUnavailableMode.SpawnAsOverflow;

        /// <summary>
        /// The company affiliation of the character
        /// </summary>
        [DataField]
        public string Company { get; private set; } = "None";

        // WOLFGATE(Humanoid) START: custom species display name
        /// <summary>
        /// Shown instead of the species name wherever the species is displayed. Empty means
        /// the species' own name is used.
        /// </summary>
        [DataField]
        public string CustomSpeciesName { get; private set; } = string.Empty;

        public const int MaxCustomSpeciesNameLength = 32;
        // WOLFGATE END

        // Mono start
        [DataField]
        public List<string> Flags { get; private set; } = [];

        [DataField]
        public List<PersistentProfileComponent> Components { get; private set; } = [];

        [DataField]
        public List<PersistentProfileItem> Items { get; private set; } = [];
        // Mono end

        public HumanoidCharacterProfile(
            string name,
            string flavortext,
            string species,
            int age,
            Sex sex,
            Gender gender,
            int bankBalance,
            HumanoidCharacterAppearance appearance,
            SpawnPriorityPreference spawnPriority,
            Dictionary<ProtoId<JobPrototype>, JobPriority> jobPriorities,
            PreferenceUnavailableMode preferenceUnavailable,
            HashSet<ProtoId<AntagPrototype>> antagPreferences,
            HashSet<ProtoId<TraitPrototype>> traitPreferences,
            Dictionary<string, RoleLoadout> loadouts,
            string company = "None", // WOLFGATE: the company is passed through the constructor
            string customSpeciesName = "", // WOLFGATE(Humanoid)
            IEnumerable<string>? flags = null, // Mono
            IEnumerable<PersistentProfileComponent>? components = null, // Mono
            // WOLFGATE(EmoteVoices) START: the chosen voices follow the Mono data
            // IEnumerable<PersistentProfileItem>? items = null) // Mono
            IEnumerable<PersistentProfileItem>? items = null, // Mono
            ProtoId<EmoteVoicePrototype>? screamVoice = null,
            ProtoId<EmoteVoicePrototype>? laughVoice = null)
            // WOLFGATE END
        {
            Name = name;
            FlavorText = flavortext;
            Species = species;
            Age = age;
            Sex = sex;
            Gender = gender;
            BankBalance = bankBalance;
            Appearance = appearance;
            SpawnPriority = spawnPriority;
            _jobPriorities = jobPriorities;
            PreferenceUnavailable = preferenceUnavailable;
            _antagPreferences = antagPreferences;
            _traitPreferences = traitPreferences;
            _loadouts = loadouts;
            Company = company;
            CustomSpeciesName = customSpeciesName; // WOLFGATE(Humanoid)
            // Mono start
            Flags = flags is null ? [] : [..flags];
            Components = components is null ? [] : [..components];
            Items = items is null ? [] : [..items];
            // Mono end
            ScreamVoice = screamVoice; // WOLFGATE(EmoteVoices)
            LaughVoice = laughVoice; // WOLFGATE(EmoteVoices)
        }

        /// <summary>Copy constructor but with overridable references (to prevent useless copies)</summary>
        private HumanoidCharacterProfile(
            HumanoidCharacterProfile other,
            Dictionary<ProtoId<JobPrototype>, JobPriority> jobPriorities,
            HashSet<ProtoId<AntagPrototype>> antagPreferences,
            HashSet<ProtoId<TraitPrototype>> traitPreferences,
            Dictionary<string, RoleLoadout> loadouts)
            : this(other.Name, other.FlavorText, other.Species, other.Age, other.Sex, other.Gender, other.BankBalance, other.Appearance, other.SpawnPriority,
                jobPriorities, other.PreferenceUnavailable, antagPreferences, traitPreferences, loadouts, other.Company, other.CustomSpeciesName, // WOLFGATE(Humanoid)
                // WOLFGATE(EmoteVoices) START: copies keep the chosen voices
                // other.Flags, other.Components, other.Items) // Mono
                other.Flags, other.Components, other.Items, // Mono
                other.ScreamVoice, other.LaughVoice)
                // WOLFGATE END
        {
            MismatchedParts = other.MismatchedParts; // WOLFGATE(Species)
            CustomMarkings = new(other.CustomMarkings); // WOLFGATE(CustomMarkings)
            LegStance = other.LegStance; // WOLFGATE(LegStyle)
            Biotype = other.Biotype; // WOLFGATE(Biotype)
            Augments = new(other.Augments); // WOLFGATE(Augments)
            AugmentImplants = new(other.AugmentImplants); // WOLFGATE(Augments)
            AugmentUnlocks = new(other.AugmentUnlocks); // WOLFGATE(Augments)
            AugmentFound = new(other.AugmentFound); // WOLFGATE(Augments)
            ChatFont = other.ChatFont; // WOLFGATE(ChatFont)
            TypingIndicator = other.TypingIndicator; // WOLFGATE(TypingBubble)
            BloodColor = other.BloodColor; // WOLFGATE(BloodColour)
            Nationality = other.Nationality;
            Voice = other.Voice;
            SpeechVoice = other.SpeechVoice; // WOLFGATE(Voice)
        }

        /// <summary>Copy constructor</summary>
        public HumanoidCharacterProfile(HumanoidCharacterProfile other)
            : this(other.Name,
                other.FlavorText,
                other.Species,
                other.Age,
                other.Sex,
                other.Gender,
                other.BankBalance,
                other.Appearance.Clone(),
                other.SpawnPriority,
                new Dictionary<ProtoId<JobPrototype>, JobPriority>(other.JobPriorities),
                other.PreferenceUnavailable,
                new HashSet<ProtoId<AntagPrototype>>(other.AntagPreferences),
                new HashSet<ProtoId<TraitPrototype>>(other.TraitPreferences),
                new Dictionary<string, RoleLoadout>(other.Loadouts),
                other.Company, // WOLFGATE: copies keep the company
                other.CustomSpeciesName, // WOLFGATE(Humanoid)
                other.Flags, // Mono
                other.Components, // Mono
                // WOLFGATE(EmoteVoices) START: copies keep the chosen voices
                // other.Items) // Mono
                other.Items, // Mono
                other.ScreamVoice,
                other.LaughVoice)
                // WOLFGATE END
        {
            MismatchedParts = other.MismatchedParts; // WOLFGATE(Species)
            CustomMarkings = new(other.CustomMarkings); // WOLFGATE(CustomMarkings)
            LegStance = other.LegStance; // WOLFGATE(LegStyle)
            Biotype = other.Biotype; // WOLFGATE(Biotype)
            Augments = new(other.Augments); // WOLFGATE(Augments)
            AugmentImplants = new(other.AugmentImplants); // WOLFGATE(Augments)
            AugmentUnlocks = new(other.AugmentUnlocks); // WOLFGATE(Augments)
            AugmentFound = new(other.AugmentFound); // WOLFGATE(Augments)
            ChatFont = other.ChatFont; // WOLFGATE(ChatFont)
            TypingIndicator = other.TypingIndicator; // WOLFGATE(TypingBubble)
            BloodColor = other.BloodColor; // WOLFGATE(BloodColour)
            Nationality = other.Nationality;
            Voice = other.Voice;
            SpeechVoice = other.SpeechVoice; // WOLFGATE(Voice)
        }

        /// <summary>
        ///     Get the default humanoid character profile, using internal constant values.
        ///     Defaults to <see cref="SharedHumanoidAppearanceSystem.DefaultSpecies"/> for the species.
        /// </summary>
        /// <returns></returns>
        public HumanoidCharacterProfile()
        {
        }

        /// <summary>
        ///     Return a default character profile, based on species.
        /// </summary>
        /// <param name="species">The species to use in this default profile. The default species is <see cref="SharedHumanoidAppearanceSystem.DefaultSpecies"/>.</param>
        /// <returns>Humanoid character profile with default settings.</returns>
        public static HumanoidCharacterProfile DefaultWithSpecies(string species = SharedHumanoidAppearanceSystem.DefaultSpecies)
        {
            return new()
            {
                Species = species,
            };
        }

        // TODO: This should eventually not be a visual change only.
        public static HumanoidCharacterProfile Random(HashSet<string>? ignoredSpecies = null, int balance = DefaultBalance)
        {
            var prototypeManager = IoCManager.Resolve<IPrototypeManager>();
            var random = IoCManager.Resolve<IRobustRandom>();

            var species = random.Pick(prototypeManager
                .EnumeratePrototypes<SpeciesPrototype>()
                .Where(x => ignoredSpecies == null ? x.RoundStart : x.RoundStart && !ignoredSpecies.Contains(x.ID))
                .ToArray()
            ).ID;

            return RandomWithSpecies(species: species, balance: balance);
        }

        public static HumanoidCharacterProfile RandomWithSpecies(string species = SharedHumanoidAppearanceSystem.DefaultSpecies, int balance = DefaultBalance)
        {
            var prototypeManager = IoCManager.Resolve<IPrototypeManager>();
            var random = IoCManager.Resolve<IRobustRandom>();

            var sex = Sex.Unsexed;
            var age = 18;
            if (prototypeManager.TryIndex<SpeciesPrototype>(species, out var speciesPrototype))
            {
                sex = random.Pick(speciesPrototype.Sexes);
                age = random.Next(speciesPrototype.MinAge, speciesPrototype.OldAge); // people don't look and keep making 119 year old characters with zero rp, cap it at middle aged
            }

            var gender = Gender.Epicene;

            switch (sex)
            {
                case Sex.Male:
                    gender = Gender.Male;
                    break;
                case Sex.Female:
                    gender = Gender.Female;
                    break;
            }

            var name = GetName(species, gender);
            return new HumanoidCharacterProfile()
            {
                Name = name,
                Sex = sex,
                Age = age,
                Gender = gender,
                Species = species,
                Appearance = HumanoidCharacterAppearance.Random(species, sex),
            };
        }

        public HumanoidCharacterProfile WithName(string name)
        {
            return new(this) { Name = name };
        }

        public HumanoidCharacterProfile WithFlavorText(string flavorText)
        {
            return new(this) { FlavorText = flavorText };
        }

        public HumanoidCharacterProfile WithAge(int age)
        {
            return new(this) { Age = age };
        }

        public HumanoidCharacterProfile WithSex(Sex sex)
        {
            return new(this) { Sex = sex };
        }

        public HumanoidCharacterProfile WithGender(Gender gender)
        {
            return new(this) { Gender = gender };
        }

        // Frontier: this is probably an issue and should be removed.
        public HumanoidCharacterProfile WithBankBalance(int bankBalance)
        {
            return new(this) { BankBalance = bankBalance };
        }
        // End Frontier

        public HumanoidCharacterProfile WithSpecies(string species)
        {
            return new(this) { Species = species };
        }


        public HumanoidCharacterProfile WithCharacterAppearance(HumanoidCharacterAppearance appearance)
        {
            return new(this) { Appearance = appearance };
        }

        public HumanoidCharacterProfile WithSpawnPriorityPreference(SpawnPriorityPreference spawnPriority)
        {
            return new(this) { SpawnPriority = spawnPriority };
        }

        public HumanoidCharacterProfile WithJobPriorities(IEnumerable<KeyValuePair<ProtoId<JobPrototype>, JobPriority>> jobPriorities)
        {
            var dictionary = new Dictionary<ProtoId<JobPrototype>, JobPriority>(jobPriorities);
            var hasHighPrority = false;

            foreach (var (key, value) in dictionary)
            {
                if (value == JobPriority.Never)
                    dictionary.Remove(key);
                else if (value != JobPriority.High)
                    continue;

                if (hasHighPrority)
                    dictionary[key] = JobPriority.Medium;

                hasHighPrority = true;
            }

            return new(this)
            {
                _jobPriorities = dictionary
            };
        }

        public HumanoidCharacterProfile WithJobPriority(ProtoId<JobPrototype> jobId, JobPriority priority)
        {
            var dictionary = new Dictionary<ProtoId<JobPrototype>, JobPriority>(_jobPriorities);
            if (priority == JobPriority.Never)
            {
                dictionary.Remove(jobId);
            }
            else if (priority == JobPriority.High)
            {
                // There can only ever be one high priority job.
                foreach (var (job, value) in dictionary)
                {
                    if (value == JobPriority.High)
                        dictionary[job] = JobPriority.Medium;
                }

                dictionary[jobId] = priority;
            }
            else
            {
                dictionary[jobId] = priority;
            }

            return new(this)
            {
                _jobPriorities = dictionary,
            };
        }

        public HumanoidCharacterProfile WithPreferenceUnavailable(PreferenceUnavailableMode mode)
        {
            return new(this) { PreferenceUnavailable = mode };
        }

        // WOLFGATE(Humanoid) START: custom species display name setter
        public HumanoidCharacterProfile WithCustomSpeciesName(string customSpeciesName)
        {
            return new(this) { CustomSpeciesName = customSpeciesName };
        }
        // WOLFGATE END

        public HumanoidCharacterProfile WithCompany(string company)
        {
            return new(this) { Company = company };
        }

        // Mono start
        public HumanoidCharacterProfile WithPersistentData(
            IEnumerable<string> flags,
            IEnumerable<PersistentProfileComponent> components,
            IEnumerable<PersistentProfileItem> items)
        {
            return new(this)
            {
                Flags = [..flags],
                Components = [..components],
                Items = [..items],
            };
        }
        // Mono end

        public HumanoidCharacterProfile WithAntagPreferences(IEnumerable<ProtoId<AntagPrototype>> antagPreferences)
        {
            return new(this)
            {
                _antagPreferences = new (antagPreferences),
            };
        }

        public HumanoidCharacterProfile WithAntagPreference(ProtoId<AntagPrototype> antagId, bool pref)
        {
            var list = new HashSet<ProtoId<AntagPrototype>>(_antagPreferences);
            if (pref)
            {
                list.Add(antagId);
            }
            else
            {
                list.Remove(antagId);
            }

            return new(this)
            {
                _antagPreferences = list,
            };
        }

        public HumanoidCharacterProfile WithTraitPreference(ProtoId<TraitPrototype> traitId, IPrototypeManager protoManager)
        {
            // null category is assumed to be default.
            if (!protoManager.TryIndex(traitId, out var traitProto))
                return new(this);

            var category = traitProto.Category;

            // Category not found so dump it.
            TraitCategoryPrototype? traitCategory = null;

            if (category != null && !protoManager.TryIndex(category, out traitCategory))
                return new(this);

            var list = new HashSet<ProtoId<TraitPrototype>>(_traitPreferences) { traitId };

            if (traitCategory == null || traitCategory.MaxTraitPoints < 0)
            {
                return new(this)
                {
                    _traitPreferences = list,
                };
            }

            var count = 0;
            foreach (var trait in list)
            {
                // If trait not found or another category don't count its points.
                if (!protoManager.TryIndex<TraitPrototype>(trait, out var otherProto) ||
                    otherProto.Category != traitCategory)
                {
                    continue;
                }

                count += otherProto.Cost;
            }

            if (count > traitCategory.MaxTraitPoints && traitProto.Cost != 0)
            {
                return new(this);
            }

            return new(this)
            {
                _traitPreferences = list,
            };
        }

        public HumanoidCharacterProfile WithoutTraitPreference(ProtoId<TraitPrototype> traitId, IPrototypeManager protoManager)
        {
            var list = new HashSet<ProtoId<TraitPrototype>>(_traitPreferences);
            list.Remove(traitId);

            return new(this)
            {
                _traitPreferences = list,
            };
        }

        public HumanoidCharacterProfile WithoutAllTraitPreferences()
        {
            return new(this)
            {
                _traitPreferences = new HashSet<ProtoId<TraitPrototype>>(),
            };
        }

        public string Summary =>
            Loc.GetString(
                "humanoid-character-profile-summary",
                ("name", Name),
                ("gender", Gender.ToString().ToLowerInvariant()),
                ("age", Age)
            );

        // Frontier
        public string BankBalanceText => BankSystemExtensions.ToSpesoString(BankBalance);

        public bool MemberwiseEquals(ICharacterProfile maybeOther)
        {
            if (maybeOther is not HumanoidCharacterProfile other) return false;
            if (Name != other.Name) return false;
            if (Age != other.Age) return false;
            if (Sex != other.Sex) return false;
            if (Gender != other.Gender) return false;
            if (BankBalance != other.BankBalance) return false;
            if (PreferenceUnavailable != other.PreferenceUnavailable) return false;
            if (SpawnPriority != other.SpawnPriority) return false;
            if (Species != other.Species) return false;
            if (Nationality != other.Nationality) return false;
            if (Company != other.Company) return false;
            if (CustomSpeciesName != other.CustomSpeciesName) return false; // WOLFGATE(Humanoid)
            if (MismatchedParts != other.MismatchedParts) return false; // WOLFGATE(Species)
            if (!CustomMarkingsEqual(other)) return false; // WOLFGATE(CustomMarkings)
            if (LegStance != other.LegStance) return false; // WOLFGATE(LegStyle)
            if (Biotype != other.Biotype) return false; // WOLFGATE(Biotype)
            if (!AugmentsEqual(other)) return false; // WOLFGATE(Augments)
            if (ChatFont != other.ChatFont) return false; // WOLFGATE(ChatFont)
            if (TypingIndicator != other.TypingIndicator) return false; // WOLFGATE(TypingBubble)
            if (BloodColor != other.BloodColor) return false; // WOLFGATE(BloodColour)
            if (ScreamVoice != other.ScreamVoice || LaughVoice != other.LaughVoice) return false; // WOLFGATE(EmoteVoices)
            if (!Equals(SpeechVoice, other.SpeechVoice)) return false; // WOLFGATE(Voice)
            if (!Flags.SequenceEqual(other.Flags)) return false; // Mono
            if (!Components.SequenceEqual(other.Components)) return false; // Mono
            if (!Items.SequenceEqual(other.Items)) return false; // Mono
            if (!_jobPriorities.SequenceEqual(other._jobPriorities)) return false;
            if (!_antagPreferences.SequenceEqual(other._antagPreferences)) return false;
            if (!_traitPreferences.SequenceEqual(other._traitPreferences)) return false;
            if (FlavorText != other.FlavorText) return false;
            if (!Appearance.MemberwiseEquals(other.Appearance)) return false;

            // Compare loadouts
            if (Loadouts.Count != other.Loadouts.Count)
                return false;

            foreach (var (key, loadout) in Loadouts)
            {
                if (!other.Loadouts.TryGetValue(key, out var otherLoadout))
                    return false;

                if (loadout != otherLoadout)
                    return false;
            }

            return true;
        }

        public void EnsureValid(ICommonSession session, IDependencyCollection collection)
        {
            var configManager = collection.Resolve<IConfigurationManager>();
            var prototypeManager = collection.Resolve<IPrototypeManager>();

            if (!prototypeManager.TryIndex(Species, out var speciesPrototype) || speciesPrototype.RoundStart == false)
            {
                Species = SharedHumanoidAppearanceSystem.DefaultSpecies;
                speciesPrototype = prototypeManager.Index(Species);
            }

            var sex = Sex switch
            {
                Sex.Male => Sex.Male,
                Sex.Female => Sex.Female,
                Sex.Unsexed => Sex.Unsexed,
                _ => Sex.Male // Invalid enum values.
            };

            // ensure the species can be that sex and their age fits the founds
            if (!speciesPrototype.Sexes.Contains(sex))
                sex = speciesPrototype.Sexes[0];

            var age = Math.Clamp(Age, speciesPrototype.MinAge, speciesPrototype.MaxAge);

            var gender = Gender switch
            {
                Gender.Epicene => Gender.Epicene,
                Gender.Female => Gender.Female,
                Gender.Male => Gender.Male,
                Gender.Neuter => Gender.Neuter,
                _ => Gender.Epicene // Invalid enum values.
            };

            string name;
            if (string.IsNullOrEmpty(Name))
            {
                name = GetName(Species, gender);
            }
            else if (Name.Length > MaxNameLength)
            {
                name = Name[..MaxNameLength];
            }
            else
            {
                name = Name;
            }

            name = name.Trim();

            if (configManager.GetCVar(CCVars.RestrictedNames) && Species != "IPC")
            {
                name = Regex.Replace(name, @"[^\u0041-\u005A,\u0061-\u007A,\u00C0-\u00D6,\u00D8-\u00F6,\u00F8-\u00FF,\u0100-\u017F,\u0400-\u0481,\u048A-\u052F, -]", string.Empty);
                /*
                 * 0041-005A  Basic Latin: Uppercase Latin Alphabet
                 * 0061-007A  Basic Latin: Lowercase Latin Alphabet
                 * 00C0-00D6  Latin-1 Supplement: Letters I
                 * 00D8-00F6  Latin-1 Supplement: Letters II
                 * 00F8-00FF  Latin-1 Supplement: Letters III
                 * 0100-017F  Latin Extended A: European Latin
                 * 0400-0481  Cyrillic letters (including Ё and ё)
                 * 048A-052F  Cyrillic letters and Cyrillic Supplement
                 */
            }

            if (configManager.GetCVar(CCVars.ICNameCase))
            {
                // This regex replaces the first character of the first and last words of the name with their uppercase version
                name = ICNameCaseRegex.Replace(name, m => m.Groups["word"].Value.ToUpper());
            }

            if (string.IsNullOrEmpty(name))
            {
                name = GetName(Species, gender);
            }

            // WOLFGATE(Humanoid) START: flavor text strips stray tags instead of throwing
            // RemoveMarkupOrThrow threw on text like "[]" and the save handler is async void, so the character
            // silently failed to save.
            // string flavortext;
            // if (FlavorText.Length > MaxDescLength)
            // {
            //     flavortext = FormattedMessage.RemoveMarkupOrThrow(FlavorText)[..MaxDescLength];
            // }
            // else
            // {
            //     flavortext = FormattedMessage.RemoveMarkupOrThrow(FlavorText);
            // }
            var flavortext = FormattedMessage.RemoveMarkupPermissive(FlavorText);
            if (flavortext.Length > MaxDescLength)
                flavortext = flavortext[..MaxDescLength];
            // WOLFGATE END

            // Frontier
            //make sure theres no funny bank stuff going on
            var bankBalance = BankBalance;
            if (BankBalance <= 0)
            {
                bankBalance = 0;
            }
            // End Frontier

            // WOLFGATE(Species): the option widens the hair check
            var appearance = HumanoidCharacterAppearance.EnsureValid(Appearance, Species, Sex, MismatchedParts);

            var prefsUnavailableMode = PreferenceUnavailable switch
            {
                PreferenceUnavailableMode.StayInLobby => PreferenceUnavailableMode.StayInLobby,
                PreferenceUnavailableMode.SpawnAsOverflow => PreferenceUnavailableMode.SpawnAsOverflow,
                _ => PreferenceUnavailableMode.StayInLobby // Invalid enum values.
            };

            var spawnPriority = SpawnPriority switch
            {
                SpawnPriorityPreference.None => SpawnPriorityPreference.None,
                SpawnPriorityPreference.Arrivals => SpawnPriorityPreference.Arrivals,
                SpawnPriorityPreference.Cryosleep => SpawnPriorityPreference.Cryosleep,
                _ => SpawnPriorityPreference.None // Invalid enum values.
            };

            var priorities = new Dictionary<ProtoId<JobPrototype>, JobPriority>(JobPriorities
                .Where(p => prototypeManager.TryIndex<JobPrototype>(p.Key, out var job) && job.SetPreference && p.Value switch
                {
                    JobPriority.Never => false, // Drop never since that's assumed default.
                    JobPriority.Low => true,
                    JobPriority.Medium => true,
                    JobPriority.High => true,
                    _ => false
                }));

            var hasHighPrio = false;
            foreach (var (key, value) in priorities)
            {
                if (value != JobPriority.High)
                    continue;

                if (hasHighPrio)
                    priorities[key] = JobPriority.Medium;
                hasHighPrio = true;
            }

            var antags = AntagPreferences
                .Where(id => prototypeManager.TryIndex(id, out var antag) && antag.SetPreference)
                .ToList();

            var traits = TraitPreferences
                         .Where(prototypeManager.HasIndex)
                         .ToList();

            Name = name;
            FlavorText = flavortext;
            Age = age;
            Sex = sex;
            Gender = gender;
            BankBalance = bankBalance;
            Appearance = appearance;
            SpawnPriority = spawnPriority;

            // WOLFGATE(Humanoid) START: the custom species name is sanitized like the character name
            // It is free text, so it is trimmed, length-capped and stripped of anything that is not printable.
            CustomSpeciesName = new string(CustomSpeciesName
                    .Trim()
                    .Where(c => !char.IsControl(c))
                    .Take(MaxCustomSpeciesNameLength)
                    .ToArray())
                .Trim();
            // WOLFGATE END

            EnsureCustomMarkingsValid(configManager); // WOLFGATE(CustomMarkings)
            EnsureValidEmoteVoices(prototypeManager); // WOLFGATE(EmoteVoices)
            // Forge-Change-Start: an unknown TTS voice becomes the default
            if (!prototypeManager.HasIndex<Content.Shared._Forge.TTS.TTSVoicePrototype>(Voice))
                Voice = SharedHumanoidAppearanceSystem.DefaultVoice;
            // Forge-Change-End
            SpeechVoice = (SpeechVoice ?? new SpeechVoice()).Clamped(); // WOLFGATE(Voice): out-of-range sliders come back inside their range; crafted network data can deliver null
            LegStance = LegStyleRules.Validate(Species, LegStance, prototypeManager); // WOLFGATE(LegStyle): legs the species doesn't have fall back to its own
            Biotype = WGBiotypeRules.Resolve(Biotype, speciesPrototype); // WOLFGATE(Biotype): Default and unknown values become the species' own
            EnsureAugmentsValid(prototypeManager, collection.Resolve<IComponentFactory>()); // WOLFGATE(Augments): augments the species can't take are dropped
            ChatFont = WGChatFontRules.Validate(ChatFont, prototypeManager); // WOLFGATE(ChatFont): an unknown font becomes the default
            TypingIndicator = WGTypingBubbleRules.Validate(TypingIndicator, prototypeManager); // WOLFGATE(TypingBubble): an unknown or hidden bubble becomes the species' own
            BloodColor = WGBloodColourRules.Validate(BloodColor); // WOLFGATE(BloodColour)

            // Check if the company exists, if not set to "None"
            if (!string.IsNullOrEmpty(Company) &&
                Company != "None" &&
                !prototypeManager.HasIndex<CompanyPrototype>(Company))
            {
                Company = "None";
            }

            _jobPriorities.Clear();

            foreach (var (job, priority) in priorities)
            {
                _jobPriorities.Add(job, priority);
            }

            PreferenceUnavailable = prefsUnavailableMode;

            _antagPreferences.Clear();
            _antagPreferences.UnionWith(antags);

            _traitPreferences.Clear();
            _traitPreferences.UnionWith(GetValidTraits(traits, prototypeManager));

            // Checks prototypes exist for all loadouts and dump / set to default if not.
            var toRemove = new ValueList<string>();

            foreach (var (roleName, loadouts) in _loadouts)
            {
                if (!prototypeManager.HasIndex<RoleLoadoutPrototype>(roleName))
                {
                    toRemove.Add(roleName);
                    continue;
                }

                loadouts.EnsureValid(this, session, collection);
            }

            foreach (var value in toRemove)
            {
                _loadouts.Remove(value);
            }
        }

        /// <summary>
        /// Takes in an IEnumerable of traits and returns a List of the valid traits.
        /// </summary>
        public List<ProtoId<TraitPrototype>> GetValidTraits(IEnumerable<ProtoId<TraitPrototype>> traits, IPrototypeManager protoManager)
        {
            // Forge-Change-Start: a category is judged by its total cost. A running total dropped expensive
            // perks whenever they were stored before the negative traits that paid for them, so a selection
            // spent down to the limit vanished on the next save or round.
            var eligible = new List<(ProtoId<TraitPrototype> Id, TraitPrototype Proto)>();
            var totals = new Dictionary<string, int>();

            foreach (var trait in traits)
            {
                if (!protoManager.TryIndex(trait, out var traitProto))
                    continue;

                if (WGBiotypeGates.TraitBlocked(traitProto, this, protoManager)) // WOLFGATE(Biotype): a trait the effective biotype can't take is dropped
                    continue;

                // Always valid.
                if (traitProto.Category == null)
                {
                    eligible.Add((trait, traitProto));
                    continue;
                }

                // No category so dump it.
                if (!protoManager.TryIndex(traitProto.Category, out var category))
                    continue;

                eligible.Add((trait, traitProto));
                totals[category.ID] = totals.GetValueOrDefault(category.ID) + traitProto.Cost;
            }

            var overBudget = new HashSet<string>();
            foreach (var (categoryId, total) in totals)
            {
                if (protoManager.TryIndex<TraitCategoryPrototype>(categoryId, out var category) &&
                    category.MaxTraitPoints is { } max &&
                    total > max)
                {
                    overBudget.Add(categoryId);
                }
            }

            var result = new List<ProtoId<TraitPrototype>>();
            if (overBudget.Count == 0)
            {
                foreach (var (id, _) in eligible)
                    result.Add(id);
                return result;
            }

            // Over budget: keep the refunds first, then the paid traits that still fit, in stored order.
            var spent = new Dictionary<string, int>();
            var accepted = new HashSet<ProtoId<TraitPrototype>>();

            void TryAccept(ProtoId<TraitPrototype> id, TraitPrototype proto, bool refundsOnly)
            {
                if (proto.Category == null || !overBudget.Contains(proto.Category))
                {
                    accepted.Add(id);
                    return;
                }

                if (refundsOnly != proto.Cost <= 0)
                    return;

                if (!protoManager.TryIndex(proto.Category, out var category))
                    return;

                var next = spent.GetValueOrDefault(category.ID) + proto.Cost;
                if (category.MaxTraitPoints is { } max && next > max)
                    return;

                spent[category.ID] = next;
                accepted.Add(id);
            }

            foreach (var (id, proto) in eligible)
                TryAccept(id, proto, refundsOnly: true);

            foreach (var (id, proto) in eligible)
                TryAccept(id, proto, refundsOnly: false);

            foreach (var (id, _) in eligible)
            {
                if (accepted.Contains(id))
                    result.Add(id);
            }

            return result;
            // Forge-Change-End
        }

        public ICharacterProfile Validated(ICommonSession session, IDependencyCollection collection)
        {
            var profile = new HumanoidCharacterProfile(this);
            profile.EnsureValid(session, collection);
            return profile;
        }

        // sorry this is kind of weird and duplicated,
        /// working inside these non entity systems is a bit wack
        public static string GetName(string species, Gender gender)
        {
            var namingSystem = IoCManager.Resolve<IEntitySystemManager>().GetEntitySystem<NamingSystem>();
            return namingSystem.GetName(species, gender);
        }

        public override bool Equals(object? obj)
        {
            // WOLFGATE: MemberwiseEquals - Equals(other) resolved to this override and recursed forever.
            return ReferenceEquals(this, obj) || obj is HumanoidCharacterProfile other && MemberwiseEquals(other);
        }

        public override int GetHashCode()
        {
            var hashCode = new HashCode();
            // WOLFGATE START: hash only what MemberwiseEquals compares by value
            // These hashed by reference and broke equal profiles hashing alike.
            // hashCode.Add(_jobPriorities);
            // hashCode.Add(_antagPreferences);
            // hashCode.Add(_traitPreferences);
            // hashCode.Add(_loadouts);
            // WOLFGATE END
            hashCode.Add(Name);
            hashCode.Add(FlavorText);
            hashCode.Add(Species);
            hashCode.Add(Nationality);
            hashCode.Add(Age);
            hashCode.Add((int)Sex);
            hashCode.Add((int)Gender);
            // WOLFGATE START: removed - Appearance hashed by reference, broke equal profiles hashing alike
            // hashCode.Add(Appearance);
            // WOLFGATE END
            hashCode.Add(BankBalance); // Frontier
            // Mono start
            foreach (var flag in Flags)
                hashCode.Add(flag);
            foreach (var component in Components)
                hashCode.Add(component);
            foreach (var item in Items)
                hashCode.Add(item);
            // Mono end
            hashCode.Add((int)SpawnPriority);
            hashCode.Add((int)PreferenceUnavailable);
            hashCode.Add(Company); // WOLFGATE: the company is part of the hash
            hashCode.Add(CustomSpeciesName); // WOLFGATE(Humanoid)
            hashCode.Add(MismatchedParts); // WOLFGATE(Species)
            hashCode.Add(CustomMarkings.Count); // WOLFGATE(CustomMarkings)
            hashCode.Add((int) LegStance); // WOLFGATE(LegStyle)
            hashCode.Add((int) Biotype); // WOLFGATE(Biotype)
            hashCode.Add(Augments.Count); // WOLFGATE(Augments)
            hashCode.Add(ChatFont); // WOLFGATE(ChatFont)
            hashCode.Add(TypingIndicator); // WOLFGATE(TypingBubble)
            hashCode.Add(BloodColor); // WOLFGATE(BloodColour)
            hashCode.Add(ScreamVoice); // WOLFGATE(EmoteVoices)
            hashCode.Add(LaughVoice); // WOLFGATE(EmoteVoices)
            hashCode.Add(SpeechVoice); // WOLFGATE(Voice)
            return hashCode.ToHashCode();
        }

        public void SetLoadout(RoleLoadout loadout)
        {
            _loadouts[loadout.Role.Id] = loadout;
        }

        public HumanoidCharacterProfile WithLoadout(RoleLoadout loadout)
        {
            // Deep copies so we don't modify the DB profile.
            var copied = new Dictionary<string, RoleLoadout>();

            foreach (var proto in _loadouts)
            {
                if (proto.Key == loadout.Role)
                    continue;

                copied[proto.Key] = proto.Value.Clone();
            }

            copied[loadout.Role] = loadout.Clone();
            var profile = Clone();
            profile._loadouts = copied;
            return profile;
        }

        public RoleLoadout GetLoadoutOrDefault(string id, ICommonSession? session, ProtoId<SpeciesPrototype>? species, IEntityManager entManager, IPrototypeManager protoManager)
        {
            if (!_loadouts.TryGetValue(id, out var loadout))
            {
                loadout = new RoleLoadout(id);
                loadout.SetDefault(this, session, protoManager, force: true);
            }

            loadout.SetDefault(this, session, protoManager);
            return loadout;
        }

        public HumanoidCharacterProfile Clone()
        {
            return new HumanoidCharacterProfile(this);
        }
    }
}
