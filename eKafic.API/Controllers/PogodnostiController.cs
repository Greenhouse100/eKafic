using eKafic.Services.Database;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

[Route("api/pogodnosti")]
public class PogodnostiController : ReferentniController<Pogodnost>
{
    public PogodnostiController(IReferentniService<Pogodnost> service) : base(service) { }
}
