using StudySystem.Domain.Common;
using StudySystem.Domain.Events;
using StudySystem.Domain.ValueObjects;

namespace StudySystem.Domain.Contexts.MateriaisLeitura;

/// <summary>Aggregate Root: MaterialEstudo (RN-ME-01; PD-020).</summary>
public sealed class MaterialEstudo : AggregateRoot
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public Guid? DisciplinaId { get; private set; }
    public string DisciplinaTexto { get; private set; } = string.Empty;
    public string Tipo { get; private set; } = string.Empty;
    public string Titulo { get; private set; } = string.Empty;
    public string? AutorProfessor { get; private set; }
    public string? Editora { get; private set; }
    public short? Ano { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    private MaterialEstudo() { }

    public static MaterialEstudo Criar(Guid usuarioId, string titulo, string tipo, string? disciplinaTexto = null, Guid? disciplinaId = null, string? autorProfessor = null, string? editora = null, short? ano = null)
    {
        if (usuarioId == Guid.Empty) throw new DomainException("TENANT_OBRIGATORIO", "UsuarioId é obrigatório.");
        if (string.IsNullOrWhiteSpace(titulo)) throw new DomainException("TITULO_OBRIGATORIO", "Título do material é obrigatório.");
        if (string.IsNullOrWhiteSpace(tipo)) throw new DomainException("TIPO_OBRIGATORIO", "Tipo do material é obrigatório.");
        if (ano is < 1900 or > 2100) throw new DomainException("ANO_INVALIDO", "Ano do material é implausível.");

        var material = new MaterialEstudo
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            DisciplinaId = disciplinaId,
            DisciplinaTexto = disciplinaTexto?.Trim() ?? string.Empty,
            Tipo = tipo.Trim(),
            Titulo = titulo.Trim(),
            AutorProfessor = autorProfessor,
            Editora = editora,
            Ano = ano,
            CriadoEm = DateTime.UtcNow,
            AtualizadoEm = DateTime.UtcNow
        };
        material.RegistrarEvento(new MaterialCadastrado(material.Id, usuarioId));
        return material;
    }

    public void Atualizar(string titulo, string tipo, string? autorProfessor, string? editora, short? ano)
    {
        if (string.IsNullOrWhiteSpace(titulo)) throw new DomainException("TITULO_OBRIGATORIO", "Título do material é obrigatório.");
        if (string.IsNullOrWhiteSpace(tipo)) throw new DomainException("TIPO_OBRIGATORIO", "Tipo do material é obrigatório.");
        if (ano is < 1900 or > 2100) throw new DomainException("ANO_INVALIDO", "Ano do material é implausível.");
        Titulo = titulo.Trim();
        Tipo = tipo.Trim();
        AutorProfessor = autorProfessor;
        Editora = editora;
        Ano = ano;
        AtualizadoEm = DateTime.UtcNow;
    }

    protected override bool Equals(Entity other) => other is MaterialEstudo m && m.Id == Id;
}

