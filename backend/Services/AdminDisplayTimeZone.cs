namespace LojaVirtual.Services;

public static class AdminDisplayTimeZone
{
    private static readonly TimeZoneInfo BrasiliaTimeZone = ResolveBrasiliaTimeZone();

    public static DateTime ToBrasilia(DateTime utcValue)
    {
        var normalizedUtc = utcValue.Kind == DateTimeKind.Utc
            ? utcValue
            : DateTime.SpecifyKind(utcValue, DateTimeKind.Utc);

        return TimeZoneInfo.ConvertTimeFromUtc(normalizedUtc, BrasiliaTimeZone);
    }

    private static TimeZoneInfo ResolveBrasiliaTimeZone()
    {
        foreach (var timeZoneId in new[] { "E. South America Standard Time", "America/Sao_Paulo" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone(
            "Brasilia Standard Time",
            TimeSpan.FromHours(-3),
            "Brasília (UTC-03:00)",
            "Brasília (UTC-03:00)");
    }
}
