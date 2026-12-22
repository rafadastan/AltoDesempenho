using FluentValidation;
using StudySystem.Application.Common;
using StudySystem.Application.DTOs;
using StudySystem.Application.Validators;
using StudySystem.Domain.Contexts.MateriaisLeitura;
using StudySystem.Domain.Repositories;

namespace StudySystem.Application.Services;

public interface IMateriaisLeituraAppService
{
    Task<IReadOnlyList<MaterialOutput>> ListarMateriaisAsync(string? q, CancellationToken ct = default);
    Task<MaterialOutput> ObterMaterialAsync(Guid id, CancellationToken ct = default);
    Task<MaterialOutput> CriarMaterialAsync(MaterialInput input, CancellationToken ct = default);
    Task<MaterialOutput> AtualizarMaterialAsync(Guid id, MaterialInput input, CancellationToken ct = default);
    Task RemoverMaterialAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<ProgressoPdfOutput>> ListarProgressosPdfAsync(CancellationToken ct = default);
    Task<ProgressoPdfOutput> ObterProgressoPdfAsync(Guid id, CancellationToken ct = default);
    Task<ProgressoPdfOutput> CriarProgressoPdfAsync(ProgressoPdfInput input, CancellationToken ct = default);
    Task<ProgressoPdfOutput> AdicionarItemProgressoPdfAsync(Guid progressoId, ItemProgressoPdfInput input, CancellationToken ct = default);
    Task<ProgressoPdfOutput> AtualizarItemProgressoPdfAsync(Guid progressoId, Guid itemId, int totalPDFs, int lidos, DateOnly? ultimaLeitura, CancellationToken ct = default);

    Task<IReadOnlyList<AnaliseMateriaOutput>> ListarAnalisesAsync(CancellationToken ct = default);
    Task<AnaliseMateriaOutput> ObterAnaliseAsync(Guid id, CancellationToken ct = default);
    Task<AnaliseMateriaOutput> CriarAnaliseAsync(AnaliseMateriaInput input, CancellationToken ct = default);
    Task<AnaliseMateriaOutput> AtualizarAnaliseAsync(Guid id, AnaliseMateriaInput input, CancellationToken ct = default);
    Task RemoverAnaliseAsync(Guid id, CancellationToken ct = default);
}

public sealed class MateriaisLeituraAppService : IMateriaisLeituraAppService
{
    private readonly ITenantContext _tenant;
    private readonly IMaterialEstudoRepository _materiais;
    private readonly IProgressoLeituraPDFRepository _progressos;
    private readonly IAnaliseMateriaRepository _analises;
    private readonly IUnitOfWork _uow;
    private readonly IValidator<MaterialInput> _materialValidator;
    private readonly IValidator<AnaliseMateriaInput> _analiseValidator;

    public MateriaisLeituraAppService(
        ITenantContext tenant,
        IMaterialEstudoRepository materiais,
        IProgressoLeituraPDFRepository progressos,
        IAnaliseMateriaRepository analises,
        IUnitOfWork uow,
        IValidator<MaterialInput> materialValidator,
        IValidator<AnaliseMateriaInput> analiseValidator)
    {
        _tenant = tenant;
        _materiais = materiais;
        _progressos = progressos;
        _analises = analises;
        _uow = uow;
        _materialValidator = materialValidator;
        _analiseValidator = analiseValidator;
    }

    private Guid UsuarioId => _tenant.UsuarioId ?? throw new BusinessException("NAO_AUTENTICADO", "Usuário não autenticado.");

