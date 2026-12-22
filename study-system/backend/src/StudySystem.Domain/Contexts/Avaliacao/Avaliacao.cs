using StudySystem.Domain.Common;
using StudySystem.Domain.Enums;
using StudySystem.Domain.Events;
using StudySystem.Domain.ValueObjects;

namespace StudySystem.Domain.Contexts.Avaliacao;

/// <summary>
/// Aggregate Root: Simulado (RN-AF-01..07; PD-002).
/// EmBranco = Total - Certas - Erradas; Rendimento = Certas ÷ Total;
/// Nível: 3 se >= 80%, 1 se < 50% (ou < 51% na exceção histórica), senão 2.
/// </summary>
public sealed class Simulado : AggregateRoot
{
    public const int MaxResultados = 20;

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Titulo { get; private set; } = string.Empty;
    public DateOnly? Data { get; private set; }
    public Guid? OrigemImportacaoId { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    public List<ResultadoDisciplina> Resultados { get; private set; } = new();

    private Simulado() { }

    public static Simulado Criar(Guid usuarioId, string titulo, DateOnly? data = null, Guid? origemImportacaoId = null)
    {
        if (usuarioId == Guid.Empty) throw new DomainException("TENANT_OBRIGATORIO", "UsuarioId é obrigatório.");
        if (string.IsNullOrWhiteSpace(titulo)) throw new DomainException("TITULO_OBRIGATORIO", "Título do simulado é obrigatório.");
        if (titulo.Trim().Length > 200) throw new DomainException("TITULO_MUITO_LONGO", "Título deve ter até 200 caracteres.");

        var simulado = new Simulado
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Titulo = titulo.Trim(),
            Data = data,
            OrigemImportacaoId = origemImportacaoId,
            CriadoEm = DateTime.UtcNow,
            AtualizadoEm = DateTime.UtcNow
        };
        simulado.RegistrarEvento(new SimuladoRegistrado(simulado.Id, usuarioId));
        return simulado;
    }

    public ResultadoDisciplina AdicionarResultado(int ordem, string disciplinaTexto, int totalQuestoes, int certas, int erradas, Guid? disciplinaId = null, bool usarExcecaoLimite51 = false)
    {
        if (Resultados.Count >= MaxResultados)
            throw new DomainException("LIMITE_RESULTADOS", $"Simulado aceita até {MaxResultados} resultados por disciplina.");
        if (ordem <= 0) throw new DomainException("ORDEM_INVALIDA", "Ordem deve ser maior que zero.");
        if (string.IsNullOrWhiteSpace(disciplinaTexto)) throw new DomainException("DISCIPLINA_TEXTO_OBRIGATORIO", "Texto da disciplina é obrigatório.");
        if (totalQuestoes < 0 || certas < 0 || erradas < 0) throw new DomainException("CONTAGEM_INVALIDA", "Contagens não podem ser negativas.");
        if (certas + erradas > totalQuestoes)
            throw new DomainException("CONTAGEM_INVALIDA", "Certas + erradas não pode exceder o total de questões.");

        var emBranco = totalQuestoes - certas - erradas;
        var rendimento = totalQuestoes == 0 ? (decimal?)null : Math.Round((decimal)certas / totalQuestoes, 4, MidpointRounding.AwayFromZero);
        var nivel = CalculadoraRendimentoSimulado.CalcularNivel(rendimento, usarExcecaoLimite51);

        var resultado = new ResultadoDisciplina(
            Guid.NewGuid(), Id, (short)ordem, disciplinaId, disciplinaTexto.Trim(),
            totalQuestoes, certas, erradas, emBranco, rendimento, nivel, usarExcecaoLimite51);

        Resultados.Add(resultado);
        AtualizadoEm = DateTime.UtcNow;
        return resultado;
    }

    public int TotalQuestoes => Resultados.Sum(r => r.TotalQuestoes);
    public int TotalCertas => Resultados.Sum(r => r.Certas);
    public int TotalErradas => Resultados.Sum(r => r.Erradas);
    public int TotalEmBranco => Resultados.Sum(r => r.EmBranco);

