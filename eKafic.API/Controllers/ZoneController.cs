using eKafic.Services.Database;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

[Route("api/zone")]
public class ZoneController : ReferentniController<Zona>
{
    public ZoneController(IReferentniService<Zona> service) : base(service) { }
}
