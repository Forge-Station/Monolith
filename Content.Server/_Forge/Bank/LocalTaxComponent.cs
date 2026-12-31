using Content.Shared._NF.Bank.Components;

namespace Content.Server._Forge.Bank;

/// <summary>
/// Put on a station grid: the taxes of its vending machines, ATMs and shipyard consoles go to <see cref="Account"/>.
/// Shares that would go to an account in <see cref="Replaces"/> go to <see cref="Account"/> instead,
/// and the rates below are charged on top for <see cref="Account"/>.
/// </summary>
[RegisterComponent]
public sealed partial class LocalTaxComponent : Component
{
    [DataField(required: true)]
    public SectorBankAccount Account = SectorBankAccount.Invalid;

    /// <summary>Accounts whose tax share on this grid goes to <see cref="Account"/>.</summary>
    [DataField]
    public List<SectorBankAccount> Replaces = new();

    /// <summary>Extra share of each vending machine sale.</summary>
    [DataField]
    public float VendorRate;

    /// <summary>Extra share of each ATM deposit, taken from the deposit.</summary>
    [DataField]
    public float AtmRate;

    /// <summary>Extra share of each shuttle sale payout, taken from the payout.</summary>
    [DataField]
    public float ShipyardRate;
}

public enum LocalTaxKind : byte
{
    Vendor,
    Atm,
    Shipyard,
}
