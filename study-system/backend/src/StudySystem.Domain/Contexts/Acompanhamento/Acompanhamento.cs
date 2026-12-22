using StudySystem.Domain.Common;
using StudySystem.Domain.Events;

namespace StudySystem.Domain.Contexts.Acompanhamento;

/// <summary>
/// Aggregate Root: RegistroHorasSemanal (RN-CH-01..05).
/// Meta semanal é snapshot: mudanças posteriores no plano não reescrevem semanas históricas.
/// </summary>
public sealed class RegistroHorasSemanal : AggregateRoot
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string PeriodoSemana { get; private set; } = string.Empty;
    public short Ano { get; private set; }
    public int MetaSemanalSnapshotSegundos { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    public List<RegistroHorasDia> Dias { get; private set; } = new();

    private RegistroHorasSemanal() { }

    public static RegistroHorasSemanal Criar(Guid usuarioId, string periodoSemana, short ano, int metaSemanalSnapshotSegundos)
    {
        if (usuarioId == Guid.Empty) throw new DomainException("TENANT_OBRIGATORIO", "UsuarioId é obrigatório.");
        if (string.IsNullOrWhiteSpace(periodoSemana)) throw new DomainException("PERIODO_OBRIGATORIO", "Período da semana é obrigatório.");
        if (metaSemanalSnapshotSegundos < 0) throw new DomainException("META_INVALIDA", "Meta semanal não pode ser negativa.");

        return new RegistroHorasSemanal
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            PeriodoSemana = periodoSemana.Trim(),
            Ano = ano,
            MetaSemanalSnapshotSegundos = metaSemanalSnapshotSegundos,
            CriadoEm = DateTime.UtcNow,
            AtualizadoEm = DateTime.UtcNow
        };
    }

    public void DefinirDia(int diaSemana, int duracaoSegundos)
    {
        if (diaSemana is < 1 or > 7) throw new DomainException("DIA_INVALIDO", "Dia da semana deve estar entre 1 e 7 (ISO).");
        if (duracaoSegundos < 0) throw new DomainException("DURACAO_INVALIDA", "Duração não pode ser negativa.");

        var existente = Dias.FirstOrDefault(d => d.DiaSemana == diaSemana);
        if (existente is not null) existente.DefinirDuracao(duracaoSegundos);
        else Dias.Add(new RegistroHorasDia(Guid.NewGuid(), Id, diaSemana, duracaoSegundos));

        AtualizadoEm = DateTime.UtcNow;
    }

    public int HorasCumpridasSegundos => Dias.Sum(d => d.DuracaoSegundos);

    /// <summary>Percentual = HorasCumpridas ÷ Meta (nulo se meta = 0).</summary>
    public decimal? PercentualCumprimento => MetaSemanalSnapshotSegundos == 0
        ? null
        : Math.Round((decimal)HorasCumpridasSegundos / MetaSemanalSnapshotSegundos, 4, MidpointRounding.AwayFromZero);

    /// <summary>Alerta de meta: percentual &lt; 90% (RN-CH-04).</summary>
    public bool AlertaMeta => PercentualCumprimento.HasValue && PercentualCumprimento.Value < 0.90m;

    public void Salvar()
    {
        var percentual = PercentualCumprimento ?? 0m;
        RegistrarEvento(new RegistroHorasSemanalSalvo(Id, UsuarioId, percentual));
        if (AlertaMeta) RegistrarEvento(new MetaSemanalNaoAtingida(Id, UsuarioId, percentual));
    }

    protected override bool Equals(Entity other) => other is RegistroHorasSemanal r && r.Id == Id;
}

public sealed class RegistroHorasDia : Entity
{
    public Guid Id { get; private set; }
    public Guid RegistroSemanalId { get; private set; }
    public short DiaSemana { get; private set; }
    public int DuracaoSegundos { get; private set; }

    private RegistroHorasDia() { }

    internal RegistroHorasDia(Guid id, Guid registroSemanalId, int diaSemana, int duracaoSegundos)
    {
        Id = id;
        RegistroSemanalId = registroSemanalId;
        DiaSemana = (short)diaSemana;
        DuracaoSegundos = duracaoSegundos;
    }

    internal void DefinirDuracao(int duracaoSegundos) => DuracaoSegundos = duracaoSegundos;

    protected override bool Equals(Entity other) => other is RegistroHorasDia d && d.Id == Id;
}

/// <summary>Domain Service: controle de horas (RN-CH-03/04).</summary>
public static class CalculadoraControleHoras
{
    public static int HorasCumpridasSegundos(IEnumerable<RegistroHorasDia> dias) => dias.Sum(d => d.DuracaoSegundos);

    public static decimal? PercentualCumprimento(int horasCumpridasSegundos, int metaSemanalSegundos)
        => metaSemanalSegundos == 0 ? null : Math.Round((decimal)horasCumpridasSegundos / metaSemanalSegundos, 4, MidpointRounding.AwayFromZero);

    public static bool AlertaMeta(decimal? percentual) => percentual.HasValue && percentual.Value < 0.90m;
}

