using eKafic.Model.Constants;
using eKafic.Model.Exceptions;
using eKafic.Model.Requests;

namespace eKafic.Services.Helpers;

public static class ImageHelper
{
    private const string Jpeg = "image/jpeg";
    private const string Png = "image/png";
    private const string Polje = nameof(SlikaRequest.SlikaBase64);

    /// <summary>
    /// Dekodira base64 sliku i provjerava stvarni tip datoteke (magic bytes), a ne samo ekstenziju.
    /// Ako klijent pošalje data URI (data:image/png;base64,...), navedeni MIME tip mora biti JPEG ili PNG
    /// i mora odgovarati sadržaju. Dozvoljeni su JPEG i PNG do 2 MB.
    /// </summary>
    public static byte[] DecodeAndValidate(string base64)
    {
        var data = base64;
        string? navedeniMime = null;
        var comma = data.IndexOf(',');
        if (data.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && comma > 0)
        {
            navedeniMime = data[5..comma].Split(';')[0].Trim().ToLowerInvariant();
            data = data[(comma + 1)..];
        }

        if (navedeniMime != null && navedeniMime != Jpeg && navedeniMime != Png)
        {
            throw new BusinessException("Dozvoljeni su samo JPG i PNG formati slike.", Polje);
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(data);
        }
        catch (FormatException)
        {
            throw new BusinessException("Slika nije ispravno kodirana. Odaberite JPG ili PNG datoteku.", Polje);
        }

        if (bytes.Length == 0)
        {
            throw new BusinessException("Odabrana slika je prazna. Odaberite JPG ili PNG datoteku.", Polje);
        }

        if (bytes.Length > AppConstants.MaxSlikaBytes)
        {
            throw new BusinessException("Slika je prevelika. Dozvoljena veličina je najviše 2 MB.", Polje);
        }

        var stvarniMime = GetMimeType(bytes) ?? throw new BusinessException("Dozvoljeni su samo JPG i PNG formati slike.", Polje);
        if (navedeniMime != null && navedeniMime != stvarniMime)
        {
            throw new BusinessException("Sadržaj datoteke ne odgovara navedenom tipu slike. Odaberite ispravnu JPG ili PNG datoteku.", Polje);
        }

        return bytes;
    }

    /// <summary>Tip slike prema prvim bajtovima datoteke (magic bytes); null ako nije JPEG ni PNG.</summary>
    public static string? GetMimeType(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return Jpeg;
        }

        if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47
            && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
        {
            return Png;
        }

        return null;
    }
}
