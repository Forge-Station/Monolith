using Content.Server._Forge.Bank;
using Content.Shared._NF.Bank.BUI;
using Content.Shared._NF.Bank.Components;

namespace Content.Server._NF.Bank;

/// <summary>
/// Forge: station taxes collected by the company whose station a machine stands on (see <see cref="LocalTaxComponent"/>).
/// </summary>
public sealed partial class BankSystem
{
    private LocalTaxComponent? GetLocalTax(EntityUid source)
    {
        return Transform(source).GridUid is { } grid && TryComp(grid, out LocalTaxComponent? tax) ? tax : null;
    }

    /// <summary>The account a tax share from <paramref name="source"/> should go to.</summary>
    public SectorBankAccount ResolveTaxAccount(EntityUid source, SectorBankAccount account)
    {
        if (GetLocalTax(source) is not { } tax || !tax.Replaces.Contains(account))
            return account;

        return tax.Account;
    }

    /// <summary>
    /// Charges the extra local tax for <paramref name="kind"/> on <paramref name="amount"/>.
    /// Returns how much was paid, for callers that take it out of the player's money.
    /// </summary>
    public int PayLocalTax(EntityUid source, LocalTaxKind kind, int amount)
    {
        if (amount <= 0 || GetLocalTax(source) is not { } tax)
            return 0;

        var (rate, reason) = kind switch
        {
            LocalTaxKind.Vendor => (tax.VendorRate, LedgerEntryType.VendorTax),
            LocalTaxKind.Atm => (tax.AtmRate, LedgerEntryType.AtmTax),
            _ => (tax.ShipyardRate, LedgerEntryType.ShipyardTax),
        };

        if (!float.IsFinite(rate) || rate <= 0f)
            return 0;

        var paid = (int) Math.Floor(amount * Math.Min(rate, 1f));
        return paid > 0 && TrySectorDeposit(tax.Account, paid, reason) ? paid : 0;
    }
}
