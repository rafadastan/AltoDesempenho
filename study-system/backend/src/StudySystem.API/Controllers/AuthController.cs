using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudySystem.Application.DTOs;
using StudySystem.Application.Services;

namespace StudySystem.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthAppService _auth;
    public AuthController(IAuthAppService auth) => _auth = auth;

    [HttpPost("cadastro")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(UsuarioOutput), StatusCodes.Status201Created)]
    public async Task<IActionResult> Cadastrar([FromBody] CadastroInput input, CancellationToken ct)
    {
        var usuario = await _auth.CadastrarAsync(input, ct);
        return StatusCode(StatusCodes.Status201Created, usuario);
    }

    [HttpPost("confirmar-email")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenOutput), StatusCodes.Status200OK)]
    public async Task<ActionResult<TokenOutput>> ConfirmarEmail([FromBody] ConfirmarEmailInput input, CancellationToken ct)
        => Ok(await _auth.ConfirmarEmailAsync(input, ct));

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenOutput), StatusCodes.Status200OK)]
    public async Task<ActionResult<TokenOutput>> Login([FromBody] LoginInput input, CancellationToken ct)
        => Ok(await _auth.LoginAsync(input, ct));

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenOutput), StatusCodes.Status200OK)]
    public async Task<ActionResult<TokenOutput>> Refresh([FromBody] RefreshInput input, CancellationToken ct)
        => Ok(await _auth.RefreshAsync(input, ct));

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout([FromBody] RefreshInput input, CancellationToken ct)
    {
        await _auth.LogoutAsync(input.RefreshToken, ct);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UsuarioOutput), StatusCodes.Status200OK)]
    public async Task<ActionResult<UsuarioOutput>> Me(CancellationToken ct)
        => Ok(await _auth.ObterAtualAsync(ct));

    [HttpPost("{id:guid}/bloquear")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Bloquear(Guid id, CancellationToken ct)
    {
        await _auth.BloquearAsync(id, ct);
        return NoContent();
    }
}
