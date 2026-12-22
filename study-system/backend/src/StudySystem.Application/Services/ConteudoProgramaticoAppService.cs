using FluentValidation;
using StudySystem.Application.Common;
using StudySystem.Application.DTOs;
using StudySystem.Application.Validators;
using StudySystem.Domain.Contexts.ConteudoProgramatico;
using StudySystem.Domain.Repositories;
using StudySystem.Domain.Services;

namespace StudySystem.Application.Services;

public interface IConteudoProgramaticoAppService
{
    Task<IReadOnlyList<DisciplinaOutput>> ListarDisciplinasAsync(CancellationToken ct = default);
    Task<DisciplinaOutput> ObterDisciplinaAsync(Guid id, CancellationToken ct = default);
    Task<DisciplinaOutput> CriarDisciplinaAsync(DisciplinaInput input, CancellationToken ct = default);
    Task<DisciplinaOutput> AtualizarDisciplinaAsync(Guid id, DisciplinaInput input, CancellationToken ct = default);
    Task DesativarDisciplinaAsync(Guid id, CancellationToken ct = default);
    Task<AliasOutput> AdicionarAliasAsync(Guid disciplinaId, string alias, CancellationToken ct = default);
    Task<IReadOnlyList<TopicoOutput>> ListarTopicosAsync(Guid? disciplinaId, CancellationToken ct = default);
    Task<TopicoOutput> CriarTopicoAsync(TopicoInput input, CancellationToken ct = default);
    Task<TopicoOutput> RenomearTopicoAsync(Guid id, string nome, CancellationToken ct = default);
    Task DesativarTopicoAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<SnapshotRaioXOutput>> ListarSnapshotsAsync(CancellationToken ct = default);
    Task<SnapshotRaioXOutput> ObterSnapshotAsync(Guid id, CancellationToken ct = default);
    Task<SnapshotRaioXOutput> CriarSnapshotAsync(SnapshotRaioXInput input, IReadOnlyList<ItemRaioXInput>? itens = null, CancellationToken ct = default);
    Task<ItemRaioXOutput> AdicionarItemSnapshotAsync(Guid snapshotId, ItemRaioXInput input, CancellationToken ct = default);
    Task<SnapshotRaioXOutput> RecalcularSnapshotAsync(Guid snapshotId, CancellationToken ct = default);
    Task<IReadOnlyList<AliasPendenteOutput>> ListarAliasesPendentesAsync(CancellationToken ct = default);
    Task ConfirmarAliasPendenteAsync(Guid id, Guid disciplinaId, CancellationToken ct = default);
    Task IgnorarAliasPendenteAsync(Guid id, CancellationToken ct = default);
}

public sealed class ConteudoProgramaticoAppService : IConteudoProgramaticoAppService
{
    private readonly ITenantContext _tenant;
    private readonly IDisciplinaRepository _disciplinas;
    private readonly ITopicoProgramaticoRepository _topicos;
    private readonly ISnapshotRaioXRepository _snapshots;
    private readonly IAliasPendenteRepository _aliasesPendentes;
    private readonly IUnitOfWork _uow;
    private readonly IValidator<DisciplinaInput> _disciplinaValidator;
    private readonly IValidator<TopicoInput> _topicoValidator;

    public ConteudoProgramaticoAppService(
        ITenantContext tenant,
        IDisciplinaRepository disciplinas,
        ITopicoProgramaticoRepository topicos,
        ISnapshotRaioXRepository snapshots,
        IAliasPendenteRepository aliasesPendentes,
        IUnitOfWork uow,
        IValidator<DisciplinaInput> disciplinaValidator,
        IValidator<TopicoInput> topicoValidator)
    {
        _tenant = tenant;
        _disciplinas = disciplinas;
        _topicos = topicos;
        _snapshots = snapshots;
        _aliasesPendentes = aliasesPendentes;
        _uow = uow;
        _disciplinaValidator = disciplinaValidator;
        _topicoValidator = topicoValidator;
    }

    private Guid UsuarioId => _tenant.UsuarioId ?? throw new BusinessException("NAO_AUTENTICADO", "Usuário não autenticado.");

    public async Task<IReadOnlyList<DisciplinaOutput>> ListarDisciplinasAsync(CancellationToken ct = default)
        => (await _disciplinas.ListarAtivasAsync(UsuarioId, ct)).Select(Mapear).ToList();

    public async Task<DisciplinaOutput> ObterDisciplinaAsync(Guid id, CancellationToken ct = default)
    {
        var disciplina = await _disciplinas.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Disciplina não encontrada.");
        return Mapear(disciplina);
    }

