using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudySystem.Application.DTOs;
using StudySystem.Application.Services;

namespace StudySystem.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/simulados")]
public sealed class SimuladosController : ControllerBase
{
    private readonly IAvaliacaoAppService _app;
    public SimuladosController(IAvaliacaoAppService app) => _app = app;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SimuladoOutput>>> Listar(CancellationToken ct)
        => Ok(await _app.ListarSimuladosAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SimuladoOutput>> Obter(Guid id, CancellationToken ct)
        => Ok(await _app.ObterSimuladoAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<SimuladoOutput>> Criar([FromBody] SimuladoInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.CriarSimuladoAsync(input, ct));

    [HttpPost("{id:guid}/resultados")]
    public async Task<ActionResult<SimuladoOutput>> AdicionarResultado(Guid id, [FromBody] ResultadoDisciplinaInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.AdicionarResultadoAsync(id, input, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Remover(Guid id, CancellationToken ct)
    {
        await _app.RemoverSimuladoAsync(id, ct);
        return NoContent();
    }
}

[ApiController]
[Authorize]
[Route("api/v1/checklists-revisao-simulado")]
public sealed class ChecklistsRevisaoSimuladoController : ControllerBase
{
    private readonly IAvaliacaoAppService _app;
    public ChecklistsRevisaoSimuladoController(IAvaliacaoAppService app) => _app = app;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ChecklistOutput>>> Listar(CancellationToken ct)
        => Ok(await _app.ListarChecklistsAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ChecklistOutput>> Obter(Guid id, CancellationToken ct)
        => Ok(await _app.ObterChecklistAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<ChecklistOutput>> Criar([FromBody] ChecklistInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.CriarChecklistAsync(input, ct));

    [HttpPost("{id:guid}/itens")]
    public async Task<ActionResult<ChecklistOutput>> AdicionarItem(Guid id, [FromBody] ItemChecklistInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.AdicionarItemChecklistAsync(id, input, ct));

    [HttpPut("{id:guid}/itens/{itemId:guid}/status")]
    public async Task<ActionResult<ChecklistOutput>> AtualizarStatusItem(Guid id, Guid itemId, [FromBody] StatusItemChecklistInput input, CancellationToken ct)
        => Ok(await _app.AtualizarStatusItemChecklistAsync(id, itemId, input.StatusTexto, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Remover(Guid id, CancellationToken ct)
    {
        await _app.RemoverChecklistAsync(id, ct);
        return NoContent();
    }
}

public sealed record StatusItemChecklistInput(string? StatusTexto);
