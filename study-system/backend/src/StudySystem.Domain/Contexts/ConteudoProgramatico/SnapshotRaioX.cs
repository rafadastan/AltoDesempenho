using StudySystem.Domain.Common;
using StudySystem.Domain.Events;
using StudySystem.Domain.Services;

namespace StudySystem.Domain.Contexts.ConteudoProgramatico;

/// <summary>
/// Aggregate Root: SnapshotRaioX (RN-RX-01..04, PD-021/PD-022).
/// Snapshot estático e histórico da distribuição de questões por tópico.
/// </summary>
public sealed class SnapshotRaioX : AggregateRoot
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public string? Descricao { get; private set; }
    public string? Origem { get; private set; }
    public DateOnly? DataReferencia { get; private set; }
    public Guid? OrigemImportacaoId { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    public List<ItemRaioX> Itens { get; private set; } = new();

    private SnapshotRaioX() { }

    public static SnapshotRaioX Criar(Guid usuarioId, string nome, string? descricao = null, string? origem = null, DateOnly? dataReferencia = null, Guid? origemImportacaoId = null)
    {
        if (usuarioId == Guid.Empty) throw new DomainException("TENANT_OBRIGATORIO", "UsuarioId é obrigatório.");
        if (string.IsNullOrWhiteSpace(nome)) throw new DomainException("NOME_OBRIGATORIO", "Nome do snapshot é obrigatório.");
        if (nome.Length > 200) throw new DomainException("NOME_MUITO_LONGO", "Nome do snapshot deve ter até 200 caracteres.");

        var snapshot = new SnapshotRaioX
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Nome = nome.Trim(),
            Descricao = descricao,
            Origem = origem,
            DataReferencia = dataReferencia,
            OrigemImportacaoId = origemImportacaoId,
            CriadoEm = DateTime.UtcNow,
            AtualizadoEm = DateTime.UtcNow
        };
        snapshot.RegistrarEvento(new SnapshotRaioXImportado(snapshot.Id, usuarioId));
        return snapshot;
    }

    public ItemRaioX AdicionarItem(
        string disciplinaTexto,
        int ordem,
        string topicoTexto,
        Guid? disciplinaId = null,
        Guid? topicoId = null,
        int? quantidade = null,
        decimal? percentual = null,
        decimal? percentualAcumulado = null,
        string? revisaoTexto = null,
        DateOnly? revisaoData = null)
    {
        if (string.IsNullOrWhiteSpace(disciplinaTexto)) throw new DomainException("DISCIPLINA_TEXTO_OBRIGATORIO", "Texto da disciplina é obrigatório.");
        if (string.IsNullOrWhiteSpace(topicoTexto)) throw new DomainException("TOPICO_TEXTO_OBRIGATORIO", "Texto do tópico é obrigatório.");
        if (ordem <= 0) throw new DomainException("ORDEM_INVALIDA", "Ordem deve ser maior que zero.");
        if (quantidade is < 0) throw new DomainException("QUANTIDADE_INVALIDA", "Quantidade não pode ser negativa.");
        if (percentual is < 0m or > 1m) throw new DomainException("PERCENTUAL_INVALIDO", "Percentual deve estar entre 0 e 1.");
        if (percentualAcumulado is < 0m or > 1m) throw new DomainException("PERCENTUAL_INVALIDO", "Percentual acumulado deve estar entre 0 e 1.");

        var item = new ItemRaioX(
            Guid.NewGuid(), Id, disciplinaId, disciplinaTexto, (short)ordem, topicoId, topicoTexto,
            quantidade, percentual, percentualAcumulado, revisaoTexto, revisaoData, DateTime.UtcNow);
        Itens.Add(item);
        AtualizadoEm = DateTime.UtcNow;
        return item;
    }

    /// <summary>Recalcula percentual e acumulado por disciplina (RN-RX-02/03), quando há quantidades.</summary>
    public void RecalcularPercentuais()
    {
        var grupos = Itens.GroupBy(i => i.DisciplinaTexto.Trim());
        foreach (var grupo in grupos)
        {
            var total = grupo.Sum(i => i.Quantidade ?? 0);
            if (total <= 0) continue;

            var acumulado = 0;
            foreach (var item in grupo.OrderBy(i => i.Ordem))
            {
                if (item.Quantidade is null) continue;
                acumulado += item.Quantidade.Value;
                item.DefinirPercentuais(
                    Math.Round((decimal)item.Quantidade.Value / total, 2, MidpointRounding.AwayFromZero),
                    Math.Round((decimal)acumulado / total, 2, MidpointRounding.AwayFromZero));
            }
        }
        AtualizadoEm = DateTime.UtcNow;
    }

    protected override bool Equals(Entity other) => other is SnapshotRaioX s && s.Id == Id;
}

