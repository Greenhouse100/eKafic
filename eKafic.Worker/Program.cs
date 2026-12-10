using eKafic.Model.Configuration;
using eKafic.Worker;
using Serilog;
using Serilog.Events;

// Konfiguracija se čita iz .env datoteke (lokalno) ili iz environment varijabli (docker-compose).
EnvFileLoader.Load(Directory.GetCurrentDirectory());

// Logovi idu na konzolu (docker logs) i u datoteku, kako bi se problem mogao reproducirati i nakon pada servisa.
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/ekafic-worker-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14)
    .CreateLogger();

try
{
    var builder = Host.CreateApplicationBuilder(args);
    builder.Services.AddSerilog();
    builder.Services.AddSingleton<SmtpEmailSender>();
    builder.Services.AddHostedService<EmailConsumer>();

    await builder.Build().RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "eKafic.Worker se nije mogao pokrenuti ili je neočekivano zaustavljen.");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}
