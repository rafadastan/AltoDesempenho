using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StudySystem.Application.Common;
using StudySystem.Infrastructure.Persistence;

namespace StudySystem.Tests.Integration;

public sealed class FakeEmailSender : IEmailSender
{
    public Dictionary<string, string> Codigos { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Task EnviarCodigoVerificacaoAsync(string email, string codigo, CancellationToken ct = default)
    {
        Codigos[email] = codigo;
        return Task.CompletedTask;
    }
}

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"studysystem_tests_{Guid.NewGuid():N}.db");
    public FakeEmailSender EmailSender { get; } = new();

    public ApiFactory()
    {
        // Cria o schema relacional (SQLite em arquivo temporário) antes da primeira requisição.
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_dbPath}")
            .Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // Valores apenas para o host de teste; o DbContext é substituído por SQLite abaixo.
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Port=5432;Database=studysystem_tests;Username=studysystem_test");
        builder.UseSetting("Jwt:Key", Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));
        builder.ConfigureServices(services =>
        {
            var remover = services.Where(d =>
                d.ServiceType == typeof(AppDbContext) ||
                d.ServiceType == typeof(DbContextOptions<AppDbContext>) ||
                d.ServiceType == typeof(DbContextOptions) ||
                (d.ServiceType.IsGenericType && d.ServiceType.GetGenericTypeDefinition() == typeof(DbContextOptions<>)) ||
                (d.ServiceType.FullName?.Contains("IDbContextOptionsConfiguration") ?? false)).ToList();
            foreach (var d in remover) services.Remove(d);

            services.AddDbContext<AppDbContext>(o => o.UseSqlite($"Data Source={_dbPath}"));

            var email = services.Where(d => d.ServiceType == typeof(IEmailSender)).ToList();
            foreach (var d in email) services.Remove(d);
            services.AddSingleton<IEmailSender>(EmailSender);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { if (File.Exists(_dbPath)) File.Delete(_dbPath); } catch { /* arquivo em uso */ }
    }
}

public static class TestHelpers
{
    public static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public static async Task<HttpClient> CriarClienteAutenticadoAsync(ApiFactory factory, string email, string userName)
    {
        var client = factory.CreateClient();
        var cadastro = await client.PostAsJsonAsync("/api/v1/auth/cadastro", new
        {
            nome = "Usuário Teste",
            userName,
            email,
            senha = "Senha1234",
            aceiteLgpd = true
        });
        cadastro.EnsureSuccessStatusCode();

        var codigo = factory.EmailSender.Codigos[email];
        var confirmar = await client.PostAsJsonAsync("/api/v1/auth/confirmar-email", new { email, codigo });
        confirmar.EnsureSuccessStatusCode();

        var body = await confirmar.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
