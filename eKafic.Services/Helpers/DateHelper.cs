namespace eKafic.Services.Helpers;

public static class DateHelper
{
    /// <summary>Pretvara DayOfWeek (nedjelja = 0) u format baze (ponedjeljak = 1 ... nedjelja = 7).</summary>
    public static int DanUSedmici(DateTime datum) => datum.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)datum.DayOfWeek;

    public static int MinuteOdPonoci(DateTime datum) => datum.Hour * 60 + datum.Minute;

    public static string FormatMinute(int minute) => $"{minute / 60:00}:{minute % 60:00}";
}
