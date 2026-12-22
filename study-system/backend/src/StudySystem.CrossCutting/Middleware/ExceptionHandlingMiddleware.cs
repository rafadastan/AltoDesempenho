using System.Net.Mime;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using StudySystem.Application.Common;
using StudySystem.Domain.Common;

namespace StudySystem.CrossCutting.Middleware;

/// <summary>Converte exceções de domínio/aplicação em ProblemDetails (RFC 7807).</summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await TratarAsync(context, ex);
        }
    }

    private async Task TratarAsync(HttpContext context, Exception ex)
    {
        var (status, titulo, codigo, erros) = ex switch
        {
            ValidacaoException v => (StatusCodes.Status400BadRequest, "Erro de validação.", "VALIDACAO_INVALIDA", (object?)v.Erros),
            NotFoundException => (StatusCodes.Status404NotFound, "Recurso não encontrado.", "RECURSO_NAO_ENCONTRADO", null),
            ConflictException => (StatusCodes.Status409Conflict, "Conflito de dados.", "CONFLITO_UNICIDADE", null),
            DomainException d => (StatusCodes.Status422UnprocessableEntity, "Regra de negócio violada.", d.Codigo, null),
            BusinessException b => (StatusCodes.Status422UnprocessableEntity, "Regra de negócio violada.", b.Codigo, null),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Não autenticado.", "NAO_AUTENTICADO", null),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno do servidor.", "ERRO_INTERNO", null)
        };

        if (status >= StatusCodes.Status500InternalServerError)
            _logger.LogError(ex, "Erro não tratado em {Method} {Path}", context.Request.Method, context.Request.Path);

        context.Response.StatusCode = status;
        context.Response.ContentType = MediaTypeNames.Application.Json;

        var problem = new
        {
            type = "https://tools.ietf.org/html/rfc7807",
            title = titulo,
            status,
            detail = ex is ValidacaoException ? null : ex.Message,
            code = codigo,
            errors = erros,
            traceId = context.TraceIdentifier
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }
}
