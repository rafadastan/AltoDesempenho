using System.Security.Cryptography;
using FluentValidation;
using StudySystem.Application.Common;
using StudySystem.Application.DTOs;
using StudySystem.Application.Validators;
using StudySystem.Domain.Contexts.IdentidadeAcesso;
using StudySystem.Domain.Enums;
using StudySystem.Domain.Repositories;

namespace StudySystem.Application.Services;

public interface IAuthAppService
{
    Task<UsuarioOutput> CadastrarAsync(CadastroInput input, CancellationToken ct = default);
    Task<TokenOutput> ConfirmarEmailAsync(ConfirmarEmailInput input, CancellationToken ct = default);
    Task<TokenOutput> LoginAsync(LoginInput input, CancellationToken ct = default);
    Task<TokenOutput> RefreshAsync(RefreshInput input, CancellationToken ct = default);
    Task LogoutAsync(string refreshToken, CancellationToken ct = default);
    Task<UsuarioOutput> ObterAtualAsync(CancellationToken ct = default);
    Task BloquearAsync(Guid usuarioId, CancellationToken ct = default);
}

public sealed class AuthAppService : IAuthAppService
{
    private readonly IUsuarioRepository _usuarios;
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwt;
    private readonly IEmailSender _emailSender;
    private readonly ITenantContext _tenant;
    private readonly IValidator<CadastroInput> _cadastroValidator;
    private readonly IValidator<LoginInput> _loginValidator;
    private readonly IValidator<ConfirmarEmailInput> _confirmarValidator;

    public AuthAppService(
        IUsuarioRepository usuarios,
        IUnitOfWork uow,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwt,
        IEmailSender emailSender,
        ITenantContext tenant,
        IValidator<CadastroInput> cadastroValidator,
        IValidator<LoginInput> loginValidator,
        IValidator<ConfirmarEmailInput> confirmarValidator)
    {
        _usuarios = usuarios;
        _uow = uow;
        _passwordHasher = passwordHasher;
        _jwt = jwt;
        _emailSender = emailSender;
        _tenant = tenant;
        _cadastroValidator = cadastroValidator;
        _loginValidator = loginValidator;
        _confirmarValidator = confirmarValidator;
    }

    public async Task<UsuarioOutput> CadastrarAsync(CadastroInput input, CancellationToken ct = default)
    {
        await _cadastroValidator.ValidarAsync(input, ct);

        if (await _usuarios.ExisteUserNameAsync(input.UserName, ct))
            throw new ConflictException("UserName já cadastrado.");
        if (await _usuarios.ExisteEmailAsync(input.Email, ct))
            throw new ConflictException("E-mail já cadastrado.");

        var usuario = Usuario.CriarLocal(
            input.Nome,
            input.UserName,
            input.Email,
            _passwordHasher.Hash(input.Senha),
            input.AceiteLgpd ? DateTime.UtcNow : null);

        var codigo = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        usuario.GerarCodigoVerificacao(_jwt.CalcularHashToken(codigo), DateTime.UtcNow);

        await _usuarios.AdicionarAsync(usuario, ct);
        await _uow.SalvarAlteracoesAsync(ct);

        await _emailSender.EnviarCodigoVerificacaoAsync(usuario.Email, codigo, ct);
        return Mapear(usuario);
    }

    public async Task<TokenOutput> ConfirmarEmailAsync(ConfirmarEmailInput input, CancellationToken ct = default)
    {
        await _confirmarValidator.ValidarAsync(input, ct);

        var usuario = await _usuarios.ObterPorEmailAsync(input.Email, ct)
            ?? throw new NotFoundException("Usuário não encontrado.");

        var agora = DateTime.UtcNow;
        var valido = usuario.ValidarCodigoVerificacao(_jwt.CalcularHashToken(input.Codigo), agora);
        if (!valido)
            throw new BusinessException("CODIGO_INVALIDO", "Código de verificação inválido ou expirado.");

        var token = EmitirTokens(usuario, agora);
        _usuarios.Atualizar(usuario);
        await _uow.SalvarAlteracoesAsync(ct);
        return token;
    }

