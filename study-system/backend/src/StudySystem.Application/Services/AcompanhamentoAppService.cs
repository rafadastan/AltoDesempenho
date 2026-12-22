using FluentValidation;
using StudySystem.Application.Common;
using StudySystem.Application.DTOs;
using StudySystem.Application.Validators;
using StudySystem.Domain.Contexts.Acompanhamento;
using StudySystem.Domain.Repositories;

namespace StudySystem.Application.Services;

public interface IAcompanhamentoAppService
{
    Task<IReadOnlyList<RegistroHorasOutput>> ListarRegistrosHorasAsync(CancellationToken ct = default);
    Task<RegistroHorasOutput> ObterRegistroHorasAsync(Guid id, CancellationToken ct = default);
    Task<RegistroHorasOutput> CriarRegistroHorasAsync(RegistroHorasInput input, CancellationToken ct = default);
    Task<RegistroHorasOutput> DefinirDiaHorasAsync(Guid registroId, DiaHorasInput input, CancellationToken ct = default);
    Task<RegistroHorasOutput> SalvarRegistroHorasAsync(Guid registroId, CancellationToken ct = default);

    Task<IReadOnlyList<DesempenhoTopicoOutput>> ListarDesempenhosAsync(Guid? disciplinaId, CancellationToken ct = default);
    Task<DesempenhoTopicoOutput> ObterDesempenhoAsync(Guid id, CancellationToken ct = default);
    Task<DesempenhoTopicoOutput> CriarDesempenhoAsync(DesempenhoTopicoInput input, CancellationToken ct = default);
    Task<DesempenhoTopicoOutput> AtualizarDesempenhoAsync(Guid id, DesempenhoTopicoInput input, CancellationToken ct = default);
    Task<DesempenhoTopicoOutput> MarcarRevisaoAsync(Guid desempenhoId, short numero, bool concluida, DateOnly? data, CancellationToken ct = default);

    Task<IReadOnlyList<RegistroAulaOutput>> ListarRegistrosAulaAsync(CancellationToken ct = default);
    Task<RegistroAulaOutput> ObterRegistroAulaAsync(Guid id, CancellationToken ct = default);
    Task<RegistroAulaOutput> CriarRegistroAulaAsync(RegistroAulaInput input, CancellationToken ct = default);
    Task<RegistroAulaOutput> AtualizarVideoAulaAsync(Guid id, int videoAulaSegundos, CancellationToken ct = default);
    Task<RegistroAulaOutput> DefinirQuestoesAsync(Guid id, int? questoes, decimal? pontosLiquidos, CancellationToken ct = default);
    Task<RegistroAulaOutput> DefinirHorasAsync(Guid id, decimal? horasLiquidas, decimal? horasEstudadas, CancellationToken ct = default);
}

public sealed class AcompanhamentoAppService : IAcompanhamentoAppService
{
    private readonly ITenantContext _tenant;
    private readonly IRegistroHorasSemanalRepository _horas;
    private readonly IDesempenhoTopicoRepository _desempenhos;
    private readonly IRegistroAulaRepository _aulas;
    private readonly IUnitOfWork _uow;
    private readonly IValidator<RegistroAulaInput> _aulaValidator;

    public AcompanhamentoAppService(
        ITenantContext tenant,
        IRegistroHorasSemanalRepository horas,
        IDesempenhoTopicoRepository desempenhos,
        IRegistroAulaRepository aulas,
        IUnitOfWork uow,
        IValidator<RegistroAulaInput> aulaValidator)
    {
        _tenant = tenant;
        _horas = horas;
        _desempenhos = desempenhos;
        _aulas = aulas;
        _uow = uow;
        _aulaValidator = aulaValidator;
    }

    private Guid UsuarioId => _tenant.UsuarioId ?? throw new BusinessException("NAO_AUTENTICADO", "Usuário não autenticado.");

    public async Task<IReadOnlyList<RegistroHorasOutput>> ListarRegistrosHorasAsync(CancellationToken ct = default)
        => (await _horas.ListarPorUsuarioAsync(UsuarioId, ct)).OrderByDescending(r => r.Ano).ThenBy(r => r.PeriodoSemana).Select(Mapear).ToList();

    public async Task<RegistroHorasOutput> ObterRegistroHorasAsync(Guid id, CancellationToken ct = default)
    {
        var registro = await _horas.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Registro de horas não encontrado.");
        return Mapear(registro);
    }

    public async Task<RegistroHorasOutput> CriarRegistroHorasAsync(RegistroHorasInput input, CancellationToken ct = default)
    {
        var registro = RegistroHorasSemanal.Criar(UsuarioId, input.PeriodoSemana, input.Ano, input.MetaSemanalSnapshotSegundos);
        await _horas.AdicionarAsync(registro, ct);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(registro);
    }

    public async Task<RegistroHorasOutput> DefinirDiaHorasAsync(Guid registroId, DiaHorasInput input, CancellationToken ct = default)
    {
        var registro = await _horas.ObterPorIdAsync(registroId, ct) ?? throw new NotFoundException("Registro de horas não encontrado.");
        registro.DefinirDia(input.DiaSemana, input.DuracaoSegundos);
        _horas.Atualizar(registro);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(registro);
    }

    public async Task<RegistroHorasOutput> SalvarRegistroHorasAsync(Guid registroId, CancellationToken ct = default)
    {
        var registro = await _horas.ObterPorIdAsync(registroId, ct) ?? throw new NotFoundException("Registro de horas não encontrado.");
        registro.Salvar();
        _horas.Atualizar(registro);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(registro);
    }

