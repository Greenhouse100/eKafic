using eKafic.Model.Exceptions;
using eKafic.Model.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace eKafic.API.Filters;

/// <summary>
/// Mapira custom izuzetke na HTTP statuse i vraća standardizovan ErrorResponse.
/// Neočekivane greške se logiraju sa svim detaljima, a klijent dobija samo opštu poruku
/// (bez stack trace-a i infrastrukturnih detalja izvan Development okruženja).
/// </summary>
public class ExceptionFilter : IExceptionFilter
{
    private readonly ILogger<ExceptionFilter> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionFilter(ILogger<ExceptionFilter> logger, IHostEnvironment env)
    {
        _logger = logger;
        _env = env;
    }

    /// <summary>Naziv polja u formatu koji koristi klijent (camelCase), npr. "KorisnickoIme" → "korisnickoIme".</summary>
    public static string KljucPolja(string naziv) =>
        string.IsNullOrEmpty(naziv) ? "zahtjev" : char.ToLowerInvariant(naziv[0]) + naziv[1..];

    public void OnException(ExceptionContext context)
    {
        var request = context.HttpContext.Request;
        var (status, message) = context.Exception switch
        {
            ConflictException e => (StatusCodes.Status409Conflict, e.Message),
            BusinessException e => (StatusCodes.Status400BadRequest, e.Message),
            UnauthorizedAppException e => (StatusCodes.Status401Unauthorized, e.Message),
            ForbiddenException e => (StatusCodes.Status403Forbidden, e.Message),
            NotFoundException e => (StatusCodes.Status404NotFound, e.Message),
            DbUpdateException => (StatusCodes.Status409Conflict, "Zapis nije moguće sačuvati jer je u konfliktu s postojećim podacima."),
            _ => (StatusCodes.Status500InternalServerError, "Došlo je do neočekivane greške. Pokušajte ponovo kasnije.")
        };

        if (status >= 500 || context.Exception is DbUpdateException)
        {
            _logger.LogError(context.Exception, "Neobrađena greška: {Method} {Path}{Query} (korisnik: {User})",
                request.Method, request.Path, request.QueryString, context.HttpContext.User.Identity?.Name ?? "anonimni");
        }
        else
        {
            _logger.LogWarning("Odbijen zahtjev {Method} {Path}: {Status} {Message}", request.Method, request.Path, status, message);
        }

        var response = new ErrorResponse { Message = message };
        if (context.Exception is BusinessException { Polje: not null } poslovna)
        {
            response.Errors[KljucPolja(poslovna.Polje)] = new[] { message };
        }

        if (_env.IsDevelopment() && status >= 500)
        {
            response.Errors["detalji"] = new[] { context.Exception.ToString() };
        }

        context.Result = new ObjectResult(response) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}
