using eKafic.Services.Database;

namespace eKafic.Services.Services;

public class PogodnostService : ReferentniService<Pogodnost>
{
    public PogodnostService(EKaficContext db) : base(db) { }
    protected override string Naziv => "Pogodnost";
    protected override string OpisKoristenja => "kafića";
    protected override IQueryable<int> KoristenjeIds() => Db.KaficiPogodnosti.Select(x => x.PogodnostId);
}
