using eKafic.Services.Database;

namespace eKafic.Services.Services;

public class RazlogOtkazivanjaService : ReferentniService<RazlogOtkazivanja>
{
    public RazlogOtkazivanjaService(EKaficContext db) : base(db) { }
    protected override string Naziv => "Razlog otkazivanja";
    protected override string OpisKoristenja => "rezervacija";
    protected override IQueryable<int> KoristenjeIds() =>
        Db.Rezervacije.Where(x => x.RazlogOtkazivanjaId != null).Select(x => x.RazlogOtkazivanjaId!.Value);
}
