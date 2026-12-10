using eKafic.Services.Database;

namespace eKafic.Services.Services;

public class ZonaService : ReferentniService<Zona>
{
    public ZonaService(EKaficContext db) : base(db) { }
    protected override string Naziv => "Zona";
    protected override string OpisKoristenja => "stolova";
    protected override IQueryable<int> KoristenjeIds() => Db.Stolovi.Select(x => x.ZonaId);
}
