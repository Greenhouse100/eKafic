using eKafic.Services.Database;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

[Route("api/drzave")]
public class DrzaveController : ReferentniController<Drzava>
{
    public DrzaveController(IReferentniService<Drzava> service) : base(service) { }
}
