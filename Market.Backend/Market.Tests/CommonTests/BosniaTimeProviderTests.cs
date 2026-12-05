using Market.Application.Common;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.CommonTests;

public class BosniaTimeProviderTests
{
    [Theory]
    [InlineData(1, 1)]  // winter time, UTC+1
    [InlineData(7, 2)]  // summer time, UTC+2
    public void Zone_IsUtcPlusOneInWinterAndPlusTwoInSummer(int month, int hours)
    {
        var offset = BosniaTimeProvider.Zone.GetUtcOffset(new DateTime(2030, month, 15, 12, 0, 0, DateTimeKind.Utc));

        Assert.Equal(TimeSpan.FromHours(hours), offset);
    }

    [Fact]
    public void LocalNow_StartsTheNewDayAtMidnightInBosnia()
    {
        // 23:30 UTC on 31 December is already 00:30 on 1 January here.
        var clock = new FakeTimeProvider(new DateTimeOffset(2030, 12, 31, 23, 30, 0, TimeSpan.Zero));
        clock.SetLocalTimeZone(BosniaTimeProvider.Zone);

        Assert.Equal(new DateTime(2031, 1, 1), clock.GetLocalNow().Date);
        Assert.Equal(new DateTime(2030, 12, 31), clock.GetUtcNow().UtcDateTime.Date);
    }

    [Fact]
    public void ToLocal_ShowsAUtcMomentInBosnianTime()
    {
        var clock = new BosniaTimeProvider();

        Assert.Equal(new DateTime(2030, 3, 1, 0, 30, 0), clock.ToLocal(new DateTime(2030, 2, 28, 23, 30, 0, DateTimeKind.Utc)));
        Assert.Equal(new DateTime(2030, 7, 1, 0, 30, 0), clock.ToLocal(new DateTime(2030, 6, 30, 22, 30, 0)));
    }
}
