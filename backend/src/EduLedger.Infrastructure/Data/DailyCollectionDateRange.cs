namespace EduLedger.Infrastructure.Data;

public static class DailyCollectionDateRange
{
    public static (DateTimeOffset Start, DateTimeOffset End) GetUtcRange(DateOnly date, TimeZoneInfo timeZone)
    {
        var localStart = date.ToDateTime(TimeOnly.MinValue);
        var localEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue);

        return (
            new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localStart, timeZone)),
            new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localEnd, timeZone)));
    }
}
