using DuanNet.Models;

namespace DuanNet.Tests.Unit;

[TestFixture]
public class StoreClockTests
{
    [Test, Description("Giờ Việt Nam = UTC + 7")]
    public void ToVietnamTime_AddsSevenHours()
    {
        var utc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        Assert.That(StoreClock.ToVietnamTime(utc), Is.EqualTo(new DateTime(2026, 1, 1, 7, 0, 0)));
    }

    [Test, Description("Đầu ngày Việt Nam 01/01 = 17:00 UTC ngày 31/12")]
    public void VietnamDateToUtc_ReturnsPreviousDay1700()
    {
        var utc = StoreClock.VietnamDateToUtc(new DateTime(2026, 1, 1, 15, 30, 0));
        Assert.That(utc, Is.EqualTo(new DateTime(2025, 12, 31, 17, 0, 0)));
    }

    [Test, Description("TodayStartUtc là 00:00 giờ VN và nằm trong vòng 24 giờ gần nhất")]
    public void TodayStartUtc_IsMidnightVietnamWithinLast24Hours()
    {
        var start = StoreClock.TodayStartUtc;
        Assert.Multiple(() =>
        {
            Assert.That(StoreClock.ToVietnamTime(start).TimeOfDay, Is.EqualTo(TimeSpan.Zero));
            Assert.That(start, Is.LessThanOrEqualTo(DateTime.UtcNow));
            Assert.That(start, Is.GreaterThan(DateTime.UtcNow.AddHours(-24)));
        });
    }

    [Test, Description("Đổi UTC → giờ VN → UTC cho lại đúng ngày")]
    public void RoundTrip_KeepsSameDay()
    {
        var utc = new DateTime(2026, 6, 15, 10, 0, 0, DateTimeKind.Utc);
        var local = StoreClock.ToVietnamTime(utc);
        Assert.That(StoreClock.VietnamDateToUtc(local), Is.EqualTo(new DateTime(2026, 6, 14, 17, 0, 0)));
    }
}
