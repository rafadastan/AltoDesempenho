using FluentValidation;
using StudySystem.Application.Common;
using StudySystem.Application.DTOs;
using StudySystem.Application.Validators;
using StudySystem.Domain.Contexts.Planejamento;
using StudySystem.Domain.Enums;
using StudySystem.Domain.Repositories;

namespace StudySystem.Application.Services;

public interface IPlanejamentoAppService
{
    Task<IReadOnlyList<PlanoEstudoOutput>> ListarPlanosAsync(CancellationToken ct = default);
    Task<PlanoEstudoOutput> ObterPlanoAsync(Guid id, CancellationToken ct = default);
    Task<PlanoEstudoOutput> ObterPlanoAtivoAsync(CancellationToken ct = default);
    Task<PlanoEstudoOutput> CriarPlanoAsync(PlanoEstudoInput input, CancellationToken ct = default);
    Task<MetaDiaOutput> AdicionarMetaDiaAsync(Guid planoId, MetaDiaInput input, CancellationToken ct = default);
    Task<BlocoHorarioOutput> AdicionarBlocoHorarioAsync(Guid planoId, BlocoHorarioInput input, CancellationToken ct = default);
    Task<BlocoFocoOutput> AdicionarBlocoFocoAsync(Guid planoId, BlocoFocoInput input, CancellationToken ct = default);
    Task<PlanoEstudoOutput> PublicarPlanoAsync(Guid planoId, CancellationToken ct = default);
    Task DesativarPlanoAsync(Guid planoId, CancellationToken ct = default);
    Task RemoverBlocoHorarioAsync(Guid planoId, Guid blocoId, CancellationToken ct = default);

    Task<IReadOnlyList<EstrategiaOutput>> ListarEstrategiasAsync(CancellationToken ct = default);
    Task<EstrategiaOutput> ObterEstrategiaAsync(Guid id, CancellationToken ct = default);
    Task<EstrategiaOutput> ObterEstrategiaAtivaAsync(CancellationToken ct = default);
    Task<EstrategiaOutput> CriarEstrategiaAsync(EstrategiaInput input, CancellationToken ct = default);
    Task<GrupoEstrategiaOutput> AdicionarGrupoAsync(Guid estrategiaId, GrupoEstrategiaInput input, CancellationToken ct = default);
    Task<ItemEstrategiaOutput> AdicionarItemAsync(Guid estrategiaId, ItemEstrategiaInput input, CancellationToken ct = default);
    Task<EstrategiaOutput> AtivarEstrategiaAsync(Guid estrategiaId, CancellationToken ct = default);
    Task RemoverEstrategiaAsync(Guid estrategiaId, CancellationToken ct = default);
}

public sealed class PlanejamentoAppService : IPlanejamentoAppService
{
    private readonly ITenantContext _tenant;
    private readonly IPlanoEstudoSemanalRepository _planos;
    private readonly IEstrategiaQuestoesRepository _estrategias;
    private readonly IUnitOfWork _uow;
    private readonly IValidator<PlanoEstudoInput> _planoValidator;

    public PlanejamentoAppService(
        ITenantContext tenant,
        IPlanoEstudoSemanalRepository planos,
        IEstrategiaQuestoesRepository estrategias,
        IUnitOfWork uow,
        IValidator<PlanoEstudoInput> planoValidator)
    {
        _tenant = tenant;
        _planos = planos;
        _estrategias = estrategias;
        _uow = uow;
        _planoValidator = planoValidator;
    }

    private Guid UsuarioId => _tenant.UsuarioId ?? throw new BusinessException("NAO_AUTENTICADO", "Usuário não autenticado.");

    public async Task<IReadOnlyList<PlanoEstudoOutput>> ListarPlanosAsync(CancellationToken ct = default)
        => (await _planos.ListarPorUsuarioAsync(UsuarioId, ct)).Select(Mapear).ToList();

    public async Task<PlanoEstudoOutput> ObterPlanoAsync(Guid id, CancellationToken ct = default)
    {
        var plano = await _planos.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Plano de estudo não encontrado.");
        return Mapear(plano);
    }

    public async Task<PlanoEstudoOutput> ObterPlanoAtivoAsync(CancellationToken ct = default)
    {
        var plano = await _planos.ObterAtivoAsync(UsuarioId, ct) ?? throw new NotFoundException("Nenhum plano de estudo ativo.");
        return Mapear(plano);
    }

    public async Task<PlanoEstudoOutput> CriarPlanoAsync(PlanoEstudoInput input, CancellationToken ct = default)
    {
        await _planoValidator.ValidarAsync(input, ct);
        var plano = PlanoEstudoSemanal.Criar(UsuarioId, input.Nome, input.MetaSemanalSegundos);
        await _planos.AdicionarAsync(plano, ct);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(plano);
    }

