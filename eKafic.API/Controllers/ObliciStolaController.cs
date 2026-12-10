using eKafic.Services.Database;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

[Route("api/oblici-stola")]
public class ObliciStolaController : ReferentniController<OblikStola>
{
    public ObliciStolaController(IReferentniService<OblikStola> service) : base(service) { }
}