    /// <summary>Rendimento total = Σ Certas ÷ Σ Total (RN-AF-05).</summary>
    public decimal? RendimentoTotal => TotalQuestoes == 0
        ? null
        : Math.Round((decimal)TotalCertas / TotalQuestoes, 4, MidpointRounding.AwayFromZero);

    public NivelDesempenho? NivelTotal => CalculadoraRendimentoSimulado.CalcularNivel(RendimentoTotal, false);

    protected override bool Equals(Entity other) => other is Simulado s && s.Id == Id;
}

public sealed class ResultadoDisciplina : Entity
{
    public Guid Id { get; private set; }
    public Guid SimuladoId { get; private set; }
    public short Ordem { get; private set; }
    public Guid? DisciplinaId { get; private set; }
    public string DisciplinaTexto { get; private set; } = string.Empty;
    public int TotalQuestoes { get; private set; }
    public int Certas { get; private set; }
    public int Erradas { get; private set; }
    public int EmBranco { get; private set; }
    public decimal? Rendimento { get; private set; }
    public NivelDesempenho? Nivel { get; private set; }
    public bool UsarExcecaoLimite51 { get; private set; }

    private ResultadoDisciplina() { }

    internal ResultadoDisciplina(Guid id, Guid simuladoId, short ordem, Guid? disciplinaId, string disciplinaTexto,
        int totalQuestoes, int certas, int erradas, int emBranco, decimal? rendimento, NivelDesempenho? nivel, bool usarExcecaoLimite51)
    {
        Id = id;
        SimuladoId = simuladoId;
        Ordem = ordem;
        DisciplinaId = disciplinaId;
        DisciplinaTexto = disciplinaTexto;
        TotalQuestoes = totalQuestoes;
        Certas = certas;
        Erradas = erradas;
        EmBranco = emBranco;
        Rendimento = rendimento;
        Nivel = nivel;
        UsarExcecaoLimite51 = usarExcecaoLimite51;
    }

    protected override bool Equals(Entity other) => other is ResultadoDisciplina r && r.Id == Id;
}

/// <summary>Domain Service: cálculo de rendimento/nível de simulados (RN-AF-02..05).</summary>
public static class CalculadoraRendimentoSimulado
{
    public const decimal LimiteNivel3 = 0.80m;
    public const decimal LimiteNivel1 = 0.50m;
    public const decimal LimiteNivel1Excecao = 0.51m;

    public static int CalcularEmBranco(int totalQuestoes, int certas, int erradas)
    {
        var emBranco = totalQuestoes - certas - erradas;
        if (emBranco < 0) throw new DomainException("CONTAGEM_INVALIDA", "Certas + erradas não pode exceder o total.");
        return emBranco;
    }

    public static decimal? CalcularRendimento(int certas, int totalQuestoes)
        => totalQuestoes == 0 ? null : Math.Round((decimal)certas / totalQuestoes, 4, MidpointRounding.AwayFromZero);

    public static NivelDesempenho? CalcularNivel(decimal? rendimento, bool usarExcecaoLimite51 = false)
    {
        if (rendimento is null) return null;
        if (rendimento.Value >= LimiteNivel3) return NivelDesempenho.Nivel3;
        var limiteInferior = usarExcecaoLimite51 ? LimiteNivel1Excecao : LimiteNivel1;
        if (rendimento.Value < limiteInferior) return NivelDesempenho.Nivel1;
        return NivelDesempenho.Nivel2;
    }

    public static (int Total, int Certas, int Erradas, int EmBranco, decimal? Rendimento, NivelDesempenho? Nivel) CalcularTotais(IEnumerable<ResultadoDisciplina> resultados)
    {
        var lista = resultados.ToList();
        var total = lista.Sum(r => r.TotalQuestoes);
        var certas = lista.Sum(r => r.Certas);
        var erradas = lista.Sum(r => r.Erradas);
        var emBranco = lista.Sum(r => r.EmBranco);
        var rendimento = CalcularRendimento(certas, total);
        return (total, certas, erradas, emBranco, rendimento, CalcularNivel(rendimento));
    }
}

