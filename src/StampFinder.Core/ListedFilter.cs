namespace StampFinder.Core;

/// <summary>How recently a listing must have been listed to be shown.</summary>
public enum ListedWithin
{
    All,
    Today,
    ThisWeek,
    ThisMonth,
    Custom,
}

/// <summary>
/// Turns the "listed" choice into a span of calendar days (local time, both ends included) and
/// tests a listing against it. A listing's date is the date the website says it was listed;
/// when the website does not say, the day StampFinder first saw it stands in.
/// </summary>
public static class ListedFilter
{
    public static DateTime DateOf(Listing listing) => (listing.ListedUtc ?? listing.FirstSeenUtc).ToLocalTime().Date;

    /// <summary>The first and last day shown; null means no limit on that side.</summary>
    public static (DateTime? From, DateTime? To) Range(ListedWithin choice, DateTime today, AppSettings settings, DateTime? customFrom, DateTime? customTo)
    {
        today = today.Date;
        return choice switch
        {
            ListedWithin.Today => (today, today),
            ListedWithin.ThisWeek => (today.AddDays(1 - settings.ListedThisWeekDays), today),
            ListedWithin.ThisMonth => (today.AddDays(1 - settings.ListedThisMonthDays), today),
            // Dates picked the wrong way round still mean the days between them.
            ListedWithin.Custom when customFrom > customTo => (customTo?.Date, customFrom?.Date),
            ListedWithin.Custom => (customFrom?.Date, customTo?.Date),
            _ => (null, null),
        };
    }

    public static bool Shows((DateTime? From, DateTime? To) range, Listing listing)
    {
        var date = DateOf(listing);
        return (range.From is null || date >= range.From) && (range.To is null || date <= range.To);
    }
}
