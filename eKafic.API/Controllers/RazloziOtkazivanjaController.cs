using eKafic.Services.Database;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

[Route("api/razlozi-otkazivanja")]
public class RazloziOtkazivanjaController : ReferentniController<RazlogOtkazivanja>
{
    public RazloziOtkazivanjaController(IReferentniService<RazlogOtkazivanja> service) : base(service) { }
}
