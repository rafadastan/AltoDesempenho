using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using StudySystem.Application.Common;
using StudySystem.Application.Services;
using StudySystem.CrossCutting.Security;

namespace StudySystem.CrossCutting;

public static class DependencyInjection
{
    public static IServiceCollection AddCrossCutting(this IServiceCollection services, IConfiguration configuration)
    {
        var jwtSection = configuration.GetSection("Jwt");
        services.Configure<JwtOptions>(jwtSection);

        var jwtOptions = jwtSection.Get<JwtOptions>() ?? new JwtOptions();
        if (string.IsNullOrWhiteSpace(jwtOptions.Key) || jwtOptions.Key.Length < 32)
            throw new InvalidOperationException(
                "Jwt:Key não configurada ou com menos de 32 caracteres. " +
                "Em Development, defina com 'dotnet user-secrets set \"Jwt:Key\" \"<chave-aleatoria-com-32+-caracteres>\"' " +
                "no projeto StudySystem.API. Em produção, use a variável de ambiente Jwt__Key.");

        services.AddHttpContextAccessor();
        services.AddScoped<ITenantContext, TenantContext>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IEmailSender, LogEmailSender>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "unique_name"
                };
            });

        services.AddAuthorization();

        // Validadores FluentValidation
        services.AddScoped<FluentValidation.IValidator<StudySystem.Application.DTOs.CadastroInput>, StudySystem.Application.Validators.CadastroInputValidator>();
        services.AddScoped<FluentValidation.IValidator<StudySystem.Application.DTOs.LoginInput>, StudySystem.Application.Validators.LoginInputValidator>();
        services.AddScoped<FluentValidation.IValidator<StudySystem.Application.DTOs.ConfirmarEmailInput>, StudySystem.Application.Validators.ConfirmarEmailInputValidator>();
        services.AddScoped<FluentValidation.IValidator<StudySystem.Application.DTOs.DisciplinaInput>, StudySystem.Application.Validators.DisciplinaInputValidator>();
        services.AddScoped<FluentValidation.IValidator<StudySystem.Application.DTOs.TopicoInput>, StudySystem.Application.Validators.TopicoInputValidator>();
        services.AddScoped<FluentValidation.IValidator<StudySystem.Application.DTOs.PlanoEstudoInput>, StudySystem.Application.Validators.PlanoEstudoInputValidator>();
        services.AddScoped<FluentValidation.IValidator<StudySystem.Application.DTOs.SimuladoInput>, StudySystem.Application.Validators.SimuladoInputValidator>();
        services.AddScoped<FluentValidation.IValidator<StudySystem.Application.DTOs.ResultadoDisciplinaInput>, StudySystem.Application.Validators.ResultadoDisciplinaInputValidator>();
        services.AddScoped<FluentValidation.IValidator<StudySystem.Application.DTOs.RegistroAulaInput>, StudySystem.Application.Validators.RegistroAulaInputValidator>();
        services.AddScoped<FluentValidation.IValidator<StudySystem.Application.DTOs.MaterialInput>, StudySystem.Application.Validators.MaterialInputValidator>();
        services.AddScoped<FluentValidation.IValidator<StudySystem.Application.DTOs.AnaliseMateriaInput>, StudySystem.Application.Validators.AnaliseMateriaInputValidator>();

        // Serviços de aplicação
        services.AddScoped<IAuthAppService, AuthAppService>();
        services.AddScoped<IConteudoProgramaticoAppService, ConteudoProgramaticoAppService>();
        services.AddScoped<IPlanejamentoAppService, PlanejamentoAppService>();
        services.AddScoped<IAcompanhamentoAppService, AcompanhamentoAppService>();
        services.AddScoped<IAvaliacaoAppService, AvaliacaoAppService>();
        services.AddScoped<IMateriaisLeituraAppService, MateriaisLeituraAppService>();

        return services;
    }
}