/// <summary>Entidade filha: item do snapshot Raio X.</summary>
public sealed class ItemRaioX : Entity
{
    public Guid Id { get; private set; }
    public Guid SnapshotId { get; private set; }
    public Guid? DisciplinaId { get; private set; }
    public string DisciplinaTexto { get; private set; } = string.Empty;
    public short Ordem { get; private set; }
    public Guid? TopicoId { get; private set; }
    public string TopicoTexto { get; private set; } = string.Empty;
    public int? Quantidade { get; private set; }
    public decimal? Percentual { get; private set; }
    public decimal? PercentualAcumulado { get; private set; }
    public string? RevisaoTexto { get; private set; }
    public DateOnly? RevisaoData { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    private ItemRaioX() { }

    internal ItemRaioX(Guid id, Guid snapshotId, Guid? disciplinaId, string disciplinaTexto, short ordem, Guid? topicoId,
        string topicoTexto, int? quantidade, decimal? percentual, decimal? percentualAcumulado, string? revisaoTexto,
        DateOnly? revisaoData, DateTime criadoEm)
    {
        Id = id;
        SnapshotId = snapshotId;
        DisciplinaId = disciplinaId;
        DisciplinaTexto = disciplinaTexto;
        Ordem = ordem;
        TopicoId = topicoId;
        TopicoTexto = topicoTexto;
        Quantidade = quantidade;
        Percentual = percentual;
        PercentualAcumulado = percentualAcumulado;
        RevisaoTexto = revisaoTexto;
        RevisaoData = revisaoData;
        CriadoEm = criadoEm;
        AtualizadoEm = criadoEm;
    }

    internal void DefinirPercentuais(decimal percentual, decimal acumulado)
    {
        Percentual = percentual;
        PercentualAcumulado = acumulado;
        AtualizadoEm = DateTime.UtcNow;
    }

    protected override bool Equals(Entity other) => other is ItemRaioX i && i.Id == Id;
}

/// <summary>Domain Service: calcula incidência e acumulado por disciplina (RN-RX-02/03).</summary>
public static class CalculadoraIncidenciaRaioX
{
    public static IReadOnlyList<(int Ordem, int? Quantidade, decimal? Percentual, decimal? Acumulado)> Calcular(IEnumerable<(int Ordem, int? Quantidade)> itens)
    {
        var lista = itens.OrderBy(i => i.Ordem).ToList();
        var total = lista.Sum(i => i.Quantidade ?? 0);
        var resultado = new List<(int, int?, decimal?, decimal?)>();
        var acumulado = 0;

        foreach (var item in lista)
        {
            if (item.Quantidade is null)
            {
                resultado.Add((item.Ordem, null, null, null));
                continue;
            }

            acumulado += item.Quantidade.Value;
            decimal? percentual = total > 0 ? Math.Round((decimal)item.Quantidade.Value / total, 2, MidpointRounding.AwayFromZero) : null;
            decimal? percAcumulado = total > 0 ? Math.Round((decimal)acumulado / total, 2, MidpointRounding.AwayFromZero) : null;
            resultado.Add((item.Ordem, item.Quantidade, percentual, percAcumulado));
        }

        return resultado;
    }
}
