using System.Text.RegularExpressions;
using StudySystem.Domain.Common;
using StudySystem.Domain.Enums;
using StudySystem.Domain.Events;

namespace StudySystem.Domain.Contexts.IdentidadeAcesso;

/// <summary>
/// Aggregate Root: Usuario (PD-028 - SaaS multitenant).
/// Fonte do tenant (UsuarioId) publicado para os demais bounded contexts.
/// </summary>
public sealed class Usuario : AggregateRoot
{
    private static readonly Regex UserNameRegex = new(@"^[A-Za-z0-9._-]{3,60}$", RegexOptions.Compiled);
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public Guid Id { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public string UserName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public bool EmailConfirmed { get; private set; }
    public string? PasswordHash { get; private set; }
    public StatusUsuario Status { get; private set; } = StatusUsuario.PENDENTE;
    public DateTime? ConsentimentoLgpdEm { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public List<CodigoVerificacaoEmail> CodigosVerificacao { get; private set; } = new();
    public List<RefreshToken> RefreshTokens { get; private set; } = new();
    public List<VinculoLoginExterno> LoginsExternos { get; private set; } = new();

    private Usuario() { }

    /// <summary>Cadastro local: cria PENDENTE e EmailConfirmed = false (PD-028).</summary>
    public static Usuario CriarLocal(string nome, string userName, string email, string passwordHash, DateTime? consentimentoLgpdEm)
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = ValidarNome(nome),
            UserName = ValidarUserName(userName),
            Email = ValidarEmail(email),
            PasswordHash = ValidarPasswordHash(passwordHash),
            EmailConfirmed = false,
            Status = StatusUsuario.PENDENTE,
            ConsentimentoLgpdEm = consentimentoLgpdEm,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        usuario.RegistrarEvento(new UsuarioRegistrado(usuario.Id, usuario.Email));
        return usuario;
    }

    /// <summary>Login social: nasce ATIVO com email confirmado; password_hash nulo.</summary>
    public static Usuario CriarSocial(string nome, string email, ProvedorLoginExterno provedor, string provedorUserId, string? emailProvedor, DateTime? consentimentoLgpdEm)
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = ValidarNome(nome),
            UserName = GerarUserNameSocial(email),
            Email = ValidarEmail(email),
            PasswordHash = null,
            EmailConfirmed = true,
            Status = StatusUsuario.ATIVO,
            ConsentimentoLgpdEm = consentimentoLgpdEm,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        usuario.VincularLoginExterno(provedor, provedorUserId, emailProvedor);
        usuario.RegistrarEvento(new UsuarioRegistrado(usuario.Id, usuario.Email));
        return usuario;
    }

    public void AtualizarDados(string nome, string userName, string email)
    {
        Nome = ValidarNome(nome);
        UserName = ValidarUserName(userName);
        Email = ValidarEmail(email);
        UpdatedAt = DateTime.UtcNow;
    }

    public void DefinirSenha(string passwordHash)
    {
        PasswordHash = ValidarPasswordHash(passwordHash);
        UpdatedAt = DateTime.UtcNow;
    }

    // ----- OTP de 6 dígitos (15 min, 5 tentativas, uso único, cooldown 60s) -----

    public CodigoVerificacaoEmail GerarCodigoVerificacao(string codigoHash, DateTime agora)
    {
        if (string.IsNullOrWhiteSpace(codigoHash))
            throw new DomainException("CODIGO_INVALIDO", "Hash do código é obrigatório.");

        var ultimo = CodigosVerificacao.OrderByDescending(c => c.CriadoEm).FirstOrDefault();
        if (ultimo is not null && (agora - ultimo.CriadoEm).TotalSeconds < 60)
            throw new DomainException("COOLDOWN_OTP", "Aguarde 60 segundos para reenviar o código.");

        foreach (var codigo in CodigosVerificacao.Where(c => c.UsadoEm is null))
            codigo.Invalidar(agora);

        var novo = new CodigoVerificacaoEmail(Guid.NewGuid(), Id, codigoHash, agora.AddMinutes(15), agora);
        CodigosVerificacao.Add(novo);
        UpdatedAt = agora;
        return novo;
    }

