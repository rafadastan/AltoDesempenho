using FluentValidation;
using StudySystem.Application.Common;
using StudySystem.Application.DTOs;
using StudySystem.Application.Validators;
using StudySystem.Domain.Contexts.Avaliacao;
using StudySystem.Domain.Repositories;

namespace StudySystem.Application.Services;

public interface IAvaliacaoAppService
{
    Task<IReadOnlyList<SimuladoOutput>> ListarSimuladosAsync(CancellationToken ct = default);
    Task<SimuladoOutput> ObterSimuladoAsync(Guid id, CancellationToken ct = default);
    Task<SimuladoOutput> CriarSimuladoAsync(SimuladoInput input, CancellationToken ct = default);
    Task<SimuladoOutput> AdicionarResultadoAsync(Guid simuladoId, ResultadoDisciplinaInput input, CancellationToken ct = default);
    Task RemoverSimuladoAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<ChecklistOutput>> ListarChecklistsAsync(CancellationToken ct = default);
    Task<ChecklistOutput> ObterChecklistAsync(Guid id, CancellationToken ct = default);
    Task<ChecklistOutput> CriarChecklistAsync(ChecklistInput input, CancellationToken ct = default);
    Task<ChecklistOutput> AdicionarItemChecklistAsync(Guid checklistId, ItemChecklistInput input, CancellationToken ct = default);
    Task<ChecklistOutput> AtualizarStatusItemChecklistAsync(Guid checklistId, Guid itemId, string? statusTexto, CancellationToken ct = default);
    Task RemoverChecklistAsync(Guid id, CancellationToken ct = default);
}

public sealed class AvaliacaoAppService : IAvaliacaoAppService
{
    private readonly ITenantContext _tenant;
    private readonly ISimuladoRepository _simulados;
    private readonly IChecklistRevisaoSimuladoRepository _checklists;
    private readonly IUnitOfWork _uow;
    private readonly IValidator<SimuladoInput> _simuladoValidator;
    private readonly IValidator<ResultadoDisciplinaInput> _resultadoValidator;

    public AvaliacaoAppService(
        ITenantContext tenant,
        ISimuladoRepository simulados,
        IChecklistRevisaoSimuladoRepository checklists,
        IUnitOfWork uow,
        IValidator<SimuladoInput> simuladoValidator,
        IValidator<ResultadoDisciplinaInput> resultadoValidator)
    {
        _tenant = tenant;
        _simulados = simulados;
        _checklists = checklists;
        _uow = uow;
        _simuladoValidator = simuladoValidator;
        _resultadoValidator = resultadoValidator;
    }

    private Guid UsuarioId => _tenant.UsuarioId ?? throw new BusinessException("NAO_AUTENTICADO", "Usuário não autenticado.");

    public async Task<IReadOnlyList<SimuladoOutput>> ListarSimuladosAsync(CancellationToken ct = default)
        => (await _simulados.ListarPorUsuarioAsync(UsuarioId, ct)).OrderByDescending(s => s.Data).ThenBy(s => s.Titulo).Select(Mapear).ToList();

    public async Task<SimuladoOutput> ObterSimuladoAsync(Guid id, CancellationToken ct = default)
    {
        var simulado = await _simulados.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Simulado não encontrado.");
        return Mapear(simulado);
    }

    public async Task<SimuladoOutput> CriarSimuladoAsync(SimuladoInput input, CancellationToken ct = default)
    {
        await _simuladoValidator.ValidarAsync(input, ct);
        var simulado = Simulado.Criar(UsuarioId, input.Titulo, input.Data);
        await _simulados.AdicionarAsync(simulado, ct);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(simulado);
    }

    public async Task<SimuladoOutput> AdicionarResultadoAsync(Guid simuladoId, ResultadoDisciplinaInput input, CancellationToken ct = default)
    {
        await _resultadoValidator.ValidarAsync(input, ct);
        var simulado = await _simulados.ObterPorIdAsync(simuladoId, ct) ?? throw new NotFoundException("Simulado não encontrado.");
        simulado.AdicionarResultado(input.Ordem, input.DisciplinaTexto, input.TotalQuestoes, input.Certas, input.Erradas, input.DisciplinaId, input.UsarExcecaoLimite51);
        _simulados.Atualizar(simulado);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(simulado);
    }

    public async Task RemoverSimuladoAsync(Guid id, CancellationToken ct = default)
    {
        var simulado = await _simulados.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Simulado não encontrado.");
        _simulados.Remover(simulado);
        await _uow.SalvarAlteracoesAsync(ct);
    }

    public async Task<IReadOnlyList<ChecklistOutput>> ListarChecklistsAsync(CancellationToken ct = default)
        => (await _checklists.ListarPorUsuarioAsync(UsuarioId, ct)).Select(Mapear).ToList();

    public async Task<ChecklistOutput> ObterChecklistAsync(Guid id, CancellationToken ct = default)
    {
        var checklist = await _checklists.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Checklist não encontrado.");
        return Mapear(checklist);
    }

    public async Task<ChecklistOutput> CriarChecklistAsync(ChecklistInput input, CancellationToken ct = default)
    {
        var checklist = ChecklistRevisaoSimulado.Criar(UsuarioId, input.Nome, input.Observacao ?? ChecklistRevisaoSimulado.ObservacaoPadrao);
        await _checklists.AdicionarAsync(checklist, ct);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(checklist);
    }

    public async Task<ChecklistOutput> AdicionarItemChecklistAsync(Guid checklistId, ItemChecklistInput input, CancellationToken ct = default)
    {
        var checklist = await _checklists.ObterPorIdAsync(checklistId, ct) ?? throw new NotFoundException("Checklist não encontrado.");
        checklist.AdicionarItem(input.Ordem, input.DisciplinaTexto, input.TopicoTexto, input.StatusTexto, input.Observacao, input.DisciplinaId);
        _checklists.Atualizar(checklist);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(checklist);
    }

    public async Task<ChecklistOutput> AtualizarStatusItemChecklistAsync(Guid checklistId, Guid itemId, string? statusTexto, CancellationToken ct = default)
    {
        var checklist = await _checklists.ObterPorIdAsync(checklistId, ct) ?? throw new NotFoundException("Checklist não encontrado.");
        checklist.AtualizarStatusItem(itemId, statusTexto);
        _checklists.Atualizar(checklist);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(checklist);
    }

    public async Task RemoverChecklistAsync(Guid id, CancellationToken ct = default)
    {
        var checklist = await _checklists.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Checklist não encontrado.");
        _checklists.Remover(checklist);
        await _uow.SalvarAlteracoesAsync(ct);
    }

    private static SimuladoOutput Mapear(Simulado s)
        => new(s.Id, s.Titulo, s.Data, s.TotalQuestoes, s.TotalCertas, s.TotalErradas, s.TotalEmBranco, s.RendimentoTotal, s.NivelTotal?.ToString(),
            s.Resultados.OrderBy(r => r.Ordem).Select(r => new ResultadoDisciplinaOutput(r.Id, r.Ordem, r.DisciplinaTexto, r.TotalQuestoes, r.Certas, r.Erradas, r.EmBranco, r.Rendimento, r.Nivel?.ToString())).ToList());

    private static ChecklistOutput Mapear(ChecklistRevisaoSimulado c)
        => new(c.Id, c.Nome, c.Observacao,
            c.Itens.OrderBy(i => i.Ordem).Select(i => new ItemChecklistOutput(i.Id, i.Ordem, i.DisciplinaTexto, i.TopicoTexto, i.StatusTexto, i.Observacao)).ToList());
}
