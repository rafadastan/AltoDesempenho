namespace StudySystem.Application.Common;

/// <summary>Contexto do usuário autenticado (tenant obtido exclusivamente da claim sub do JWT - PD-028).</summary>
public interface ITenantContext
{
    Guid? UsuarioId { get; }
    string? UserName { get; }
    bool Autenticado { get; }
}

public interface IJwtTokenService
{
    string GerarAccessToken(Guid usuarioId, string userName, string email);
    string GerarRefreshToken();
    string CalcularHashToken(string token);
}

public interface IPasswordHasher
{
    string Hash(string senha);
    bool Verificar(string hash, string senha);
}

/// <summary>Porta de envio de e-mail transacional (OTP). Implementação de desenvolvimento registra em log.</summary>
public interface IEmailSender
{
    Task EnviarCodigoVerificacaoAsync(string email, string codigo, CancellationToken ct = default);
}

/// <summary>Exceção para recurso inexistente ou pertencente a outro tenant (404, nunca 403 - PD-028).</summary>
public class NotFoundException : Exception
{
    public NotFoundException(string mensagem) : base(mensagem) { }
}

/// <summary>Exceção para conflito de unicidade/estado (409).</summary>
public class ConflictException : Exception
{
    public ConflictException(string mensagem) : base(mensagem) { }
}

/// <summary>Exceção para regra de negócio violada (422/400).</summary>
public class BusinessException : Exception
{
    public string Codigo { get; }
    public BusinessException(string codigo, string mensagem) : base(mensagem) { Codigo = codigo; }
}

/// <summary>Exceção para validação de entrada (400).</summary>
public class ValidacaoException : Exception
{
    public IReadOnlyDictionary<string, string[]> Erros { get; }
    public ValidacaoException(IReadOnlyDictionary<string, string[]> erros) : base("Erro de validação.")
    {
        Erros = erros;
    }
}

public sealed record PagedResult<T>(IReadOnlyList<T> Itens, int Pagina, int TamanhoPagina, int Total);
