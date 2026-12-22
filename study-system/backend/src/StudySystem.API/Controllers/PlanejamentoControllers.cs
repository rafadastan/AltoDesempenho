using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudySystem.Application.DTOs;
using StudySystem.Application.Services;

namespace StudySystem.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/planos-estudo")]
public sealed class PlanosEstudoController : ControllerBase
{
    private readonly IPlanejamentoAppService _app;
    public PlanosEstudoController(IPlanejamentoAppService app) => _app = app;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PlanoEstudoOutput>>> Listar(CancellationToken ct)
        => Ok(await _app.ListarPlanosAsync(ct));

    [HttpGet("ativo")]
    public async Task<ActionResult<PlanoEstudoOutput>> ObterAtivo(CancellationToken ct)
        => Ok(await _app.ObterPlanoAtivoAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PlanoEstudoOutput>> Obter(Guid id, CancellationToken ct)
        => Ok(await _app.ObterPlanoAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<PlanoEstudoOutput>> Criar([FromBody] PlanoEstudoInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.CriarPlanoAsync(input, ct));

    [HttpPost("{id:guid}/metas-dia")]
    public async Task<ActionResult<MetaDiaOutput>> AdicionarMetaDia(Guid id, [FromBody] MetaDiaInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.AdicionarMetaDiaAsync(id, input, ct));

    [HttpPost("{id:guid}/blocos-horario")]
    public async Task<ActionResult<BlocoHorarioOutput>> AdicionarBlocoHorario(Guid id, [FromBody] BlocoHorarioInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.AdicionarBlocoHorarioAsync(id, input, ct));

    [HttpDelete("{id:guid}/blocos-horario/{blocoId:guid}")]
    public async Task<IActionResult> RemoverBlocoHorario(Guid id, Guid blocoId, CancellationToken ct)
    {
        await _app.RemoverBlocoHorarioAsync(id, blocoId, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/blocos-foco")]
    public async Task<ActionResult<BlocoFocoOutput>> AdicionarBlocoFoco(Guid id, [FromBody] BlocoFocoInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.AdicionarBlocoFocoAsync(id, input, ct));

    [HttpPost("{id:guid}/publicar")]
    public async Task<ActionResult<PlanoEstudoOutput>> Publicar(Guid id, CancellationToken ct)
        => Ok(await _app.PublicarPlanoAsync(id, ct));

    [HttpPost("{id:guid}/desativar")]
    public async Task<IActionResult> Desativar(Guid id, CancellationToken ct)
    {
        await _app.DesativarPlanoAsync(id, ct);
        return NoContent();
    }
}

[ApiController]
[Authorize]
[Route("api/v1/estrategias-questoes")]
public sealed class EstrategiasQuestoesController : ControllerBase
{
    private readonly IPlanejamentoAppService _app;
    public EstrategiasQuestoesController(IPlanejamentoAppService app) => _app = app;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EstrategiaOutput>>> Listar(CancellationToken ct)
        => Ok(await _app.ListarEstrategiasAsync(ct));

    [HttpGet("ativa")]
    public async Task<ActionResult<EstrategiaOutput>> ObterAtiva(CancellationToken ct)
        => Ok(await _app.ObterEstrategiaAtivaAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EstrategiaOutput>> Obter(Guid id, CancellationToken ct)
        => Ok(await _app.ObterEstrategiaAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<EstrategiaOutput>> Criar([FromBody] EstrategiaInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.CriarEstrategiaAsync(input, ct));

    [HttpPost("{id:guid}/grupos")]
    public async Task<ActionResult<GrupoEstrategiaOutput>> AdicionarGrupo(Guid id, [FromBody] GrupoEstrategiaInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.AdicionarGrupoAsync(id, input, ct));

    [HttpPost("{id:guid}/itens")]
    public async Task<ActionResult<ItemEstrategiaOutput>> AdicionarItem(Guid id, [FromBody] ItemEstrategiaInput input, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _app.AdicionarItemAsync(id, input, ct));

    [HttpPost("{id:guid}/ativar")]
    public async Task<ActionResult<EstrategiaOutput>> Ativar(Guid id, CancellationToken ct)
        => Ok(await _app.AtivarEstrategiaAsync(id, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Remover(Guid id, CancellationToken ct)
    {
        await _app.RemoverEstrategiaAsync(id, ct);
        return NoContent();
    }
}
