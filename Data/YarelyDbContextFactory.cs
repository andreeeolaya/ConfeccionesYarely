using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace ConfeccionesYarely.Data;

public class YarelyDbContextFactory : IDesignTimeDbContextFactory<YarelyDbContext>
{
    public YarelyDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder().SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true).AddEnvironmentVariables().Build();
        return new YarelyDbContext(new DbContextOptionsBuilder<YarelyDbContext>()
            .UseSqlServer(configuration.GetConnectionString("DefaultConnection")
                ?? "Server=(localdb)\\MSSQLLocalDB;Database=ConfeccionesYarely;Trusted_Connection=True;TrustServerCertificate=True").Options);
    }
}