    public async Task<DisciplinaOutput> CriarDisciplinaAsync(DisciplinaInput input, CancellationToken ct = default)
    {
        await _disciplinaValidator.ValidarAsync(input, ct);
        var usuarioId = UsuarioId;

        var normalizado = NormalizadorTexto.Normalizar(input.Nome);
        if (await _disciplinas.ObterPorNomeNormalizadoAsync(usuarioId, normalizado, ct) is not null)
            throw new ConflictException("Já existe uma disciplina com este nome.");

        var disciplina = Disciplina.Criar(usuarioId, input.Nome, input.Sigla, input.OrdemEstrategia);
        await _disciplinas.AdicionarAsync(disciplina, ct);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(disciplina);
    }

    public async Task<DisciplinaOutput> AtualizarDisciplinaAsync(Guid id, DisciplinaInput input, CancellationToken ct = default)
    {
        await _disciplinaValidator.ValidarAsync(input, ct);
        var disciplina = await _disciplinas.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Disciplina não encontrada.");

        var normalizado = NormalizadorTexto.Normalizar(input.Nome);
        var existente = await _disciplinas.ObterPorNomeNormalizadoAsync(UsuarioId, normalizado, ct);
        if (existente is not null && existente.Id != id)
            throw new ConflictException("Já existe uma disciplina com este nome.");

        disciplina.AtualizarNome(input.Nome);
        disciplina.DefinirSigla(input.Sigla);
        disciplina.DefinirOrdemEstrategia(input.OrdemEstrategia);
        _disciplinas.Atualizar(disciplina);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(disciplina);
    }

    public async Task DesativarDisciplinaAsync(Guid id, CancellationToken ct = default)
    {
        var disciplina = await _disciplinas.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Disciplina não encontrada.");
        disciplina.Desativar();
        _disciplinas.Atualizar(disciplina);
        await _uow.SalvarAlteracoesAsync(ct);
    }

    public async Task<AliasOutput> AdicionarAliasAsync(Guid disciplinaId, string alias, CancellationToken ct = default)
    {
        var disciplina = await _disciplinas.ObterPorIdAsync(disciplinaId, ct) ?? throw new NotFoundException("Disciplina não encontrada.");
        var novo = disciplina.AdicionarAlias(alias, "MANUAL");
        _disciplinas.Atualizar(disciplina);
        await _uow.SalvarAlteracoesAsync(ct);
        return new AliasOutput(novo.Id, novo.Alias, novo.Origem, novo.ConfirmadoPorUsuario);
    }

    public async Task<IReadOnlyList<TopicoOutput>> ListarTopicosAsync(Guid? disciplinaId, CancellationToken ct = default)
    {
        if (disciplinaId.HasValue)
            return (await _topicos.ListarPorDisciplinaAsync(UsuarioId, disciplinaId.Value, ct)).Select(Mapear).ToList();
        return (await _topicos.ListarAsync(ct)).Select(Mapear).ToList();
    }

    public async Task<TopicoOutput> CriarTopicoAsync(TopicoInput input, CancellationToken ct = default)
    {
        await _topicoValidator.ValidarAsync(input, ct);
        var topico = TopicoProgramatico.Criar(UsuarioId, input.DisciplinaId, input.Nome, input.Ordem);
        await _topicos.AdicionarAsync(topico, ct);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(topico);
    }

    public async Task<TopicoOutput> RenomearTopicoAsync(Guid id, string nome, CancellationToken ct = default)
    {
        var topico = await _topicos.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Tópico não encontrado.");
        topico.Renomear(nome);
        _topicos.Atualizar(topico);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(topico);
    }

    public async Task DesativarTopicoAsync(Guid id, CancellationToken ct = default)
    {
        var topico = await _topicos.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Tópico não encontrado.");
        topico.Desativar();
        _topicos.Atualizar(topico);
        await _uow.SalvarAlteracoesAsync(ct);
    }

    public async Task<IReadOnlyList<SnapshotRaioXOutput>> ListarSnapshotsAsync(CancellationToken ct = default)
        => (await _snapshots.ListarPorUsuarioAsync(UsuarioId, ct)).Select(Mapear).ToList();

    public async Task<SnapshotRaioXOutput> ObterSnapshotAsync(Guid id, CancellationToken ct = default)
    {
        var snapshot = await _snapshots.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Snapshot Raio X não encontrado.");
        return Mapear(snapshot);
    }

