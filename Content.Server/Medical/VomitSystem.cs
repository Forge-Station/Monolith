using Content.Server.Body.Components;
using Content.Server.Body.Systems;
using Content.Server.Fluids.EntitySystems;
using Content.Server.Forensics;
using Content.Server.Popups;
using Content.Server.Stunnable;
using Content.Shared.Body.Components; // Forge-Change
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.IdentityManagement;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.StatusEffect;
using Robust.Server.Audio;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Server.Medical
{
    public sealed partial class VomitSystem : EntitySystem
    {
        [Dependency] private IPrototypeManager _proto = default!;
        [Dependency] private AudioSystem _audio = default!;
        [Dependency] private BodySystem _body = default!;
        [Dependency] private PopupSystem _popup = default!;
        [Dependency] private PuddleSystem _puddle = default!;
        [Dependency] private SatiationSystem _satiation = default!;
        [Dependency] private SharedSolutionContainerSystem _solutionContainer = default!;
        [Dependency] private StunSystem _stun = default!;
        [Dependency] private ForensicsSystem _forensics = default!;
        [Dependency] private BloodstreamSystem _bloodstream = default!;

        private const string VomitCollection = "Vomit";

        private readonly SoundSpecifier _vomitSound = new SoundCollectionSpecifier(VomitCollection,
            AudioParams.Default.WithVariation(0.2f).WithVolume(-4f));

        /// <summary>
        /// Make an entity vomit, if they have a stomach.
        /// </summary>
        public void Vomit(EntityUid uid, float thirstAdded = -40f, float hungerAdded = -40f)
        {
            // Forge-Change: entities without a body (e.g. expedition dinosaurs hit by hairballs) cannot vomit.
            if (!TryComp<BodyComponent>(uid, out var body))
                return;

            // Main requirement: You have a stomach
            var stomachList = _body.GetBodyOrganEntityComps<StomachComponent>((uid, body));
            if (stomachList.Count == 0)
                return;

            // WOLFGATE(Wolfmed) START: no vomiting while dead or in cardiac arrest.
            var wolfmedAttempt = new Content.Server._WG.Wolfmed.Life.WolfmedVomitAttemptEvent();
            RaiseLocalEvent(uid, ref wolfmedAttempt);
            if (wolfmedAttempt.Cancelled)
                return;
            // WOLFGATE END

            // Vomiting makes you hungrier and thirstier
            if (TryComp<SatiationComponent>(uid, out var satiation))
            {
                _satiation.ModifyValue((uid, satiation), SatiationSystem.Hunger, hungerAdded);
                _satiation.ModifyValue((uid, satiation), SatiationSystem.Thirst, thirstAdded);
            }

            // It fully empties the stomach, this amount from the chem stream is relatively small
            var solutionSize = (MathF.Abs(thirstAdded) + MathF.Abs(hungerAdded)) / 6;
            // Apply a bit of slowdown
            if (TryComp<StatusEffectsComponent>(uid, out var status))
                _stun.TrySlowdown(uid, TimeSpan.FromSeconds(solutionSize), true, 0.5f, 0.5f, status);

            // TODO: Need decals
            var solution = new Solution();

            // Empty the stomach out into it
            foreach (var stomach in stomachList)
            {
                if (_solutionContainer.ResolveSolution(stomach.Owner, StomachSystem.DefaultSolutionName, ref stomach.Comp1.Solution, out var sol))
                {
                    solution.AddSolution(sol, _proto);
                    sol.RemoveAllSolution();
                    _solutionContainer.UpdateChemicals(stomach.Comp1.Solution.Value);
                }
            }
            // Adds a tiny amount of the chem stream from earlier along with vomit
            if (TryComp<BloodstreamComponent>(uid, out var bloodStream))
            {
                const float chemMultiplier = 0.1f;

                var vomitAmount = solutionSize;

                // Takes 10% of the chemicals removed from the chem stream
                if (_solutionContainer.ResolveSolution(uid, bloodStream.ChemicalSolutionName, ref bloodStream.ChemicalSolution))
                {
                    var vomitChemstreamAmount = _solutionContainer.SplitSolution(bloodStream.ChemicalSolution.Value, vomitAmount);
                    vomitChemstreamAmount.ScaleSolution(chemMultiplier);
                    solution.AddSolution(vomitChemstreamAmount, _proto);

                    vomitAmount -= (float)vomitChemstreamAmount.Volume;
                }

                // Makes a vomit solution the size of 90% of the chemicals removed from the chemstream
                solution.AddReagent(new ReagentId("Vomit", _bloodstream.GetEntityBloodData(uid)), vomitAmount); // TODO: Dehardcode vomit prototype
            }

            if (_puddle.TrySpillAt(uid, solution, out var puddle, false))
            {
                _forensics.TransferDna(puddle, uid, false);
            }

            // Force sound to play as spill doesn't work if solution is empty.
            _audio.PlayPvs(_vomitSound, uid);
            _popup.PopupEntity(Loc.GetString("disease-vomit", ("person", Identity.Entity(uid, EntityManager))), uid);
        }
    }
}