    public async Task<TokenOutput> LoginAsync(LoginInput input, CancellationToken ct = default)
    {
        await _loginValidator.ValidarAsync(input, ct);

        var usuario = input.EmailOuUserName.Contains('@')
            ? await _usuarios.ObterPorEmailAsync(input.EmailOuUserName, ct)
            : await _usuarios.ObterPorUserNameAsync(input.EmailOuUserName, ct);

        if (usuario is null)
            throw new BusinessException("CREDENCIAIS_INVALIDAS", "Credenciais inválidas.");

        if (usuario.Status == StatusUsuario.BLOQUEADO)
            throw new BusinessException("CONTA_BLOQUEADA", "Conta bloqueada.");
        if (!usuario.EmailConfirmed)
            throw new BusinessException("EMAIL_NOT_CONFIRMED", "E-mail ainda não confirmado.");
        if (string.IsNullOrEmpty(usuario.PasswordHash) || !_passwordHasher.Verificar(usuario.PasswordHash, input.Senha))
            throw new BusinessException("CREDENCIAIS_INVALIDAS", "Credenciais inválidas.");

        var token = EmitirTokens(usuario, DateTime.UtcNow);
        _usuarios.Atualizar(usuario);
        await _uow.SalvarAlteracoesAsync(ct);
        return token;
    }

    public async Task<TokenOutput> RefreshAsync(RefreshInput input, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(input.RefreshToken))
            throw new BusinessException("NAO_AUTENTICADO", "Refresh token é obrigatório.");

        var hash = _jwt.CalcularHashToken(input.RefreshToken);
        var usuario = await _usuarios.ObterPorRefreshTokenHashAsync(hash, ct)
            ?? throw new BusinessException("NAO_AUTENTICADO", "Refresh token inválido.");

        var agora = DateTime.UtcNow;
        var novoRaw = _jwt.GerarRefreshToken();
        RefreshToken novo;
        try
        {
            novo = usuario.RotacionarRefreshToken(hash, _jwt.CalcularHashToken(novoRaw), agora);
        }
        catch (Domain.Common.DomainException ex)
        {
            // Reutilização detectada: revoga família e persiste
            _usuarios.Atualizar(usuario);
            await _uow.SalvarAlteracoesAsync(ct);
            throw new BusinessException("NAO_AUTENTICADO", ex.Message);
        }

        _usuarios.Atualizar(usuario);
        await _uow.SalvarAlteracoesAsync(ct);

        var access = _jwt.GerarAccessToken(usuario.Id, usuario.UserName, usuario.Email);
        return new TokenOutput(access, novoRaw, novo.ExpiraEm, Mapear(usuario));
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return;
        var hash = _jwt.CalcularHashToken(refreshToken);
        var usuario = await _usuarios.ObterPorRefreshTokenHashAsync(hash, ct);
        if (usuario is null) return;
        usuario.RevogarRefreshToken(hash, DateTime.UtcNow);
        _usuarios.Atualizar(usuario);
        await _uow.SalvarAlteracoesAsync(ct);
    }

    public async Task<UsuarioOutput> ObterAtualAsync(CancellationToken ct = default)
    {
        var id = _tenant.UsuarioId ?? throw new BusinessException("NAO_AUTENTICADO", "Usuário não autenticado.");
        var usuario = await _usuarios.ObterPorIdAsync(id, ct)
            ?? throw new NotFoundException("Usuário não encontrado.");
        return Mapear(usuario);
    }

    public async Task BloquearAsync(Guid usuarioId, CancellationToken ct = default)
    {
        var usuario = await _usuarios.ObterPorIdAsync(usuarioId, ct)
            ?? throw new NotFoundException("Usuário não encontrado.");
        usuario.Bloquear(DateTime.UtcNow);
        _usuarios.Atualizar(usuario);
        await _uow.SalvarAlteracoesAsync(ct);
    }

    private TokenOutput EmitirTokens(Usuario usuario, DateTime agora)
    {
        var access = _jwt.GerarAccessToken(usuario.Id, usuario.UserName, usuario.Email);
        var refreshRaw = _jwt.GerarRefreshToken();
        var refresh = usuario.EmitirRefreshToken(_jwt.CalcularHashToken(refreshRaw), agora);
        return new TokenOutput(access, refreshRaw, refresh.ExpiraEm, Mapear(usuario));
    }

    private static UsuarioOutput Mapear(Usuario u)
        => new(u.Id, u.Nome, u.UserName, u.Email, u.EmailConfirmed, u.Status.ToString(), u.CreatedAt);
}