    public async Task<SnapshotRaioXOutput> CriarSnapshotAsync(SnapshotRaioXInput input, IReadOnlyList<ItemRaioXInput>? itens = null, CancellationToken ct = default)
    {
        var snapshot = SnapshotRaioX.Criar(UsuarioId, input.Nome, input.Descricao, input.Origem, input.DataReferencia);
        if (itens is not null)
        {
            foreach (var item in itens)
                snapshot.AdicionarItem(item.DisciplinaTexto, item.Ordem, item.TopicoTexto, quantidade: item.Quantidade,
                    percentual: item.Percentual, percentualAcumulado: item.PercentualAcumulado,
                    revisaoTexto: item.RevisaoTexto, revisaoData: item.RevisaoData);
            snapshot.RecalcularPercentuais();
        }
        await _snapshots.AdicionarAsync(snapshot, ct);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(snapshot);
    }

    public async Task<ItemRaioXOutput> AdicionarItemSnapshotAsync(Guid snapshotId, ItemRaioXInput input, CancellationToken ct = default)
    {
        var snapshot = await _snapshots.ObterPorIdAsync(snapshotId, ct) ?? throw new NotFoundException("Snapshot Raio X não encontrado.");
        var item = snapshot.AdicionarItem(input.DisciplinaTexto, input.Ordem, input.TopicoTexto, quantidade: input.Quantidade,
            percentual: input.Percentual, percentualAcumulado: input.PercentualAcumulado,
            revisaoTexto: input.RevisaoTexto, revisaoData: input.RevisaoData);
        _snapshots.Atualizar(snapshot);
        await _uow.SalvarAlteracoesAsync(ct);
        return new ItemRaioXOutput(item.Id, item.DisciplinaTexto, item.Ordem, item.TopicoTexto, item.Quantidade, item.Percentual, item.PercentualAcumulado, item.RevisaoTexto, item.RevisaoData);
    }

    public async Task<SnapshotRaioXOutput> RecalcularSnapshotAsync(Guid snapshotId, CancellationToken ct = default)
    {
        var snapshot = await _snapshots.ObterPorIdAsync(snapshotId, ct) ?? throw new NotFoundException("Snapshot Raio X não encontrado.");
        snapshot.RecalcularPercentuais();
        _snapshots.Atualizar(snapshot);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(snapshot);
    }

    public async Task<IReadOnlyList<AliasPendenteOutput>> ListarAliasesPendentesAsync(CancellationToken ct = default)
        => (await _aliasesPendentes.ListarPendentesAsync(UsuarioId, ct))
            .Select(a => new AliasPendenteOutput(a.Id, a.AbaOrigem, a.CelulaOrigem, a.TextoOriginal, a.TextoNormalizado, a.Status.ToString(), a.DisciplinaSugeridaId))
            .ToList();

    public async Task ConfirmarAliasPendenteAsync(Guid id, Guid disciplinaId, CancellationToken ct = default)
    {
        var pendente = await _aliasesPendentes.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Alias pendente não encontrado.");
        var disciplina = await _disciplinas.ObterPorIdAsync(disciplinaId, ct) ?? throw new NotFoundException("Disciplina não encontrada.");
        disciplina.AdicionarAlias(pendente.TextoOriginal, "REVISAO_ALIAS");
        pendente.Confirmar(disciplinaId, DateTime.UtcNow);
        _disciplinas.Atualizar(disciplina);
        _aliasesPendentes.Atualizar(pendente);
        await _uow.SalvarAlteracoesAsync(ct);
    }

    public async Task IgnorarAliasPendenteAsync(Guid id, CancellationToken ct = default)
    {
        var pendente = await _aliasesPendentes.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Alias pendente não encontrado.");
        pendente.Ignorar(DateTime.UtcNow);
        _aliasesPendentes.Atualizar(pendente);
        await _uow.SalvarAlteracoesAsync(ct);
    }

    private static DisciplinaOutput Mapear(Disciplina d)
        => new(d.Id, d.Nome, d.NomeNormalizado, d.Sigla, d.OrdemEstrategia, d.Ativo,
            d.Aliases.Select(a => new AliasOutput(a.Id, a.Alias, a.Origem, a.ConfirmadoPorUsuario)).ToList());

    private static TopicoOutput Mapear(TopicoProgramatico t)
        => new(t.Id, t.DisciplinaId, t.Nome, t.NomeNormalizado, t.Ordem, t.Ativo);

    private static SnapshotRaioXOutput Mapear(SnapshotRaioX s)
        => new(s.Id, s.Nome, s.Descricao, s.Origem, s.DataReferencia,
            s.Itens.OrderBy(i => i.Ordem).Select(i => new ItemRaioXOutput(i.Id, i.DisciplinaTexto, i.Ordem, i.TopicoTexto, i.Quantidade, i.Percentual, i.PercentualAcumulado, i.RevisaoTexto, i.RevisaoData)).ToList());
}
