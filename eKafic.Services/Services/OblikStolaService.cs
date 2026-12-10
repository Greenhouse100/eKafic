using eKafic.Services.Database;

namespace eKafic.Services.Services;

public class OblikStolaService : ReferentniService<OblikStola>
{
    public OblikStolaService(EKaficContext db) : base(db) { }
    protected override string Naziv => "Oblik stola";
    protected override string OpisKoristenja => "stolova";
    protected override IQueryable<int> KoristenjeIds() => Db.Stolovi.Select(x => x.OblikStolaId);
}