    public bool ValidarCodigoVerificacao(string codigoHash, DateTime agora)
    {
        var codigo = CodigosVerificacao
            .Where(c => c.UsadoEm is null && c.InvalidadoEm is null)
            .OrderByDescending(c => c.CriadoEm)
            .FirstOrDefault();

        if (codigo is null) return false;

        if (!codigo.Valido(agora)) return false;

        if (!string.Equals(codigo.CodigoHash, codigoHash, StringComparison.Ordinal))
        {
            codigo.RegistrarTentativa();
            if (codigo.Tentativas >= CodigoVerificacaoEmail.MaxTentativas)
                codigo.Invalidar(agora);
            return false;
        }

        codigo.MarcarUsado(agora);
        EmailConfirmed = true;
        if (Status == StatusUsuario.PENDENTE) Status = StatusUsuario.ATIVO;
        UpdatedAt = agora;
        RegistrarEvento(new EmailConfirmado(Id, Email));
        return true;
    }

    // ----- Bloqueio / status -----

    public void Bloquear(DateTime agora)
    {
        Status = StatusUsuario.BLOQUEADO;
        UpdatedAt = agora;
        RevogarTodosRefreshTokens(agora);
        RegistrarEvento(new ContaBloqueada(Id));
    }

    public void Desbloquear()
    {
        if (Status == StatusUsuario.BLOQUEADO) Status = StatusUsuario.ATIVO;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool PodeAutenticarLocal() => Status == StatusUsuario.ATIVO && EmailConfirmed && !string.IsNullOrEmpty(PasswordHash);
    public bool PodeAutenticarSocial() => Status == StatusUsuario.ATIVO;

    // ----- Refresh token rotativo (uso único) -----

    public RefreshToken EmitirRefreshToken(string tokenHash, DateTime agora)
    {
        if (Status == StatusUsuario.BLOQUEADO)
            throw new DomainException("CONTA_BLOQUEADA", "Conta bloqueada não pode emitir tokens.");

        var token = new RefreshToken(Guid.NewGuid(), Id, tokenHash, agora.AddDays(30), agora);
        RefreshTokens.Add(token);
        return token;
    }

    /// <summary>
    /// Rotaciona um refresh token. Reutilização de token já rotacionado/revogado revoga toda a família.
    /// </summary>
    public RefreshToken RotacionarRefreshToken(string tokenHash, string novoTokenHash, DateTime agora)
    {
        var atual = RefreshTokens.FirstOrDefault(t => t.TokenHash == tokenHash);
        if (atual is null)
            throw new DomainException("NAO_AUTENTICADO", "Refresh token inválido.");

        if (atual.RevogadoEm is not null || atual.SubstituidoPorId is not null)
        {
            RevogarTodosRefreshTokens(agora);
            throw new DomainException("NAO_AUTENTICADO", "Reutilização de refresh token detectada. Sessões revogadas.");
        }

        if (atual.ExpiraEm <= agora)
            throw new DomainException("NAO_AUTENTICADO", "Refresh token expirado.");

        var novo = new RefreshToken(Guid.NewGuid(), Id, novoTokenHash, agora.AddDays(30), agora);
        atual.Revogar(agora, novo.Id);
        RefreshTokens.Add(novo);
        RegistrarEvento(new RefreshTokenRotacionado(Id));
        return novo;
    }

    public void RevogarRefreshToken(string tokenHash, DateTime agora)
    {
        var token = RefreshTokens.FirstOrDefault(t => t.TokenHash == tokenHash && t.RevogadoEm is null);
        token?.Revogar(agora, null);
    }

    public void RevogarTodosRefreshTokens(DateTime agora)
    {
        foreach (var token in RefreshTokens.Where(t => t.RevogadoEm is null))
            token.Revogar(agora, null);
    }

    // ----- Login externo -----

    public void VincularLoginExterno(ProvedorLoginExterno provedor, string provedorUserId, string? emailProvedor)
    {
        if (string.IsNullOrWhiteSpace(provedorUserId))
            throw new DomainException("LOGIN_EXTERNO_INVALIDO", "Identificador do provedor é obrigatório.");

        if (LoginsExternos.Any(l => l.Provedor == provedor))
            throw new DomainException("LOGIN_EXTERNO_DUPLICADO", "Já existe vínculo com este provedor.");

        LoginsExternos.Add(new VinculoLoginExterno(Guid.NewGuid(), Id, provedor, provedorUserId, emailProvedor, DateTime.UtcNow));
        UpdatedAt = DateTime.UtcNow;
    }

    // ----- Validações -----

    private static string ValidarNome(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome) || nome.Trim().Length > 120)
            throw new DomainException("NOME_INVALIDO", "Nome é obrigatório e deve ter até 120 caracteres.");
        return nome.Trim();
    }

    private static string ValidarUserName(string userName)
    {
        var valor = userName?.Trim() ?? string.Empty;
        if (!UserNameRegex.IsMatch(valor))
            throw new DomainException("USERNAME_INVALIDO", "UserName deve ter 3 a 60 caracteres (letras, números, ponto, hífen ou underscore).");
        return valor;
    }

    private static string ValidarEmail(string email)
    {
        var valor = email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (valor.Length > 180 || !EmailRegex.IsMatch(valor))
            throw new DomainException("EMAIL_INVALIDO", "E-mail inválido.");
        return valor;
    }

    private static string ValidarPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("SENHA_INVALIDA", "Hash de senha é obrigatório.");
        return passwordHash;
    }

    private static string GerarUserNameSocial(string email)
    {
        var prefixo = (email ?? string.Empty).Split('@')[0];
        var limpo = Regex.Replace(prefixo, @"[^A-Za-z0-9._-]", string.Empty);
        if (limpo.Length < 3) limpo = "user" + limpo;
        return limpo.Length > 60 ? limpo[..60] : limpo;
    }

    protected override bool Equals(Entity other) => other is Usuario u && u.Id == Id;
}

