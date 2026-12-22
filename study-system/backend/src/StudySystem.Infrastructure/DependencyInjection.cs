using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StudySystem.Domain.Repositories;
using StudySystem.Infrastructure.Persistence;
using StudySystem.Infrastructure.Repositories;

namespace StudySystem.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection não configurada. " +
                "Em Development, defina com 'dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"Host=...;Database=...;Username=...;Password=...\"' " +
                "no projeto StudySystem.API. Em produção, use a variável de ambiente ConnectionStrings__DefaultConnection.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IDisciplinaRepository, DisciplinaRepository>();
        services.AddScoped<IAliasPendenteRepository, AliasPendenteRepository>();
        services.AddScoped<ITopicoProgramaticoRepository, TopicoProgramaticoRepository>();
        services.AddScoped<ISnapshotRaioXRepository, SnapshotRaioXRepository>();
        services.AddScoped<IPlanoEstudoSemanalRepository, PlanoEstudoSemanalRepository>();
        services.AddScoped<IEstrategiaQuestoesRepository, EstrategiaQuestoesRepository>();
        services.AddScoped<IRegistroHorasSemanalRepository, RegistroHorasSemanalRepository>();
        services.AddScoped<IDesempenhoTopicoRepository, DesempenhoTopicoRepository>();
        services.AddScoped<IRegistroAulaRepository, RegistroAulaRepository>();
        services.AddScoped<ISimuladoRepository, SimuladoRepository>();
        services.AddScoped<IChecklistRevisaoSimuladoRepository, ChecklistRevisaoSimuladoRepository>();
        services.AddScoped<IMaterialEstudoRepository, MaterialEstudoRepository>();
        services.AddScoped<IProgressoLeituraPDFRepository, ProgressoLeituraPDFRepository>();
        services.AddScoped<IAnaliseMateriaRepository, AnaliseMateriaRepository>();

        return services;
    }
}