/// <summary>
/// Aggregate Root: ProgressoLeituraPDF (RN-RP-01..03; PD-017/PD-018).
/// Expõe dois indicadores: KPI legado "Total que faltam" (1 - média dos progressos)
/// e indicador principal "Pendentes reais" (Σ pendentes ÷ Σ total).
/// </summary>
public sealed class ProgressoLeituraPDF : AggregateRoot
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public Guid? OrigemImportacaoId { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    public List<ItemProgressoPDF> Itens { get; private set; } = new();

    private ProgressoLeituraPDF() { }

    public static ProgressoLeituraPDF Criar(Guid usuarioId, string nome, Guid? origemImportacaoId = null)
    {
        if (usuarioId == Guid.Empty) throw new DomainException("TENANT_OBRIGATORIO", "UsuarioId é obrigatório.");
        if (string.IsNullOrWhiteSpace(nome)) throw new DomainException("NOME_OBRIGATORIO", "Nome do progresso é obrigatório.");

        return new ProgressoLeituraPDF
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Nome = nome.Trim(),
            OrigemImportacaoId = origemImportacaoId,
            CriadoEm = DateTime.UtcNow,
            AtualizadoEm = DateTime.UtcNow
        };
    }

    public ItemProgressoPDF AdicionarItem(int ordem, string disciplinaTexto, int totalPDFs, int lidos, DateOnly? ultimaLeitura = null, int? pendentesImportado = null, Guid? disciplinaId = null)
    {
        if (ordem <= 0) throw new DomainException("ORDEM_INVALIDA", "Ordem deve ser maior que zero.");
        if (string.IsNullOrWhiteSpace(disciplinaTexto)) throw new DomainException("DISCIPLINA_TEXTO_OBRIGATORIO", "Texto da disciplina é obrigatório.");
        if (totalPDFs < 0) throw new DomainException("TOTAL_PDFS_INVALIDO", "Total de PDFs não pode ser negativo.");
        if (lidos < 0 || lidos > totalPDFs) throw new DomainException("LIDOS_INVALIDO", "Lidos deve estar entre 0 e o total de PDFs.");
        if (pendentesImportado is < 0) throw new DomainException("PENDENTES_INVALIDO", "Pendentes importado não pode ser negativo.");

        var item = new ItemProgressoPDF(Guid.NewGuid(), Id, (short)ordem, disciplinaId, disciplinaTexto.Trim(), totalPDFs, lidos, ultimaLeitura, pendentesImportado);
        Itens.Add(item);
        AtualizadoEm = DateTime.UtcNow;
        RegistrarEvento(new ProgressoPDFAtualizado(Id, UsuarioId));
        return item;
    }

    public void AtualizarItem(Guid itemId, int totalPDFs, int lidos, DateOnly? ultimaLeitura)
    {
        var item = Itens.FirstOrDefault(i => i.Id == itemId)
            ?? throw new DomainException("ITEM_NAO_ENCONTRADO", "Item de progresso não encontrado.");
        item.Atualizar(totalPDFs, lidos, ultimaLeitura);
        AtualizadoEm = DateTime.UtcNow;
        RegistrarEvento(new ProgressoPDFAtualizado(Id, UsuarioId));
    }

    /// <summary>KPI legado: 1 - média dos progressos (56,94% no histórico).</summary>
    public decimal IndicadorTotalQueFaltamLegado
    {
        get
        {
            var comProgresso = Itens.Where(i => i.Progresso.HasValue).Select(i => i.Progresso!.Value).ToList();
            if (comProgresso.Count == 0) return 0m;
            var media = comProgresso.Average();
            return Math.Round(1m - media, 4, MidpointRounding.AwayFromZero);
        }
    }

    /// <summary>Indicador principal ponderado: Σ(Total - Lidos) ÷ Σ Total (69,39% no histórico).</summary>
    public decimal IndicadorPendentesReais
    {
        get
        {
            var total = Itens.Sum(i => i.TotalPDFs);
            if (total == 0) return 0m;
            var pendentes = Itens.Sum(i => i.Pendentes);
            return Math.Round((decimal)pendentes / total, 4, MidpointRounding.AwayFromZero);
        }
    }

    protected override bool Equals(Entity other) => other is ProgressoLeituraPDF p && p.Id == Id;
}

public sealed class ItemProgressoPDF : Entity
{
    public Guid Id { get; private set; }
    public Guid ProgressoId { get; private set; }
    public short Ordem { get; private set; }
    public Guid? DisciplinaId { get; private set; }
    public string DisciplinaTexto { get; private set; } = string.Empty;
    public int TotalPDFs { get; private set; }
    public int Lidos { get; private set; }
    public DateOnly? UltimaLeitura { get; private set; }
    public int? PendentesImportado { get; private set; }

    private ItemProgressoPDF() { }

    internal ItemProgressoPDF(Guid id, Guid progressoId, short ordem, Guid? disciplinaId, string disciplinaTexto, int totalPDFs, int lidos, DateOnly? ultimaLeitura, int? pendentesImportado)
    {
        Id = id;
        ProgressoId = progressoId;
        Ordem = ordem;
        DisciplinaId = disciplinaId;
        DisciplinaTexto = disciplinaTexto;
        TotalPDFs = totalPDFs;
        Lidos = lidos;
        UltimaLeitura = ultimaLeitura;
        PendentesImportado = pendentesImportado;
    }

    /// <summary>Pendentes calculado = Total - Lidos (regra; nunca usa PendentesImportado).</summary>
    public int Pendentes => TotalPDFs - Lidos;

    /// <summary>Progresso = Lidos ÷ Total (nulo se total = 0).</summary>
    public decimal? Progresso => TotalPDFs == 0 ? null : Math.Round((decimal)Lidos / TotalPDFs, 4, MidpointRounding.AwayFromZero);

    /// <summary>PD-018: divergência entre snapshot importado e cálculo.</summary>
    public bool HaDivergenciaPendentes => PendentesImportado.HasValue && PendentesImportado.Value != Pendentes;

    internal void Atualizar(int totalPDFs, int lidos, DateOnly? ultimaLeitura)
    {
        if (totalPDFs < 0) throw new DomainException("TOTAL_PDFS_INVALIDO", "Total de PDFs não pode ser negativo.");
        if (lidos < 0 || lidos > totalPDFs) throw new DomainException("LIDOS_INVALIDO", "Lidos deve estar entre 0 e o total de PDFs.");
        TotalPDFs = totalPDFs;
        Lidos = lidos;
        UltimaLeitura = ultimaLeitura;
    }