/// <summary>Entidade filha: código OTP de verificação de e-mail.</summary>
public sealed class CodigoVerificacaoEmail : Entity
{
    public const int MaxTentativas = 5;

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string CodigoHash { get; private set; } = string.Empty;
    public DateTime ExpiraEm { get; private set; }
    public int Tentativas { get; private set; }
    public DateTime? UsadoEm { get; private set; }
    public DateTime? InvalidadoEm { get; private set; }
    public DateTime CriadoEm { get; private set; }

    private CodigoVerificacaoEmail() { }

    internal CodigoVerificacaoEmail(Guid id, Guid usuarioId, string codigoHash, DateTime expiraEm, DateTime criadoEm)
    {
        if (expiraEm <= criadoEm) throw new DomainException("CODIGO_INVALIDO", "Expiração deve ser posterior à criação.");
        Id = id;
        UsuarioId = usuarioId;
        CodigoHash = codigoHash;
        ExpiraEm = expiraEm;
        CriadoEm = criadoEm;
    }

    public bool Valido(DateTime agora) => UsadoEm is null && InvalidadoEm is null && ExpiraEm > agora && Tentativas < MaxTentativas;

    public void RegistrarTentativa() => Tentativas = Math.Min(MaxTentativas, Tentativas + 1);
    public void MarcarUsado(DateTime agora) => UsadoEm = agora;
    public void Invalidar(DateTime agora) => InvalidadoEm = agora;

    protected override bool Equals(Entity other) => other is CodigoVerificacaoEmail c && c.Id == Id;
}

/// <summary>Entidade filha: refresh token opaco (armazenado como hash SHA-256).</summary>
public sealed class RefreshToken : Entity
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTime ExpiraEm { get; private set; }
    public DateTime? RevogadoEm { get; private set; }
    public Guid? SubstituidoPorId { get; private set; }
    public DateTime CriadoEm { get; private set; }

    private RefreshToken() { }

    internal RefreshToken(Guid id, Guid usuarioId, string tokenHash, DateTime expiraEm, DateTime criadoEm)
    {
        if (string.IsNullOrWhiteSpace(tokenHash)) throw new DomainException("TOKEN_INVALIDO", "Hash do refresh token é obrigatório.");
        Id = id;
        UsuarioId = usuarioId;
        TokenHash = tokenHash;
        ExpiraEm = expiraEm;
        CriadoEm = criadoEm;
    }

    public bool Ativo(DateTime agora) => RevogadoEm is null && SubstituidoPorId is null && ExpiraEm > agora;

    public void Revogar(DateTime agora, Guid? substituidoPorId)
    {
        RevogadoEm = agora;
        SubstituidoPorId = substituidoPorId;
    }

    protected override bool Equals(Entity other) => other is RefreshToken t && t.Id == Id;
}

/// <summary>Entidade filha: vínculo de login social (GOOGLE/APPLE).</summary>
public sealed class VinculoLoginExterno : Entity
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public ProvedorLoginExterno Provedor { get; private set; }
    public string ProvedorUserId { get; private set; } = string.Empty;
    public string? EmailProvedor { get; private set; }
    public DateTime CriadoEm { get; private set; }

    private VinculoLoginExterno() { }

    internal VinculoLoginExterno(Guid id, Guid usuarioId, ProvedorLoginExterno provedor, string provedorUserId, string? emailProvedor, DateTime criadoEm)
    {
        Id = id;
        UsuarioId = usuarioId;
        Provedor = provedor;
        ProvedorUserId = provedorUserId;
        EmailProvedor = emailProvedor;
        CriadoEm = criadoEm;
    }

    protected override bool Equals(Entity other) => other is VinculoLoginExterno v && v.Id == Id;
}
