using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using StudySystem.Application.Common;

namespace StudySystem.CrossCutting.Security;

/// <summary>Tenant obtido exclusivamente da claim `sub` do JWT (PD-028).</summary>
public sealed class TenantContext : ITenantContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TenantContext(IHttpContextAccessor httpContextAccessor) => _httpContextAccessor = httpContextAccessor;

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public Guid? UsuarioId
    {
        get
        {
            var valor = User?.FindFirstValue("sub")
                        ?? User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(valor, out var id) ? id : null;
        }
    }

    public string? UserName => User?.FindFirstValue(ClaimTypes.Name) ?? User?.FindFirstValue("unique_name");

    public bool Autenticado => User?.Identity?.IsAuthenticated == true && UsuarioId.HasValue;
}

/// <summary>Envio de e-mail em desenvolvimento: registra o código OTP no log.</summary>
public sealed class LogEmailSender : IEmailSender
{
    private readonly ILogger<LogEmailSender> _logger;
    public LogEmailSender(ILogger<LogEmailSender> logger) => _logger = logger;

    public Task EnviarCodigoVerificacaoAsync(string email, string codigo, CancellationToken ct = default)
    {
        _logger.LogInformation("[EMAIL DEV] Código de verificação para {Email}: {Codigo}", email, codigo);
        return Task.CompletedTask;
    }
}