    protected override bool Equals(Entity other) => other is ItemProgressoPDF i && i.Id == Id;
}

/// <summary>Domain Service: progresso de PDFs (RN-RP-01..03; PD-017/PD-018).</summary>
public static class CalculadoraProgressoPDF
{
    public static int Pendentes(int totalPDFs, int lidos) => totalPDFs - lidos;

    public static decimal? Progresso(int lidos, int totalPDFs)
        => totalPDFs == 0 ? null : Math.Round((decimal)lidos / totalPDFs, 4, MidpointRounding.AwayFromZero);

    public static decimal IndicadorTotalQueFaltamLegado(IEnumerable<ItemProgressoPDF> itens)
    {
        var comProgresso = itens.Where(i => i.Progresso.HasValue).Select(i => i.Progresso!.Value).ToList();
        return comProgresso.Count == 0 ? 0m : Math.Round(1m - comProgresso.Average(), 4, MidpointRounding.AwayFromZero);
    }

    public static decimal IndicadorPendentesReais(IEnumerable<ItemProgressoPDF> itens)
    {
        var lista = itens.ToList();
        var total = lista.Sum(i => i.TotalPDFs);
        return total == 0 ? 0m : Math.Round((decimal)lista.Sum(i => i.Pendentes) / total, 4, MidpointRounding.AwayFromZero);
    }
}

/// <summary>Aggregate Root: AnaliseMateria (RN-AM-01).</summary>
public sealed class AnaliseMateria : AggregateRoot
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string TemaPDF { get; private set; } = string.Empty;
    public Guid? DisciplinaId { get; private set; }
    public string DisciplinaTexto { get; private set; } = string.Empty;
    public DateOnly? DataInicio { get; private set; }
    public DateOnly? DataTermino { get; private set; }
    public string? StatusTexto { get; private set; }
    public DateOnly? UltimaRevisao { get; private set; }
    public string? Observacoes { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    private AnaliseMateria() { }

    public static AnaliseMateria Criar(Guid usuarioId, string temaPDF, string disciplinaTexto, Guid? disciplinaId = null, DateOnly? dataInicio = null, DateOnly? dataTermino = null, string? statusTexto = null, DateOnly? ultimaRevisao = null, string? observacoes = null)
    {
        if (usuarioId == Guid.Empty) throw new DomainException("TENANT_OBRIGATORIO", "UsuarioId é obrigatório.");
        if (string.IsNullOrWhiteSpace(temaPDF)) throw new DomainException("TEMA_OBRIGATORIO", "Tema/PDF é obrigatório.");
        if (string.IsNullOrWhiteSpace(disciplinaTexto)) throw new DomainException("DISCIPLINA_TEXTO_OBRIGATORIO", "Disciplina é obrigatória.");
        if (dataInicio.HasValue && dataTermino.HasValue && dataTermino < dataInicio)
            throw new DomainException("PERIODO_INVALIDO", "Data de término deve ser posterior ou igual à data de início.");

        var analise = new AnaliseMateria
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            TemaPDF = temaPDF.Trim(),
            DisciplinaId = disciplinaId,
            DisciplinaTexto = disciplinaTexto.Trim(),
            DataInicio = dataInicio,
            DataTermino = dataTermino,
            StatusTexto = ValueObjects.StatusTexto.Criar(statusTexto)?.Valor,
            UltimaRevisao = ultimaRevisao,
            Observacoes = observacoes,
            CriadoEm = DateTime.UtcNow,
            AtualizadoEm = DateTime.UtcNow
        };
        analise.RegistrarEvento(new AnaliseMateriaRegistrada(analise.Id, usuarioId));
        return analise;
    }

    public void Atualizar(DateOnly? dataInicio, DateOnly? dataTermino, string? statusTexto, DateOnly? ultimaRevisao, string? observacoes)
    {
        if (dataInicio.HasValue && dataTermino.HasValue && dataTermino < dataInicio)
            throw new DomainException("PERIODO_INVALIDO", "Data de término deve ser posterior ou igual à data de início.");
        DataInicio = dataInicio;
        DataTermino = dataTermino;
        StatusTexto = ValueObjects.StatusTexto.Criar(statusTexto)?.Valor;
        UltimaRevisao = ultimaRevisao;
        Observacoes = observacoes;
        AtualizadoEm = DateTime.UtcNow;
    }

    protected override bool Equals(Entity other) => other is AnaliseMateria a && a.Id == Id;
}
