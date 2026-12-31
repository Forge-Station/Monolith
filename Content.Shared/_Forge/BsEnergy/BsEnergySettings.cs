namespace Content.Shared._Forge.BsEnergy;

public sealed class BsEnergySettings
{
    public const int KvtConst = 1000;
    public const int MvtConst = 1000000;

    public const int PassiveIncome = 5;                 // Credits per kW per minute for energy no receiver bought
    public const float PassiveFullPricePower = 1 * MvtConst; // Watts paid in full; past this, passive income grows as a square root
    public const int PasswordMaxLenght = 20;            // Максимальная длина пароля
    public const float UpdateInterval = 1.0f;           // Частота обновления расчётов (задержка в секундах)
    public const float GeneratorLossFactor = 0.9f;      // Коэффициент передачи энергии в диапазоне (0; 1]

    /// <summary>
    /// Credits per minute for energy no receiver bought. Selling to other players is meant to pay better, so the price
    /// is low and falls off: four times <see cref="PassiveFullPricePower"/> pays only twice as much.
    /// </summary>
    public static float GetPassiveIncomePerMinute(float watts)
    {
        if (watts <= 0f)
            return 0f;

        var paidWatts = watts <= PassiveFullPricePower
            ? watts
            : MathF.Sqrt(watts * PassiveFullPricePower);

        return paidWatts / KvtConst * PassiveIncome;
    }
}