    public async Task<MetaDiaOutput> AdicionarMetaDiaAsync(Guid planoId, MetaDiaInput input, CancellationToken ct = default)
    {
        var plano = await _planos.ObterPorIdAsync(planoId, ct) ?? throw new NotFoundException("Plano de estudo não encontrado.");
        plano.AdicionarMetaDia(input.DiaSemana, input.MetaSegundos);
        _planos.Atualizar(plano);
        await _uow.SalvarAlteracoesAsync(ct);
        var meta = plano.MetasDias.First(m => m.DiaSemana == input.DiaSemana);
        return new MetaDiaOutput(meta.DiaSemana, meta.MetaSegundos);
    }

    public async Task<BlocoHorarioOutput> AdicionarBlocoHorarioAsync(Guid planoId, BlocoHorarioInput input, CancellationToken ct = default)
    {
        var plano = await _planos.ObterPorIdAsync(planoId, ct) ?? throw new NotFoundException("Plano de estudo não encontrado.");
        if (!Enum.TryParse<TipoAtividade>(input.TipoAtividade, true, out var tipo))
            throw new BusinessException("TIPO_ATIVIDADE_INVALIDO", "Tipo de atividade inválido.");

        var bloco = plano.AdicionarBlocoHorario(input.DiaSemana, input.HoraInicio, input.HoraFim, tipo, input.Descricao, input.DisciplinaId);
        _planos.Atualizar(plano);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(bloco);
    }

    public async Task<BlocoFocoOutput> AdicionarBlocoFocoAsync(Guid planoId, BlocoFocoInput input, CancellationToken ct = default)
    {
        var plano = await _planos.ObterPorIdAsync(planoId, ct) ?? throw new NotFoundException("Plano de estudo não encontrado.");
        if (!Enum.TryParse<OrigemBlocoFoco>(input.Origem, true, out var origem))
            throw new BusinessException("ORIGEM_BLOCO_INVALIDA", "Origem do bloco de foco inválida.");

        var bloco = plano.AdicionarBlocoFoco(origem, input.Ordem, input.DisciplinaTexto, input.Carga, input.QuantidadeBlocos, input.DuracaoBlocoMinutos, input.DisciplinaId);
        _planos.Atualizar(plano);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(bloco);
    }

    public async Task<PlanoEstudoOutput> PublicarPlanoAsync(Guid planoId, CancellationToken ct = default)
    {
        var plano = await _planos.ObterPorIdAsync(planoId, ct) ?? throw new NotFoundException("Plano de estudo não encontrado.");
        var ativo = await _planos.ObterAtivoAsync(UsuarioId, ct);
        if (ativo is not null && ativo.Id != plano.Id) ativo.Desativar();
        plano.Publicar();
        _planos.Atualizar(plano);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(plano);
    }

    public async Task DesativarPlanoAsync(Guid planoId, CancellationToken ct = default)
    {
        var plano = await _planos.ObterPorIdAsync(planoId, ct) ?? throw new NotFoundException("Plano de estudo não encontrado.");
        plano.Desativar();
        _planos.Atualizar(plano);
        await _uow.SalvarAlteracoesAsync(ct);
    }

    public async Task RemoverBlocoHorarioAsync(Guid planoId, Guid blocoId, CancellationToken ct = default)
    {
        var plano = await _planos.ObterPorIdAsync(planoId, ct) ?? throw new NotFoundException("Plano de estudo não encontrado.");
        var bloco = plano.BlocosHorario.FirstOrDefault(b => b.Id == blocoId) ?? throw new NotFoundException("Bloco de horário não encontrado.");
        plano.BlocosHorario.Remove(bloco);
        plano.RecalcularCargaGrade();
        _planos.Atualizar(plano);
        await _uow.SalvarAlteracoesAsync(ct);
    }

    public async Task<IReadOnlyList<EstrategiaOutput>> ListarEstrategiasAsync(CancellationToken ct = default)
        => (await _estrategias.ListarPorUsuarioAsync(UsuarioId, ct)).Select(Mapear).ToList();

    public async Task<EstrategiaOutput> ObterEstrategiaAsync(Guid id, CancellationToken ct = default)
    {
        var estrategia = await _estrategias.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Estratégia não encontrada.");
        return Mapear(estrategia);
    }

    public async Task<EstrategiaOutput> ObterEstrategiaAtivaAsync(CancellationToken ct = default)
    {
        var estrategia = await _estrategias.ObterAtivaAsync(UsuarioId, ct) ?? throw new NotFoundException("Nenhuma estratégia ativa.");
        return Mapear(estrategia);
    }

    public async Task<EstrategiaOutput> CriarEstrategiaAsync(EstrategiaInput input, CancellationToken ct = default)
    {
        var estrategia = EstrategiaQuestoes.Criar(UsuarioId, input.Nome, input.Versao);
        await _estrategias.AdicionarAsync(estrategia, ct);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(estrategia);
    }