/// <summary>
/// Aggregate Root: DesempenhoTopico (RN-GE-01..06; PD-012/PD-025).
/// Contagens independentes (Brancas não é calculada por subtração neste contexto).
/// </summary>
public sealed class DesempenhoTopico : AggregateRoot
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public Guid TopicoId { get; private set; }
    public Guid DisciplinaId { get; private set; }
    public string? StatusTexto { get; private set; }
    public int TotalQuestoes { get; private set; }
    public int Certas { get; private set; }
    public int Erradas { get; private set; }
    public int Brancas { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    public List<TopicoRevisao> Revisoes { get; private set; } = new();

    private DesempenhoTopico() { }

    public static DesempenhoTopico Criar(Guid usuarioId, Guid topicoId, Guid disciplinaId, int totalQuestoes = 0, int certas = 0, int erradas = 0, int brancas = 0, string? statusTexto = null)
    {
        if (usuarioId == Guid.Empty) throw new DomainException("TENANT_OBRIGATORIO", "UsuarioId é obrigatório.");
        if (topicoId == Guid.Empty) throw new DomainException("TOPICO_OBRIGATORIO", "Tópico é obrigatório.");
        if (disciplinaId == Guid.Empty) throw new DomainException("DISCIPLINA_OBRIGATORIA", "Disciplina é obrigatória.");

        var desempenho = new DesempenhoTopico
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            TopicoId = topicoId,
            DisciplinaId = disciplinaId,
            CriadoEm = DateTime.UtcNow,
            AtualizadoEm = DateTime.UtcNow
        };
        desempenho.AtualizarContagens(totalQuestoes, certas, erradas, brancas);
        desempenho.DefinirStatus(statusTexto);
        return desempenho;
    }

    public void AtualizarContagens(int totalQuestoes, int certas, int erradas, int brancas)
    {
        if (totalQuestoes < 0 || certas < 0 || erradas < 0 || brancas < 0)
            throw new DomainException("CONTAGEM_INVALIDA", "Contagens não podem ser negativas.");
        if (certas + erradas + brancas > totalQuestoes)
            throw new DomainException("CONTAGEM_INVALIDA", "Soma de certas, erradas e brancas não pode exceder o total.");

        TotalQuestoes = totalQuestoes;
        Certas = certas;
        Erradas = erradas;
        Brancas = brancas;
        AtualizadoEm = DateTime.UtcNow;
        RegistrarEvento(new DesempenhoTopicoAtualizado(Id, UsuarioId));
    }

    /// <summary>Rendimento = Certas ÷ Total (nulo se total = 0). RN-GE-02.</summary>
    public decimal? Rendimento => TotalQuestoes == 0
        ? null
        : Math.Round((decimal)Certas / TotalQuestoes, 4, MidpointRounding.AwayFromZero);

    /// <summary>Intenção de alerta de rendimento &lt; 50% (RN-GE-06; condicionado a PD-013).</summary>
    public bool AlertaRendimentoBaixo => Rendimento.HasValue && Rendimento.Value < 0.50m;

    /// <summary>Status livre validado até 60 caracteres (PD-012); preserva grafia original.</summary>
    public void DefinirStatus(string? statusTexto)
    {
        StatusTexto = ValueObjects.StatusTexto.Criar(statusTexto)?.Valor;
        AtualizadoEm = DateTime.UtcNow;
    }

    /// <summary>Marca revisão 1..5 (RN-GE-04); no máximo 5 marcas com números únicos.</summary>
    public TopicoRevisao MarcarRevisao(short numero, bool concluida, DateOnly? data = null)
    {
        if (numero is < 1 or > 5) throw new DomainException("REVISAO_INVALIDA", "Número da revisão deve estar entre 1 e 5.");

        var existente = Revisoes.FirstOrDefault(r => r.Numero == numero);
        if (existente is not null)
        {
            existente.Definir(concluida, data);
        }
        else
        {
            existente = new TopicoRevisao(Guid.NewGuid(), Id, numero, concluida, data);
            Revisoes.Add(existente);
        }

        AtualizadoEm = DateTime.UtcNow;
        return existente;
    }

    protected override bool Equals(Entity other) => other is DesempenhoTopico d && d.Id == Id;
}

public sealed class TopicoRevisao : Entity
{
    public Guid Id { get; private set; }
    public Guid DesempenhoTopicoId { get; private set; }
    public short Numero { get; private set; }
    public bool Concluida { get; private set; }
    public DateOnly? Data { get; private set; }

    private TopicoRevisao() { }

    internal TopicoRevisao(Guid id, Guid desempenhoTopicoId, short numero, bool concluida, DateOnly? data)
    {
        Id = id;
        DesempenhoTopicoId = desempenhoTopicoId;
        Numero = numero;
        Concluida = concluida;
        Data = data;
    }

    internal void Definir(bool concluida, DateOnly? data)
    {
        Concluida = concluida;
        Data = data;
    }

    protected override bool Equals(Entity other) => other is TopicoRevisao r && r.Id == Id;
}

