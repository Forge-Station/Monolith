using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Robust.Shared.Prototypes;

namespace Content.Server._Mono.Company;

/// <summary>Forge: how much a large company's hangar holds and what storing there costs.</summary>
public sealed partial class CompanyManager
{
    public int HangarSlots(ProtoId<CompanyPrototype> company)
    {
        var slots = _config.GetCVar(ForgeCCVars.HangarCompanySlots);
        foreach (var project in _proto.EnumeratePrototypes<CompanyProjectPrototype>())
        {
            if (project.Effect == CompanyProjectEffect.HangarSlots && HasProject(company, project.ID))
                slots += project.Amount;
        }

        return Math.Max(0, slots);
    }

    /// <summary>Times the hull's appraisal that storing it costs the treasury.</summary>
    public double HangarFeeMultiplier(ProtoId<CompanyPrototype> company)
    {
        double multiplier = _config.GetCVar(ForgeCCVars.HangarCompanyStoreFeeMultiplier);
        foreach (var project in _proto.EnumeratePrototypes<CompanyProjectPrototype>())
        {
            if (project.Effect == CompanyProjectEffect.HangarFee && HasProject(company, project.ID))
                multiplier = Math.Min(multiplier, project.Amount / 100.0);
        }

        return Math.Max(0, multiplier);
    }
}
