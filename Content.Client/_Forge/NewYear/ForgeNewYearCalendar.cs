namespace Content.Client._Forge.NewYear;

/// <summary>What the lobby greeting says on a given day.</summary>
public enum ForgeNewYearStage : byte
{
    /// <summary>Any other time of the year: a plain holiday greeting.</summary>
    Holidays,
    /// <summary>December before its last day: days left.</summary>
    Days,
    /// <summary>31 December: hours, minutes and seconds left.</summary>
    Clock,
    /// <summary>1 to 14 January: the new year itself.</summary>
    Greeting,
}

public static class ForgeNewYearCalendar
{
    /// <summary>The last January day the new year is still greeted: the Old New Year.</summary>
    private const int LastGreetingDay = 14;

    public static ForgeNewYearStage GetStage(DateTime now)
    {
        return now.Month switch
        {
            12 when now.Day == 31 => ForgeNewYearStage.Clock,
            12 => ForgeNewYearStage.Days,
            1 when now.Day <= LastGreetingDay => ForgeNewYearStage.Greeting,
            _ => ForgeNewYearStage.Holidays,
        };
    }

    /// <summary>Whether it is 1 January and the clown has not greeted the player with this year yet.</summary>
    public static bool ShouldGreet(DateTime now, int greetedYear) => now is { Month: 1, Day: 1 } && greetedYear < now.Year;

    /// <summary>Time left until midnight of the next 1 January.</summary>
    public static TimeSpan TimeLeft(DateTime now) => new DateTime(now.Year + 1, 1, 1) - now;

    /// <summary>Calendar days left, so 30 December is two days away at any hour.</summary>
    public static int DaysLeft(DateTime now) => (new DateTime(now.Year + 1, 1, 1) - now.Date).Days;
}
