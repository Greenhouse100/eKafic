using System.Security.Claims;
using eKafic.API.Filters;
using eKafic.API.Infrastructure;
using eKafic.Model.Configuration;
using eKafic.Model.Responses;
using eKafic.Services.Database;
using eKafic.Services.Interfaces;
using eKafic.Services.Recommender;
using eKafic.Services.Seed;
using eKafic.Services.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;

// Konfiguracija se čita iz .env datoteke (lokalno) ili iz environment varijabli (docker-compose).
EnvFileLoader.Load(Directory.GetCurrentDirectory());

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/ekafic-api-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

    var jwtSettings = JwtSettings.FromEnvironment();
    var connectionString = ConfigKeys.BuildConnectionString();
    var corsOrigins = ConfigKeys.Required(ConfigKeys.CorsOrigins)
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    // ---------------- Baza i servisi (Scoped: dijele isti DbContext unutar zahtjeva) ----------------
    builder.Services.AddDbContext<EKaficContext>(o => o.UseSqlServer(connectionString));
    builder.Services.AddMemoryCache();
    builder.Services.AddHttpContextAccessor();

    builder.Services.AddSingleton(jwtSettings);
    builder.Services.AddSingleton<JwtTokenService>();
    // Jedna instanca: servisi kroz IMessagePublisher stavljaju poruke u red, a ista instanca ih kao hosted servis šalje.
    builder.Services.AddSingleton<RabbitMqPublisher>();
    builder.Services.AddSingleton<IMessagePublisher>(sp => sp.GetRequiredService<RabbitMqPublisher>());
    builder.Services.AddHostedService(sp => sp.GetRequiredService<RabbitMqPublisher>());
    builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
    builder.Services.AddScoped<IAuthService, AuthService>();
    builder.Services.AddScoped<IProfilService, ProfilService>();
    builder.Services.AddScoped<IKorisnikService, KorisnikService>();
    builder.Services.AddScoped<IReferentniService<Drzava>, DrzavaService>();
    builder.Services.AddScoped<IReferentniService<Zona>, ZonaService>();
    builder.Services.AddScoped<IReferentniService<OblikStola>, OblikStolaService>();
    builder.Services.AddScoped<IReferentniService<Pogodnost>, PogodnostService>();
    builder.Services.AddScoped<IReferentniService<RazlogOtkazivanja>, RazlogOtkazivanjaService>();
    builder.Services.AddScoped<IGradService, GradService>();
    builder.Services.AddScoped<IKaficService, KaficService>();
    builder.Services.AddScoped<IKaficAnalizaService, KaficAnalizaService>();
    builder.Services.AddScoped<IStoService, StoService>();
    builder.Services.AddScoped<IRezervacijaService, RezervacijaService>();
    builder.Services.AddScoped<IRezervacijaPozadinskiService, RezervacijaPozadinskiService>();
    builder.Services.AddScoped<IRecenzijaService, RecenzijaService>();
    builder.Services.AddScoped<INotifikacijaService, NotifikacijaService>();
    builder.Services.AddSingleton<PreporukaModelCache>();
    builder.Services.AddScoped<IRecommenderService, RecommenderService>();
    builder.Services.AddScoped<IPreporukaModelService, PreporukaModelService>();
    builder.Services.AddScoped<IIzvjestajService, IzvjestajService>();
    builder.Services.AddScoped<DataSeeder>();
    builder.Services.AddHostedService<RezervacijeHostedService>();
    builder.Services.AddHostedService<PreporukeTreningHostedService>();

    // ---------------- Kontroleri, validacija i greške ----------------
    builder.Services.AddControllers(o => o.Filters.Add<ExceptionFilter>())
        .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter()))
        .ConfigureApiBehaviorOptions(o =>
        {
            // Validacijske greške vraćaju se u istom formatu kao i ostale greške (poruka po polju).
            o.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .Where(e => e.Value?.Errors.Count > 0)
                    .ToDictionary(
                        e => ExceptionFilter.KljucPolja(e.Key),
                        e => e.Value!.Errors.Select(x => string.IsNullOrEmpty(x.ErrorMessage) ? "Neispravna vrijednost." : x.ErrorMessage).ToArray());
                return new BadRequestObjectResult(new ErrorResponse { Message = "Provjerite unesene podatke.", Errors = errors });
            };
        });

    // ---------------- Autentifikacija (JWT) ----------------
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(o =>
        {
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtSettings.Issuer,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = jwtSettings.SigningKey,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(1),
                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role
            };
            o.Events = new JwtBearerEvents
            {
                // Token poništen odjavom više nije važeći.
                OnTokenValidated = async context =>
                {
                    var jti = context.Principal?.FindFirst("jti")?.Value;
                    var auth = context.HttpContext.RequestServices.GetRequiredService<IAuthService>();
                    if (jti == null || await auth.JeTokenOpozvanAsync(jti, context.HttpContext.RequestAborted))
                    {
                        context.Fail("Token je poništen.");
                    }
                }
            };
        });
    builder.Services.AddAuthorization();

    builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo { Title = "eKafić API", Version = "v1" });
        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Unesite JWT token dobijen sa /api/auth/login."
        });
        c.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
                Array.Empty<string>()
            }
        });
    });

    var app = builder.Build();

    app.UseSerilogRequestLogging();
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseCors();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();

    await InicijalizirajBazuAsync(app);
    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "eKafic.API se nije mogao pokrenuti.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

// Primjena migracija i seed testnih podataka; SQL Server u Dockeru se pokreće sporije od API-ja.
static async Task InicijalizirajBazuAsync(WebApplication app)
{
    const int maxPokusaja = 20;
    for (var pokusaj = 1; ; pokusaj++)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<EKaficContext>();
            await db.Database.MigrateAsync();
            await scope.ServiceProvider.GetRequiredService<DataSeeder>().SeedAsync();
            return;
        }
        catch (Exception ex) when (pokusaj < maxPokusaja)
        {
            Log.Warning("Baza još nije dostupna (pokušaj {Pokusaj}/{Max}): {Poruka}", pokusaj, maxPokusaja, ex.Message);
            await Task.Delay(TimeSpan.FromSeconds(5));
        }
    }
}
