using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudySystem.Application.DTOs;
using StudySystem.Application.Services;

namespace StudySystem.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/controle-horas")]
public sealed class ControleHorasController : ControllerBase
{
    private readonly IAcompanhamentoAppService _app;
    public ControleHorasController(IAcompanhamentoAppService app) => _app = app;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RegistroHorasOutput>>> Listar(CancellationToken ct)
        => Ok(await _app.ListarRegistrosHorasAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RegistroHorasOutput>> Obter(Guid id, CancellationToken ct)
        => Ok(await _app.ObterRegistroHorasAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<RegistroHorasOutput>> Criar([FromBody] RegistroHorasInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.CriarRegistroHorasAsync(input, ct));

    [HttpPut("{id:guid}/dias")]
    public async Task<ActionResult<RegistroHorasOutput>> DefinirDia(Guid id, [FromBody] DiaHorasInput input, CancellationToken ct)
        => Ok(await _app.DefinirDiaHorasAsync(id, input, ct));

    [HttpPost("{id:guid}/salvar")]
    public async Task<ActionResult<RegistroHorasOutput>> Salvar(Guid id, CancellationToken ct)
        => Ok(await _app.SalvarRegistroHorasAsync(id, ct));
}

[ApiController]
[Authorize]
[Route("api/v1/desempenhos-topico")]
public sealed class DesempenhosTopicoController : ControllerBase
{
    private readonly IAcompanhamentoAppService _app;
    public DesempenhosTopicoController(IAcompanhamentoAppService app) => _app = app;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DesempenhoTopicoOutput>>> Listar([FromQuery] Guid? disciplinaId, CancellationToken ct)
        => Ok(await _app.ListarDesempenhosAsync(disciplinaId, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DesempenhoTopicoOutput>> Obter(Guid id, CancellationToken ct)
        => Ok(await _app.ObterDesempenhoAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<DesempenhoTopicoOutput>> Criar([FromBody] DesempenhoTopicoInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.CriarDesempenhoAsync(input, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<DesempenhoTopicoOutput>> Atualizar(Guid id, [FromBody] DesempenhoTopicoInput input, CancellationToken ct)
        => Ok(await _app.AtualizarDesempenhoAsync(id, input, ct));

    [HttpPut("{id:guid}/revisoes/{numero:int}")]
    public async Task<ActionResult<DesempenhoTopicoOutput>> MarcarRevisao(Guid id, int numero, [FromBody] MarcarRevisaoInput input, CancellationToken ct)
        => Ok(await _app.MarcarRevisaoAsync(id, (short)numero, input.Concluida, input.Data, ct));
}

public sealed record MarcarRevisaoInput(bool Concluida, DateOnly? Data = null);

[ApiController]
[Authorize]
[Route("api/v1/registros-aula")]
public sealed class RegistrosAulaController : ControllerBase
{
    private readonly IAcompanhamentoAppService _app;
    public RegistrosAulaController(IAcompanhamentoAppService app) => _app = app;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RegistroAulaOutput>>> Listar(CancellationToken ct)
        => Ok(await _app.ListarRegistrosAulaAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RegistroAulaOutput>> Obter(Guid id, CancellationToken ct)
        => Ok(await _app.ObterRegistroAulaAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<RegistroAulaOutput>> Criar([FromBody] RegistroAulaInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.CriarRegistroAulaAsync(input, ct));

    [HttpPut("{id:guid}/videoaula")]
    public async Task<ActionResult<RegistroAulaOutput>> AtualizarVideoAula(Guid id, [FromBody] VideoAulaInput input, CancellationToken ct)
        => Ok(await _app.AtualizarVideoAulaAsync(id, input.VideoAulaSegundos, ct));

    [HttpPut("{id:guid}/questoes")]
    public async Task<ActionResult<RegistroAulaOutput>> DefinirQuestoes(Guid id, [FromBody] QuestoesAulaInput input, CancellationToken ct)
        => Ok(await _app.DefinirQuestoesAsync(id, input.Questoes, input.PontosLiquidos, ct));

    [HttpPut("{id:guid}/horas")]
    public async Task<ActionResult<RegistroAulaOutput>> DefinirHoras(Guid id, [FromBody] HorasAulaInput input, CancellationToken ct)
        => Ok(await _app.DefinirHorasAsync(id, input.HorasLiquidas, input.HorasEstudadas, ct));
}

public sealed record VideoAulaInput(int VideoAulaSegundos);
public sealed record QuestoesAulaInput(int? Questoes, decimal? PontosLiquidos = null);
public sealed record HorasAulaInput(decimal? HorasLiquidas = null, decimal? HorasEstudadas = null);