/// <summary>
/// Aggregate Root: ChecklistRevisaoSimulado (RN-AS-01..03; PD-025/PD-026).
/// Status é texto livre validado até 60 chars; 13 grafias originais preservadas literalmente.
/// </summary>
public sealed class ChecklistRevisaoSimulado : AggregateRoot
{
    public const string ObservacaoPadrao = "20 Questões de cada assunto";

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public string? Observacao { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    public List<ItemRevisaoSimulado> Itens { get; private set; } = new();

    private ChecklistRevisaoSimulado() { }

    public static ChecklistRevisaoSimulado Criar(Guid usuarioId, string nome, string? observacao = ObservacaoPadrao)
    {
        if (usuarioId == Guid.Empty) throw new DomainException("TENANT_OBRIGATORIO", "UsuarioId é obrigatório.");
        if (string.IsNullOrWhiteSpace(nome)) throw new DomainException("NOME_OBRIGATORIO", "Nome do checklist é obrigatório.");

        return new ChecklistRevisaoSimulado
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Nome = nome.Trim(),
            Observacao = observacao,
            CriadoEm = DateTime.UtcNow,
            AtualizadoEm = DateTime.UtcNow
        };
    }

    public ItemRevisaoSimulado AdicionarItem(int ordem, string disciplinaTexto, string topicoTexto, string? statusTexto = null, string? observacao = null, Guid? disciplinaId = null, Guid? topicoId = null)
    {
        if (ordem <= 0) throw new DomainException("ORDEM_INVALIDA", "Ordem deve ser maior que zero.");
        if (string.IsNullOrWhiteSpace(disciplinaTexto)) throw new DomainException("DISCIPLINA_TEXTO_OBRIGATORIO", "Texto da disciplina é obrigatório.");
        if (string.IsNullOrWhiteSpace(topicoTexto)) throw new DomainException("TOPICO_TEXTO_OBRIGATORIO", "Texto do tópico é obrigatório.");

        var status = StatusTexto.Criar(statusTexto)?.Valor;
        var item = new ItemRevisaoSimulado(Guid.NewGuid(), Id, (short)ordem, disciplinaId, disciplinaTexto.Trim(), topicoId, topicoTexto.Trim(), status, observacao);
        Itens.Add(item);
        AtualizadoEm = DateTime.UtcNow;
        RegistrarEvento(new ChecklistRevisaoAtualizado(Id, UsuarioId));
        return item;
    }

    public void AtualizarStatusItem(Guid itemId, string? statusTexto)
    {
        var item = Itens.FirstOrDefault(i => i.Id == itemId)
            ?? throw new DomainException("ITEM_NAO_ENCONTRADO", "Item do checklist não encontrado.");
        item.DefinirStatus(StatusTexto.Criar(statusTexto)?.Valor);
        AtualizadoEm = DateTime.UtcNow;
        RegistrarEvento(new ChecklistRevisaoAtualizado(Id, UsuarioId));
    }

    protected override bool Equals(Entity other) => other is ChecklistRevisaoSimulado c && c.Id == Id;
}

public sealed class ItemRevisaoSimulado : Entity
{
    public Guid Id { get; private set; }
    public Guid ChecklistId { get; private set; }
    public short Ordem { get; private set; }
    public Guid? DisciplinaId { get; private set; }
    public string DisciplinaTexto { get; private set; } = string.Empty;
    public Guid? TopicoId { get; private set; }
    public string TopicoTexto { get; private set; } = string.Empty;
    public string? StatusTexto { get; private set; }
    public string? Observacao { get; private set; }

    private ItemRevisaoSimulado() { }

    internal ItemRevisaoSimulado(Guid id, Guid checklistId, short ordem, Guid? disciplinaId, string disciplinaTexto, Guid? topicoId, string topicoTexto, string? statusTexto, string? observacao)
    {
        Id = id;
        ChecklistId = checklistId;
        Ordem = ordem;
        DisciplinaId = disciplinaId;
        DisciplinaTexto = disciplinaTexto;
        TopicoId = topicoId;
        TopicoTexto = topicoTexto;
        StatusTexto = statusTexto;
        Observacao = observacao;
    }

    internal void DefinirStatus(string? statusTexto) => StatusTexto = statusTexto;

    protected override bool Equals(Entity other) => other is ItemRevisaoSimulado i && i.Id == Id;
}
