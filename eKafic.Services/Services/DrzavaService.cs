using eKafic.Services.Database;

namespace eKafic.Services.Services;

public class DrzavaService : ReferentniService<Drzava>
{
    public DrzavaService(EKaficContext db) : base(db) { }
    protected override string Naziv => "Država";
    protected override string OpisKoristenja => "gradova";
    protected override IQueryable<int> KoristenjeIds() => Db.Gradovi.Select(x => x.DrzavaId);
}
