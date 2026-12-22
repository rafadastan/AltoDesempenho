using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using StudySystem.Infrastructure.Persistence;

namespace StudySystem.Infrastructure.Persistence;

/// <summary>
/// Fábrica usada pelo `dotnet ef` em design-time (sem subir a API).
/// Ordem de precedência da connection string:
/// 1. variável de ambiente STUDYSYSTEM_DB_CONNECTION;
/// 2. variável de ambiente ConnectionStrings__DefaultConnection;
/// 3. User Secrets do projeto StudySystem.API;
/// 4. appsettings.Development.json / appsettings.json do projeto StudySystem.API.
/// Nenhuma senha ou connection string fica versionada no repositório.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    // Precisa ser igual ao <UserSecretsId> de StudySystem.API.csproj.
    private const string ApiUserSecretsId = "8c1e5a2f-4b7d-4e9a-9c3f-2d6b7a1e5f90";

    public AppDbContext CreateDbContext(string[] args)
    {
        var configuration = BuildConfiguration();
        var connectionString = Environment.GetEnvironmentVariable("STUDYSYSTEM_DB_CONNECTION")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection não configurada. " +
                "Defina com 'dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"Host=...;Database=...;Username=...;Password=...\"' " +
                "no projeto StudySystem.API, ou use a variável de ambiente STUDYSYSTEM_DB_CONNECTION / ConnectionStrings__DefaultConnection.");

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName))
            .Options;

        return new AppDbContext(options);
    }

    private static IConfiguration BuildConfiguration()
    {
        var apiProjectPath = FindApiProjectPath();
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";

        var builder = new ConfigurationBuilder();

        if (apiProjectPath is not null)
        {
            builder
                .SetBasePath(apiProjectPath)
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile($"appsettings.{environment}.json", optional: true);
        }

        // Carrega o mesmo secrets.json do `dotnet user-secrets` (fora do repositório).
        var secretsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Microsoft", "UserSecrets", ApiUserSecretsId, "secrets.json");
        builder.AddJsonFile(secretsPath, optional: true);

        return builder.Build();
    }

    /// <summary>Localiza a pasta do projeto StudySystem.API a partir do diretório atual ou do binário.</summary>
    private static string? FindApiProjectPath()
    {
        var probes = new List<string>();
        var cwd = Directory.GetCurrentDirectory();
        probes.Add(cwd);
        probes.Add(Path.Combine(cwd, "src", "StudySystem.API"));
        probes.Add(Path.Combine(cwd, "..", "StudySystem.API"));
        probes.Add(Path.Combine(cwd, "..", "..", "StudySystem.API"));

        // A partir de src/StudySystem.API/bin/Debug/net10.0 sobe até .../StudySystem.API
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            probes.Add(dir.FullName);
            dir = dir.Parent;
        }

        foreach (var probe in probes.Select(Path.GetFullPath))
        {
            if (File.Exists(Path.Combine(probe, "appsettings.json")) &&
                File.Exists(Path.Combine(probe, "StudySystem.API.csproj")))
            {
                return probe;
            }
        }

        return null;
    }
}
