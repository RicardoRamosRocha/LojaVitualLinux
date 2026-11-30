using LojaVirtual.Services;
using Xunit;

namespace LojaVirtual.Tests;

public sealed class AdminDisplayTimeZoneTests
{
    [Fact]
    public void Converts_utc_to_brasilia_without_changing_the_stored_value()
    {
        var utc = new DateTime(2026, 11, 30, 21, 17, 36, DateTimeKind.Utc);

        var displayed = AdminDisplayTimeZone.ToBrasilia(utc);

        Assert.Equal(new DateTime(2026, 11, 30, 18, 17, 36), displayed);
        Assert.Equal(DateTimeKind.Unspecified, displayed.Kind);
    }
}
