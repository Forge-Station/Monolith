using System.Diagnostics.CodeAnalysis;
using Content.Client.Lobby;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Robust.Shared.Utility;

namespace Content.Client.Players.PlayTimeTracking;

/// <summary>Forge: jobs that company ranks hand out.</summary>
public sealed partial class JobRequirementsManager
{
    [Dependency] private IClientPreferencesManager _clientPreferences = default!;

    private bool IsGrantedByRank(JobPrototype job)
    {
        return _cfg.GetCVar(ForgeCCVars.CompanyRanks) && CompanyRanks.JobCompany(_prototypes, job.ID) != null;
    }

    private bool CheckCompanyRank(
        JobPrototype job,
        HumanoidCharacterProfile? profile,
        [NotNullWhen(false)] out FormattedMessage? reason)
    {
        reason = null;
        if (!IsGrantedByRank(job))
            return true;

        var membership = _companyManager.GetSlotMembership(SlotOf(profile));
        var denial = CompanyRanks.Check(
            _prototypes,
            job.ID,
            membership?.Company,
            membership?.Owner ?? false,
            membership?.RoleId);
        if (denial == CompanyRankDenial.None)
            return true;

        var company = CompanyRanks.JobCompany(_prototypes, job.ID)!;
        var name = _prototypes.TryIndex<CompanyPrototype>(company, out var prototype) ? prototype.Name : company;
        reason = FormattedMessage.FromUnformatted(denial == CompanyRankDenial.OtherCompany
            ? Loc.GetString("company-rank-other-company")
            : Loc.GetString("company-rank-required", ("company", name)));
        return false;
    }

    private int SlotOf(HumanoidCharacterProfile? profile)
    {
        if (_clientPreferences.Preferences is not { } preferences)
            return 0;

        if (profile != null)
        {
            foreach (var (slot, character) in preferences.Characters)
            {
                if (ReferenceEquals(character, profile))
                    return slot;
            }

            foreach (var (slot, character) in preferences.Characters)
            {
                if (character is HumanoidCharacterProfile humanoid && humanoid.Name == profile.Name)
                    return slot;
            }
        }

        return preferences.SelectedCharacterIndex;
    }
}