    public async Task<IReadOnlyList<DesempenhoTopicoOutput>> ListarDesempenhosAsync(Guid? disciplinaId, CancellationToken ct = default)
    {
        if (disciplinaId.HasValue)
            return (await _desempenhos.ListarPorDisciplinaAsync(UsuarioId, disciplinaId.Value, ct)).Select(Mapear).ToList();
        return (await _desempenhos.ListarAsync(ct)).Select(Mapear).ToList();
    }

    public async Task<DesempenhoTopicoOutput> ObterDesempenhoAsync(Guid id, CancellationToken ct = default)
    {
        var desempenho = await _desempenhos.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Desempenho de tópico não encontrado.");
        return Mapear(desempenho);
    }

    public async Task<DesempenhoTopicoOutput> CriarDesempenhoAsync(DesempenhoTopicoInput input, CancellationToken ct = default)
    {
        var desempenho = DesempenhoTopico.Criar(UsuarioId, input.TopicoId, input.DisciplinaId, input.TotalQuestoes, input.Certas, input.Erradas, input.Brancas, input.StatusTexto);
        await _desempenhos.AdicionarAsync(desempenho, ct);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(desempenho);
    }

    public async Task<DesempenhoTopicoOutput> AtualizarDesempenhoAsync(Guid id, DesempenhoTopicoInput input, CancellationToken ct = default)
    {
        var desempenho = await _desempenhos.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Desempenho de tópico não encontrado.");
        desempenho.AtualizarContagens(input.TotalQuestoes, input.Certas, input.Erradas, input.Brancas);
        desempenho.DefinirStatus(input.StatusTexto);
        _desempenhos.Atualizar(desempenho);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(desempenho);
    }

    public async Task<DesempenhoTopicoOutput> MarcarRevisaoAsync(Guid desempenhoId, short numero, bool concluida, DateOnly? data, CancellationToken ct = default)
    {
        var desempenho = await _desempenhos.ObterPorIdAsync(desempenhoId, ct) ?? throw new NotFoundException("Desempenho de tópico não encontrado.");
        desempenho.MarcarRevisao(numero, concluida, data);
        _desempenhos.Atualizar(desempenho);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(desempenho);
    }

    public async Task<IReadOnlyList<RegistroAulaOutput>> ListarRegistrosAulaAsync(CancellationToken ct = default)
        => (await _aulas.ListarPorUsuarioAsync(UsuarioId, ct)).OrderByDescending(a => a.Data).Select(Mapear).ToList();

    public async Task<RegistroAulaOutput> ObterRegistroAulaAsync(Guid id, CancellationToken ct = default)
    {
        var aula = await _aulas.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Registro de aula não encontrado.");
        return Mapear(aula);
    }

    public async Task<RegistroAulaOutput> CriarRegistroAulaAsync(RegistroAulaInput input, CancellationToken ct = default)
    {
        await _aulaValidator.ValidarAsync(input, ct);
        var aula = RegistroAula.Criar(UsuarioId, input.Data, input.VideoAulaSegundos, input.DiaOriginal, input.TotalAulaSegundos);
        await _aulas.AdicionarAsync(aula, ct);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(aula);
    }

    public async Task<RegistroAulaOutput> AtualizarVideoAulaAsync(Guid id, int videoAulaSegundos, CancellationToken ct = default)
    {
        var aula = await _aulas.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Registro de aula não encontrado.");
        aula.AtualizarVideoAula(videoAulaSegundos);
        _aulas.Atualizar(aula);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(aula);
    }

    public async Task<RegistroAulaOutput> DefinirQuestoesAsync(Guid id, int? questoes, decimal? pontosLiquidos, CancellationToken ct = default)
    {
        var aula = await _aulas.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Registro de aula não encontrado.");
        aula.DefinirQuestoes(questoes, pontosLiquidos);
        _aulas.Atualizar(aula);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(aula);
    }

    public async Task<RegistroAulaOutput> DefinirHorasAsync(Guid id, decimal? horasLiquidas, decimal? horasEstudadas, CancellationToken ct = default)
    {
        var aula = await _aulas.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Registro de aula não encontrado.");
        aula.DefinirHoras(horasLiquidas, horasEstudadas);
        _aulas.Atualizar(aula);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(aula);
    }

    private static RegistroHorasOutput Mapear(RegistroHorasSemanal r)
        => new(r.Id, r.PeriodoSemana, r.Ano, r.MetaSemanalSnapshotSegundos, r.HorasCumpridasSegundos, r.PercentualCumprimento, r.AlertaMeta,
            r.Dias.OrderBy(d => d.DiaSemana).Select(d => new DiaHorasOutput(d.DiaSemana, d.DuracaoSegundos)).ToList());

    private static DesempenhoTopicoOutput Mapear(DesempenhoTopico d)
        => new(d.Id, d.TopicoId, d.DisciplinaId, d.StatusTexto, d.TotalQuestoes, d.Certas, d.Erradas, d.Brancas, d.Rendimento, d.AlertaRendimentoBaixo,
            d.Revisoes.OrderBy(r => r.Numero).Select(r => new RevisaoOutput(r.Numero, r.Concluida, r.Data)).ToList());

    private static RegistroAulaOutput Mapear(RegistroAula a)
        => new(a.Id, a.Data, a.DiaOriginal, a.VideoAulaSegundos, a.TotalAulaSegundos, a.Concluido, a.RepoAulaSegundos, a.Questoes, a.PontosLiquidos, a.HorasLiquidas, a.HorasEstudadas);
}