    public async Task<GrupoEstrategiaOutput> AdicionarGrupoAsync(Guid estrategiaId, GrupoEstrategiaInput input, CancellationToken ct = default)
    {
        var estrategia = await _estrategias.ObterPorIdAsync(estrategiaId, ct) ?? throw new NotFoundException("Estratégia não encontrada.");
        var grupo = estrategia.AdicionarGrupo(input.Numero, input.Nome, input.TotalQuestoes);
        _estrategias.Atualizar(estrategia);
        await _uow.SalvarAlteracoesAsync(ct);
        return new GrupoEstrategiaOutput(grupo.Id, grupo.Numero, grupo.Nome, grupo.TotalQuestoes);
    }

    public async Task<ItemEstrategiaOutput> AdicionarItemAsync(Guid estrategiaId, ItemEstrategiaInput input, CancellationToken ct = default)
    {
        var estrategia = await _estrategias.ObterPorIdAsync(estrategiaId, ct) ?? throw new NotFoundException("Estratégia não encontrada.");
        Dificuldade? dificuldade = null;
        if (!string.IsNullOrWhiteSpace(input.Dificuldade))
        {
            if (!Enum.TryParse<Dificuldade>(input.Dificuldade, true, out var d))
                throw new BusinessException("DIFICULDADE_INVALIDA", "Dificuldade deve ser I, II ou III.");
            dificuldade = d;
        }

        var item = estrategia.AdicionarItem(input.DisciplinaTexto, input.OrdemGlobal, input.QuantidadeQuestoes, input.DisciplinaId, dificuldade, input.NoCiclo, input.OrdemCiclo, input.GrupoId);
        _estrategias.Atualizar(estrategia);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(item);
    }

    public async Task<EstrategiaOutput> AtivarEstrategiaAsync(Guid estrategiaId, CancellationToken ct = default)
    {
        var estrategia = await _estrategias.ObterPorIdAsync(estrategiaId, ct) ?? throw new NotFoundException("Estratégia não encontrada.");
        var ativa = await _estrategias.ObterAtivaAsync(UsuarioId, ct);
        if (ativa is not null && ativa.Id != estrategia.Id) ativa.Desativar();
        estrategia.Ativar();
        _estrategias.Atualizar(estrategia);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(estrategia);
    }

    public async Task RemoverEstrategiaAsync(Guid estrategiaId, CancellationToken ct = default)
    {
        var estrategia = await _estrategias.ObterPorIdAsync(estrategiaId, ct) ?? throw new NotFoundException("Estratégia não encontrada.");
        if (estrategia.Ativa) throw new ConflictException("Não é possível excluir uma estratégia ativa.");
        _estrategias.Remover(estrategia);
        await _uow.SalvarAlteracoesAsync(ct);
    }

    private static PlanoEstudoOutput Mapear(PlanoEstudoSemanal p)
        => new(p.Id, p.Nome, p.MetaSemanalSegundos, p.MetaSemanalSnapshotSegundos, p.MetasDiariasInformadas,
            p.CargaGradeSegundos, p.DivergenciaMetaCarga, p.Ativo, p.Historico,
            p.MetasDias.OrderBy(m => m.DiaSemana).Select(m => new MetaDiaOutput(m.DiaSemana, m.MetaSegundos)).ToList(),
            p.BlocosHorario.OrderBy(b => b.DiaSemana).ThenBy(b => b.Ordem).Select(Mapear).ToList(),
            p.BlocosFoco.OrderBy(b => b.Ordem).Select(Mapear).ToList());

    private static BlocoHorarioOutput Mapear(PlanoBlocoHorario b)
        => new(b.Id, b.DiaSemana, b.HoraInicio, b.HoraFim, b.TipoAtividade.ToString(), b.DisciplinaId, b.Descricao, b.Ordem);

    private static BlocoFocoOutput Mapear(PlanoBlocoFoco b)
        => new(b.Id, b.Origem.ToString(), b.Ordem, b.DisciplinaTexto, b.Carga, b.QuantidadeBlocos, b.DuracaoBlocoMinutos);

    private static EstrategiaOutput Mapear(EstrategiaQuestoes e)
        => new(e.Id, e.Nome, e.Versao, e.Ativa, e.TotalQuestoes,
            e.Grupos.OrderBy(g => g.Numero).Select(g => new GrupoEstrategiaOutput(g.Id, g.Numero, g.Nome, g.TotalQuestoes)).ToList(),
            e.Itens.OrderBy(i => i.OrdemGlobal).Select(Mapear).ToList());

    private static ItemEstrategiaOutput Mapear(ItemEstrategia i)
        => new(i.Id, i.GrupoId, i.DisciplinaTexto, i.OrdemGlobal, i.QuantidadeQuestoes, i.Dificuldade?.ToString(), i.NoCiclo, i.OrdemCiclo);
}
