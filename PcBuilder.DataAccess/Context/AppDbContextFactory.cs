using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace PcBuilder.DataAccess.Context;

/// <summary>
/// Design-time factory used by EF Core CLI tools (<c>dotnet ef</c>) to instantiate <see cref="AppDbContext"/>
/// by reading the local connection string from <c>PcBuilder.UI/appsettings.json</c> without hardcoded secrets.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var uiDirectory = ResolveUiProjectDirectory();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(uiDirectory)
            .AddJsonFile("appsettings.example.json", optional: true, reloadOnChange: false)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .Build();

        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string 'DefaultConnection' was not found. Ensure 'PcBuilder.UI/appsettings.json' exists in '{uiDirectory}'.");
        }

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new AppDbContext(optionsBuilder.Options);
    }

    private static string ResolveUiProjectDirectory()
    {
        var current = new DirectoryInfo(Directory.GetCurrentDirectory());

        while (current is not null)
        {
            if (string.Equals(current.Name, "PcBuilder.UI", StringComparison.OrdinalIgnoreCase) &&
                (File.Exists(Path.Combine(current.FullName, "appsettings.json")) ||
                 File.Exists(Path.Combine(current.FullName, "appsettings.example.json"))))
            {
                return current.FullName;
            }

            var candidateUiPath = Path.Combine(current.FullName, "PcBuilder.UI");
            if (Directory.Exists(candidateUiPath))
            {
                return candidateUiPath;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            "Could not locate the 'PcBuilder.UI' directory while resolving configuration for design-time DbContext creation.");
    }
}
