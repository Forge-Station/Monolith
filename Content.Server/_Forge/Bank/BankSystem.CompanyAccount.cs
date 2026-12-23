using System.Diagnostics.CodeAnalysis;
using Content.Server._Mono.Company;
using Content.Shared._Mono.Company;
using Content.Shared._NF.Bank.Components;
using Robust.Shared.Prototypes;

namespace Content.Server._NF.Bank;

/// <summary>
/// Forge: a sector account with a <see cref="SectorBankAccountInfo.Company"/> keeps no money of its own.
/// Every deposit, withdrawal and balance check goes to that company's treasury instead.
/// </summary>
public sealed partial class BankSystem
{
    [Dependency] private CompanyManager _forgeCompanies = default!;
    [Dependency] private IPrototypeManager _forgeProto = default!;

    private bool TryGetAccountCompany(SectorBankComponent bank, SectorBankAccount account, [NotNullWhen(true)] out ProtoId<CompanyPrototype>? company)
    {
        company = null;
        if (!bank.Accounts.TryGetValue(account, out var info) || info.Company is not { } linked)
            return false;

        if (!_forgeProto.HasIndex(linked))
            return false;

        company = linked;
        return true;
    }

    /// <summary>The company whose treasury backs <paramref name="account"/>, if any.</summary>
    public ProtoId<CompanyPrototype>? GetAccountCompany(SectorBankAccount account)
    {
        if (!TryComp(_sectorService.GetServiceEntity(), out SectorBankComponent? bank))
            return null;

        return TryGetAccountCompany(bank, account, out var company) ? company : null;
    }

    /// <summary>
    /// True unless <paramref name="account"/> is a company treasury and <paramref name="user"/> is not in that company.
    /// </summary>
    public bool IsAccountCompanyMember(EntityUid user, SectorBankAccount account)
    {
        if (GetAccountCompany(account) is not { } company)
            return true;

        return TryComp(user, out CompanyComponent? member) && member.CompanyName == company;
    }
}
