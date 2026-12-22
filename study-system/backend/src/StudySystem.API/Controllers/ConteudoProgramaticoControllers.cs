using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudySystem.Application.DTOs;
using StudySystem.Application.Services;

namespace StudySystem.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/disciplinas")]
public sealed class DisciplinasController : ControllerBase
{
    private readonly IConteudoProgramaticoAppService _app;
    public DisciplinasController(IConteudoProgramaticoAppService app) => _app = app;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DisciplinaOutput>>> Listar(CancellationToken ct)
        => Ok(await _app.ListarDisciplinasAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DisciplinaOutput>> Obter(Guid id, CancellationToken ct)
        => Ok(await _app.ObterDisciplinaAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<DisciplinaOutput>> Criar([FromBody] DisciplinaInput input, CancellationToken ct)
    {
        var criada = await _app.CriarDisciplinaAsync(input, ct);
        return CreatedAtAction(nameof(Obter), new { id = criada.Id }, criada);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<DisciplinaOutput>> Atualizar(Guid id, [FromBody] DisciplinaInput input, CancellationToken ct)
        => Ok(await _app.AtualizarDisciplinaAsync(id, input, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Desativar(Guid id, CancellationToken ct)
    {
        await _app.DesativarDisciplinaAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/aliases")]
    public async Task<ActionResult<AliasOutput>> AdicionarAlias(Guid id, [FromBody] AliasInput input, CancellationToken ct)
    {
        var alias = await _app.AdicionarAliasAsync(id, input.Alias, ct);
        return StatusCode(StatusCodes.Status201Created, alias);
    }
}

public sealed record AliasInput(string Alias);

[ApiController]
[Authorize]
[Route("api/v1/topicos")]
public sealed class TopicosController : ControllerBase
{
    private readonly IConteudoProgramaticoAppService _app;
    public TopicosController(IConteudoProgramaticoAppService app) => _app = app;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TopicoOutput>>> Listar([FromQuery] Guid? disciplinaId, CancellationToken ct)
        => Ok(await _app.ListarTopicosAsync(disciplinaId, ct));

    [HttpPost]
    public async Task<ActionResult<TopicoOutput>> Criar([FromBody] TopicoInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.CriarTopicoAsync(input, ct));

    [HttpPut("{id:guid}/nome")]
    public async Task<ActionResult<TopicoOutput>> Renomear(Guid id, [FromBody] RenomearTopicoInput input, CancellationToken ct)
        => Ok(await _app.RenomearTopicoAsync(id, input.Nome, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Desativar(Guid id, CancellationToken ct)
    {
        await _app.DesativarTopicoAsync(id, ct);
        return NoContent();
    }
}

public sealed record RenomearTopicoInput(string Nome);

[ApiController]
[Authorize]
[Route("api/v1/raio-x-pf/snapshots")]
public sealed class RaioXController : ControllerBase
{
    private readonly IConteudoProgramaticoAppService _app;
    public RaioXController(IConteudoProgramaticoAppService app) => _app = app;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SnapshotRaioXOutput>>> Listar(CancellationToken ct)
        => Ok(await _app.ListarSnapshotsAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SnapshotRaioXOutput>> Obter(Guid id, CancellationToken ct)
        => Ok(await _app.ObterSnapshotAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<SnapshotRaioXOutput>> Criar([FromBody] CriarSnapshotInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.CriarSnapshotAsync(input.Snapshot, input.Itens, ct));

    [HttpPost("{id:guid}/itens")]
    public async Task<ActionResult<ItemRaioXOutput>> AdicionarItem(Guid id, [FromBody] ItemRaioXInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.AdicionarItemSnapshotAsync(id, input, ct));

    [HttpPost("{id:guid}/recalcular")]
    public async Task<ActionResult<SnapshotRaioXOutput>> Recalcular(Guid id, CancellationToken ct)
        => Ok(await _app.RecalcularSnapshotAsync(id, ct));
}

public sealed record CriarSnapshotInput(SnapshotRaioXInput Snapshot, IReadOnlyList<ItemRaioXInput>? Itens = null);

[ApiController]
[Authorize]
[Route("api/v1/aliases-pendentes")]
public sealed class AliasesPendentesController : ControllerBase
{
    private readonly IConteudoProgramaticoAppService _app;
    public AliasesPendentesController(IConteudoProgramaticoAppService app) => _app = app;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AliasPendenteOutput>>> Listar(CancellationToken ct)
        => Ok(await _app.ListarAliasesPendentesAsync(ct));

    [HttpPost("{id:guid}/confirmar")]
    public async Task<IActionResult> Confirmar(Guid id, [FromBody] ConfirmarAliasInput input, CancellationToken ct)
    {
        await _app.ConfirmarAliasPendenteAsync(id, input.DisciplinaId, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/ignorar")]
    public async Task<IActionResult> Ignorar(Guid id, CancellationToken ct)
    {
        await _app.IgnorarAliasPendenteAsync(id, ct);
        return NoContent();
    }
}

public sealed record ConfirmarAliasInput(Guid DisciplinaId);
