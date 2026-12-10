using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

/// <summary>Osnova svih kontrolera: svaki endpoint zahtijeva prijavu, osim onih označenih sa [AllowAnonymous].</summary>
[ApiController]
[Authorize]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
}