    public async Task<IReadOnlyList<MaterialOutput>> ListarMateriaisAsync(string? q, CancellationToken ct = default)
    {
        var lista = await _materiais.ListarPorUsuarioAsync(UsuarioId, ct);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var termo = StudySystem.Domain.Services.NormalizadorTexto.Normalizar(q);
            lista = lista.Where(m =>
                StudySystem.Domain.Services.NormalizadorTexto.Normalizar(m.Titulo).Contains(termo) ||
                StudySystem.Domain.Services.NormalizadorTexto.Normalizar(m.DisciplinaTexto).Contains(termo) ||
                StudySystem.Domain.Services.NormalizadorTexto.Normalizar(m.AutorProfessor ?? string.Empty).Contains(termo) ||
                StudySystem.Domain.Services.NormalizadorTexto.Normalizar(m.Editora ?? string.Empty).Contains(termo) ||
                StudySystem.Domain.Services.NormalizadorTexto.Normalizar(m.Tipo).Contains(termo)).ToList();
        }
        return lista.Select(Mapear).ToList();
    }

    public async Task<MaterialOutput> ObterMaterialAsync(Guid id, CancellationToken ct = default)
    {
        var material = await _materiais.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Material não encontrado.");
        return Mapear(material);
    }

    public async Task<MaterialOutput> CriarMaterialAsync(MaterialInput input, CancellationToken ct = default)
    {
        await _materialValidator.ValidarAsync(input, ct);
        var material = MaterialEstudo.Criar(UsuarioId, input.Titulo, input.Tipo, input.DisciplinaTexto, input.DisciplinaId, input.AutorProfessor, input.Editora, input.Ano);
        await _materiais.AdicionarAsync(material, ct);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(material);
    }

    public async Task<MaterialOutput> AtualizarMaterialAsync(Guid id, MaterialInput input, CancellationToken ct = default)
    {
        await _materialValidator.ValidarAsync(input, ct);
        var material = await _materiais.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Material não encontrado.");
        material.Atualizar(input.Titulo, input.Tipo, input.AutorProfessor, input.Editora, input.Ano);
        _materiais.Atualizar(material);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(material);
    }

    public async Task RemoverMaterialAsync(Guid id, CancellationToken ct = default)
    {
        var material = await _materiais.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Material não encontrado.");
        _materiais.Remover(material);
        await _uow.SalvarAlteracoesAsync(ct);
    }

    public async Task<IReadOnlyList<ProgressoPdfOutput>> ListarProgressosPdfAsync(CancellationToken ct = default)
        => (await _progressos.ListarPorUsuarioAsync(UsuarioId, ct)).Select(Mapear).ToList();

    public async Task<ProgressoPdfOutput> ObterProgressoPdfAsync(Guid id, CancellationToken ct = default)
    {
        var progresso = await _progressos.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Progresso de leitura PDF não encontrado.");
        return Mapear(progresso);
    }

    public async Task<ProgressoPdfOutput> CriarProgressoPdfAsync(ProgressoPdfInput input, CancellationToken ct = default)
    {
        var progresso = ProgressoLeituraPDF.Criar(UsuarioId, input.Nome);
        await _progressos.AdicionarAsync(progresso, ct);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(progresso);
    }

    public async Task<ProgressoPdfOutput> AdicionarItemProgressoPdfAsync(Guid progressoId, ItemProgressoPdfInput input, CancellationToken ct = default)
    {
        var progresso = await _progressos.ObterPorIdAsync(progressoId, ct) ?? throw new NotFoundException("Progresso de leitura PDF não encontrado.");
        progresso.AdicionarItem(input.Ordem, input.DisciplinaTexto, input.TotalPDFs, input.Lidos, input.UltimaLeitura, input.PendentesImportado, input.DisciplinaId);
        _progressos.Atualizar(progresso);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(progresso);
    }

    public async Task<ProgressoPdfOutput> AtualizarItemProgressoPdfAsync(Guid progressoId, Guid itemId, int totalPDFs, int lidos, DateOnly? ultimaLeitura, CancellationToken ct = default)
    {
        var progresso = await _progressos.ObterPorIdAsync(progressoId, ct) ?? throw new NotFoundException("Progresso de leitura PDF não encontrado.");
        progresso.AtualizarItem(itemId, totalPDFs, lidos, ultimaLeitura);
        _progressos.Atualizar(progresso);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(progresso);
    }

    public async Task<IReadOnlyList<AnaliseMateriaOutput>> ListarAnalisesAsync(CancellationToken ct = default)
        => (await _analises.ListarPorUsuarioAsync(UsuarioId, ct)).Select(Mapear).ToList();

    public async Task<AnaliseMateriaOutput> ObterAnaliseAsync(Guid id, CancellationToken ct = default)
    {
        var analise = await _analises.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Análise de matéria não encontrada.");
        return Mapear(analise);
    }

    public async Task<AnaliseMateriaOutput> CriarAnaliseAsync(AnaliseMateriaInput input, CancellationToken ct = default)
    {
        await _analiseValidator.ValidarAsync(input, ct);
        var analise = AnaliseMateria.Criar(UsuarioId, input.TemaPDF, input.DisciplinaTexto, input.DisciplinaId, input.DataInicio, input.DataTermino, input.StatusTexto, input.UltimaRevisao, input.Observacoes);
        await _analises.AdicionarAsync(analise, ct);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(analise);
    }

    public async Task<AnaliseMateriaOutput> AtualizarAnaliseAsync(Guid id, AnaliseMateriaInput input, CancellationToken ct = default)
    {
        await _analiseValidator.ValidarAsync(input, ct);
        var analise = await _analises.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Análise de matéria não encontrada.");
        analise.Atualizar(input.DataInicio, input.DataTermino, input.StatusTexto, input.UltimaRevisao, input.Observacoes);
        _analises.Atualizar(analise);
        await _uow.SalvarAlteracoesAsync(ct);
        return Mapear(analise);
    }

    public async Task RemoverAnaliseAsync(Guid id, CancellationToken ct = default)
    {
        var analise = await _analises.ObterPorIdAsync(id, ct) ?? throw new NotFoundException("Análise de matéria não encontrada.");
        _analises.Remover(analise);
        await _uow.SalvarAlteracoesAsync(ct);
    }

    private static MaterialOutput Mapear(MaterialEstudo m)
        => new(m.Id, m.Titulo, m.Tipo, m.DisciplinaTexto, m.AutorProfessor, m.Editora, m.Ano);

    private static ProgressoPdfOutput Mapear(ProgressoLeituraPDF p)
        => new(p.Id, p.Nome, p.IndicadorTotalQueFaltamLegado, p.IndicadorPendentesReais,
            p.Itens.OrderBy(i => i.Ordem).Select(i => new ItemProgressoPdfOutput(i.Id, i.Ordem, i.DisciplinaTexto, i.TotalPDFs, i.Lidos, i.Pendentes, i.PendentesImportado, i.HaDivergenciaPendentes, i.Progresso, i.UltimaLeitura)).ToList());

    private static AnaliseMateriaOutput Mapear(AnaliseMateria a)
        => new(a.Id, a.TemaPDF, a.DisciplinaTexto, a.DataInicio, a.DataTermino, a.StatusTexto, a.UltimaRevisao, a.Observacoes);
}
