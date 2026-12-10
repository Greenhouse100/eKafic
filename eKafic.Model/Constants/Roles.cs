namespace eKafic.Model.Constants;

/// <summary>Nazivi uloga (isti su u seed podacima i u [Authorize(Roles = ...)] atributima).</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Korisnik = "Korisnik";

    /// <summary>Radnik kafića: vodi raspored i zauzetost stolova svog kafića (desktop aplikacija).</summary>
    public const string Radnik = "Radnik";

    /// <summary>Za [Authorize(Roles = ...)] na akcijama koje smiju i administrator i radnik.</summary>
    public const string AdminIliRadnik = Admin + "," + Radnik;

    public static readonly string[] Sve = { Admin, Korisnik, Radnik };
}
