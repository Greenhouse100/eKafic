using eKafic.Model.Exceptions;

namespace eKafic.Services.Helpers;

/// <summary>
/// Jedinstveno mjesto za rad s vremenom: sva vremena se u bazi čuvaju u UTC-u (DateTime.UtcNow),
/// a lokalno vrijeme kafića (vremenska zona TZ iz .env) koristi se samo za radno vrijeme,
/// kalendarske datume u filterima i tekst obavijesti.
/// </summary>
public static class Vrijeme
{
    public static DateTime UtcSada => DateTime.UtcNow;

    /// <summary>Pretvara vrijeme u UTC; vrijeme bez oznake zone tumači se kao lokalno vrijeme kafića.</summary>
    public static DateTime UUtc(DateTime vrijeme)
    {
        if (vrijeme.Kind == DateTimeKind.Utc)
        {
            return vrijeme;
        }

        if (vrijeme.Kind == DateTimeKind.Local)
        {
            return vrijeme.ToUniversalTime();
        }

        if (TimeZoneInfo.Local.IsInvalidTime(vrijeme))
        {
            throw new BusinessException("Odabrano vrijeme ne postoji zbog prelaska na ljetno računanje vremena. Odaberite drugo vrijeme.");
        }

        return TimeZoneInfo.ConvertTimeToUtc(vrijeme, TimeZoneInfo.Local);
    }

    /// <summary>
    /// Vrijeme pročitano iz baze (bez oznake zone) je uvijek UTC; vrijeme označeno kao lokalno se pretvara.
    /// </summary>
    public static DateTime UUtcIzBaze(DateTime vrijeme) =>
        vrijeme.Kind == DateTimeKind.Local ? vrijeme.ToUniversalTime() : DateTime.SpecifyKind(vrijeme, DateTimeKind.Utc);

    /// <summary>UTC vrijeme iz baze pretvara u lokalno vrijeme kafića.</summary>
    public static DateTime ULokalno(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(UUtcIzBaze(utc), TimeZoneInfo.Local);

    /// <summary>Početak lokalnog kalendarskog dana (ponoć) izražen u UTC-u.</summary>
    public static DateTime PocetakDanaUtc(DateTime datum) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(datum.Date, DateTimeKind.Unspecified), TimeZoneInfo.Local);

    /// <summary>Tekst termina za obavijesti, u lokalnom vremenu (npr. "14.10.2026. u 18:00–20:00").</summary>
    public static string Termin(DateTime pocetakUtc, DateTime krajUtc)
    {
        var od = ULokalno(pocetakUtc);
        var doV = ULokalno(krajUtc);
        return $"{od:dd.MM.yyyy.} u {od:HH:mm}–{doV:HH:mm}";
    }
}
