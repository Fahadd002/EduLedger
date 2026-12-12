using EduLedger.Infrastructure.Data;
using Shouldly;

namespace EduLedger.Infrastructure.UnitTests;

public class DailyCollectionDateRangeTests
{
    [Test]
    public void GetUtcRange_UsesAsiaDhakaLocalMidnights()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka");

        var (start, end) = DailyCollectionDateRange.GetUtcRange(new DateOnly(2026, 12, 12), timeZone);

        start.ShouldBe(new DateTimeOffset(2026, 12, 11, 18, 0, 0, TimeSpan.Zero));
        end.ShouldBe(new DateTimeOffset(2026, 12, 12, 18, 0, 0, TimeSpan.Zero));
    }
}
