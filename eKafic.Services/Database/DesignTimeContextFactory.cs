using eKafic.Model.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace eKafic.Services.Database;

/// <summary>
/// Koristi se samo za EF alate (dotnet ef migrations add ...); konekcija se čita iz .env datoteke.
/// </summary>
public class DesignTimeContextFactory : IDesignTimeDbContextFactory<EKaficContext>
{
    public EKaficContext CreateDbContext(string[] args)
    {
        EnvFileLoader.Load(Directory.GetCurrentDirectory());
        var options = new DbContextOptionsBuilder<EKaficContext>()
            .UseSqlServer(ConfigKeys.BuildConnectionString())
            .Options;
        return new EKaficContext(options);
    }
}