/// <summary>Domain Service: desempenho de tópicos (RN-GE-02/03).</summary>
public static class CalculadoraDesempenhoTopico
{
    public static decimal? Rendimento(int certas, int total)
        => total == 0 ? null : Math.Round((decimal)certas / total, 4, MidpointRounding.AwayFromZero);

    public static (int Total, int Certas, int Erradas, int Brancas) TotaisBloco(IEnumerable<DesempenhoTopico> itens)
    {
        var lista = itens.ToList();
        return (lista.Sum(i => i.TotalQuestoes), lista.Sum(i => i.Certas), lista.Sum(i => i.Erradas), lista.Sum(i => i.Brancas));
    }
}

/// <summary>
/// Aggregate Root: RegistroAula - aba FINAL (RN-AA-01..06; PD-023).
/// </summary>
public sealed class RegistroAula : AggregateRoot
{
    public const int TotalAulaPadraoSegundos = 10 * 3600; // 10h

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public DateOnly Data { get; private set; }
    public string? DiaOriginal { get; private set; }
    public int VideoAulaSegundos { get; private set; }
    public int TotalAulaSegundos { get; private set; } = TotalAulaPadraoSegundos;
    public int? Questoes { get; private set; }
    public decimal? PontosLiquidos { get; private set; }
    public decimal? HorasLiquidas { get; private set; }
    public decimal? HorasEstudadas { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    private RegistroAula() { }

    public static RegistroAula Criar(Guid usuarioId, DateOnly data, int videoAulaSegundos, string? diaOriginal = null, int? totalAulaSegundos = null)
    {
        if (usuarioId == Guid.Empty) throw new DomainException("TENANT_OBRIGATORIO", "UsuarioId é obrigatório.");
        if (videoAulaSegundos < 0) throw new DomainException("DURACAO_INVALIDA", "Videoaula não pode ser negativa.");
        var total = totalAulaSegundos ?? TotalAulaPadraoSegundos;
        if (total <= 0) throw new DomainException("TOTAL_AULA_INVALIDO", "Total de aula deve ser maior que zero.");

        return new RegistroAula
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Data = data,
            DiaOriginal = diaOriginal,
            VideoAulaSegundos = videoAulaSegundos,
            TotalAulaSegundos = total,
            CriadoEm = DateTime.UtcNow,
            AtualizadoEm = DateTime.UtcNow
        };
    }

    /// <summary>Concluído = VideoAula &gt;= TotalAula (RN-AA-02).</summary>
    public bool Concluido => VideoAulaSegundos >= TotalAulaSegundos;

    /// <summary>Repo Aula = VideoAula - TotalAula (negativo = déficit) (RN-AA-03).</summary>
    public int RepoAulaSegundos => VideoAulaSegundos - TotalAulaSegundos;

    public void AtualizarVideoAula(int videoAulaSegundos)
    {
        if (videoAulaSegundos < 0) throw new DomainException("DURACAO_INVALIDA", "Videoaula não pode ser negativa.");
        var eraConcluido = Concluido;
        VideoAulaSegundos = videoAulaSegundos;
        AtualizadoEm = DateTime.UtcNow;
        RegistrarEvento(new RegistroAulaSalvo(Id, UsuarioId));
        if (!eraConcluido && Concluido) RegistrarEvento(new AulaConcluida(Id, UsuarioId));
    }

    /// <summary>
    /// PD-023: Questoes = 0 → PontosLiquidos = 0 automático (não editável).
    /// Questoes &gt; 0 → PontosLiquidos é campo manual opcional (positivo, zero ou negativo).
    /// </summary>
    public void DefinirQuestoes(int? questoes, decimal? pontosLiquidos)
    {
        if (questoes is < 0) throw new DomainException("QUESTOES_INVALIDAS", "Questões não pode ser negativo.");

        Questoes = questoes;
        if (questoes is null or 0)
            PontosLiquidos = questoes == 0 ? 0m : null;
        else
            PontosLiquidos = pontosLiquidos;

        AtualizadoEm = DateTime.UtcNow;
    }

    /// <summary>Horas líquidas/estudadas opcionais sem cálculo até PD-024.</summary>
    public void DefinirHoras(decimal? horasLiquidas, decimal? horasEstudadas)
    {
        if (horasLiquidas is < 0 || horasEstudadas is < 0)
            throw new DomainException("HORAS_INVALIDAS", "Horas não podem ser negativas.");
        HorasLiquidas = horasLiquidas;
        HorasEstudadas = horasEstudadas;
        AtualizadoEm = DateTime.UtcNow;
    }

    protected override bool Equals(Entity other) => other is RegistroAula r && r.Id == Id;
}

/// <summary>Domain Service: registro de aula (RN-AA-02..05; PD-023).</summary>
public static class CalculadoraRegistroAula
{
    public static bool Concluido(int videoAulaSegundos, int totalAulaSegundos) => videoAulaSegundos >= totalAulaSegundos;

    public static int RepoAulaSegundos(int videoAulaSegundos, int totalAulaSegundos) => videoAulaSegundos - totalAulaSegundos;

    public static decimal? PontosLiquidosAutomaticos(int? questoes) => questoes == 0 ? 0m : null;
}
