using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudySystem.Application.DTOs;
using StudySystem.Application.Services;

namespace StudySystem.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/materiais-estudo")]
public sealed class MateriaisEstudoController : ControllerBase
{
    private readonly IMateriaisLeituraAppService _app;
    public MateriaisEstudoController(IMateriaisLeituraAppService app) => _app = app;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MaterialOutput>>> Listar([FromQuery] string? q, CancellationToken ct)
        => Ok(await _app.ListarMateriaisAsync(q, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MaterialOutput>> Obter(Guid id, CancellationToken ct)
        => Ok(await _app.ObterMaterialAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<MaterialOutput>> Criar([FromBody] MaterialInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.CriarMaterialAsync(input, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<MaterialOutput>> Atualizar(Guid id, [FromBody] MaterialInput input, CancellationToken ct)
        => Ok(await _app.AtualizarMaterialAsync(id, input, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Remover(Guid id, CancellationToken ct)
    {
        await _app.RemoverMaterialAsync(id, ct);
        return NoContent();
    }
}

[ApiController]
[Authorize]
[Route("api/v1/progresso-pdfs")]
public sealed class ProgressoPdfsController : ControllerBase
{
    private readonly IMateriaisLeituraAppService _app;
    public ProgressoPdfsController(IMateriaisLeituraAppService app) => _app = app;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProgressoPdfOutput>>> Listar(CancellationToken ct)
        => Ok(await _app.ListarProgressosPdfAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProgressoPdfOutput>> Obter(Guid id, CancellationToken ct)
        => Ok(await _app.ObterProgressoPdfAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<ProgressoPdfOutput>> Criar([FromBody] ProgressoPdfInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.CriarProgressoPdfAsync(input, ct));

    [HttpPost("{id:guid}/itens")]
    public async Task<ActionResult<ProgressoPdfOutput>> AdicionarItem(Guid id, [FromBody] ItemProgressoPdfInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.AdicionarItemProgressoPdfAsync(id, input, ct));

    [HttpPut("{id:guid}/itens/{itemId:guid}")]
    public async Task<ActionResult<ProgressoPdfOutput>> AtualizarItem(Guid id, Guid itemId, [FromBody] AtualizarItemProgressoPdfInput input, CancellationToken ct)
        => Ok(await _app.AtualizarItemProgressoPdfAsync(id, itemId, input.TotalPDFs, input.Lidos, input.UltimaLeitura, ct));
}

public sealed record AtualizarItemProgressoPdfInput(int TotalPDFs, int Lidos, DateOnly? UltimaLeitura = null);

[ApiController]
[Authorize]
[Route("api/v1/analises-materias")]
public sealed class AnalisesMateriasController : ControllerBase
{
    private readonly IMateriaisLeituraAppService _app;
    public AnalisesMateriasController(IMateriaisLeituraAppService app) => _app = app;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AnaliseMateriaOutput>>> Listar(CancellationToken ct)
        => Ok(await _app.ListarAnalisesAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AnaliseMateriaOutput>> Obter(Guid id, CancellationToken ct)
        => Ok(await _app.ObterAnaliseAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<AnaliseMateriaOutput>> Criar([FromBody] AnaliseMateriaInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.CriarAnaliseAsync(input, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AnaliseMateriaOutput>> Atualizar(Guid id, [FromBody] AnaliseMateriaInput input, CancellationToken ct)
        => Ok(await _app.AtualizarAnaliseAsync(id, input, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Remover(Guid id, CancellationToken ct)
    {
        await _app.RemoverAnaliseAsync(id, ct);
        return NoContent();
    }
}
