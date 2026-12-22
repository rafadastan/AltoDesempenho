using StudySystem.Domain.Common;
using StudySystem.Domain.Enums;
using StudySystem.Domain.Events;

namespace StudySystem.Domain.Contexts.Planejamento;

/// <summary>
/// Aggregate Root: PlanoEstudoSemanal (PD-006, PD-007, PD-009, PD-028).
/// Novos planos: meta própria alinhada à grade (meta semanal = Σ metas diárias).
/// Planos históricos: snapshots preservados (42h semanal / 50h diárias) com alertas informativos.
/// </summary>
public sealed class PlanoEstudoSemanal : AggregateRoot
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Nome { get; private set; } = string.Empty;

    /// <summary>Meta semanal em segundos (151200 = 42h).</summary>
    public int MetaSemanalSegundos { get; private set; } = 151200;

    /// <summary>Snapshot histórico da meta semanal (PD-006) - nunca reescrito por mudanças posteriores.</summary>
    public int? MetaSemanalSnapshotSegundos { get; private set; }

    /// <summary>Snapshot histórico das metas diárias informadas (PD-007 - 50h no histórico).</summary>
    public int? MetasDiariasInformadas { get; private set; }

    /// <summary>Carga da grade = Σ durações dos blocos exceto ALMOCO (derivada).</summary>
    public int CargaGradeSegundos { get; private set; }

    public bool DivergenciaMetaCarga { get; private set; }
    public bool Ativo { get; private set; }
    public bool Historico { get; private set; }
    public Guid? OrigemImportacaoId { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    public List<PlanoMetaDia> MetasDias { get; private set; } = new();
    public List<PlanoBlocoHorario> BlocosHorario { get; private set; } = new();
    public List<PlanoBlocoFoco> BlocosFoco { get; private set; } = new();

    private PlanoEstudoSemanal() { }

    public static PlanoEstudoSemanal Criar(Guid usuarioId, string nome, int metaSemanalSegundos, Guid? origemImportacaoId = null)
    {
        if (usuarioId == Guid.Empty) throw new DomainException("TENANT_OBRIGATORIO", "UsuarioId é obrigatório.");
        if (string.IsNullOrWhiteSpace(nome)) throw new DomainException("NOME_OBRIGATORIO", "Nome do plano é obrigatório.");
        if (metaSemanalSegundos < 0) throw new DomainException("META_INVALIDA", "Meta semanal não pode ser negativa.");

        return new PlanoEstudoSemanal
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Nome = nome.Trim(),
            MetaSemanalSegundos = metaSemanalSegundos,
            Ativo = false,
            Historico = false,
            OrigemImportacaoId = origemImportacaoId,
            CriadoEm = DateTime.UtcNow,
            AtualizadoEm = DateTime.UtcNow
        };
    }

    /// <summary>Cria plano histórico importado com snapshots preservados (PD-006/PD-007).</summary>
    public static PlanoEstudoSemanal CriarHistorico(Guid usuarioId, string nome, int metaSemanalSnapshotSegundos, int? metasDiariasInformadasSegundos, Guid? origemImportacaoId = null)
    {
        var plano = Criar(usuarioId, nome, metaSemanalSnapshotSegundos, origemImportacaoId);
        plano.Historico = true;
        plano.MetaSemanalSnapshotSegundos = metaSemanalSnapshotSegundos;
        plano.MetasDiariasInformadas = metasDiariasInformadasSegundos;
        return plano;
    }

    public void AdicionarMetaDia(int diaSemana, int metaSegundos)
    {
        if (diaSemana is < 1 or > 7) throw new DomainException("DIA_INVALIDO", "Dia da semana deve estar entre 1 e 7 (ISO).");
        if (metaSegundos < 0) throw new DomainException("META_INVALIDA", "Meta diária não pode ser negativa.");
        if (MetasDias.Any(m => m.DiaSemana == diaSemana))
            throw new DomainException("META_DIA_DUPLICADA", "Já existe meta para este dia.");

        MetasDias.Add(new PlanoMetaDia(Guid.NewGuid(), Id, diaSemana, metaSegundos));
        AtualizadoEm = DateTime.UtcNow;
    }

    public PlanoBlocoHorario AdicionarBlocoHorario(int diaSemana, TimeOnly horaInicio, TimeOnly horaFim, TipoAtividade tipoAtividade, string? descricao = null, Guid? disciplinaId = null)
    {
        if (diaSemana is < 1 or > 7) throw new DomainException("DIA_INVALIDO", "Dia da semana deve estar entre 1 e 7 (ISO).");
        if (horaInicio >= horaFim) throw new DomainException("FAIXA_HORARIA_INVALIDA", "Hora de início deve ser anterior à hora de fim.");

        var sobrepoe = BlocosHorario.Any(b => b.DiaSemana == diaSemana && horaInicio < b.HoraFim && horaFim > b.HoraInicio);
        if (sobrepoe) throw new DomainException("SOBREPOSICAO_BLOCOS", "Já existe bloco neste intervalo no mesmo dia.");

        var ordem = (short)(BlocosHorario.Count(b => b.DiaSemana == diaSemana) + 1);
        var bloco = new PlanoBlocoHorario(Guid.NewGuid(), Id, diaSemana, horaInicio, horaFim, tipoAtividade, disciplinaId, descricao, ordem);
        BlocosHorario.Add(bloco);
        RecalcularCargaGrade();
        return bloco;
    }

    /// <summary>PD-009: bloco de foco é item independente (sem vínculo obrigatório à grade).</summary>
    public PlanoBlocoFoco AdicionarBlocoFoco(OrigemBlocoFoco origem, short ordem, string disciplinaTexto, string? carga, int? quantidadeBlocos = null, int? duracaoBlocoMinutos = null, Guid? disciplinaId = null)
    {
        if (string.IsNullOrWhiteSpace(disciplinaTexto)) throw new DomainException("DISCIPLINA_TEXTO_OBRIGATORIO", "Texto da disciplina é obrigatório.");
        if (ordem <= 0) throw new DomainException("ORDEM_INVALIDA", "Ordem deve ser maior que zero.");

        var bloco = new PlanoBlocoFoco(Guid.NewGuid(), Id, origem, ordem, disciplinaTexto, carga, quantidadeBlocos, duracaoBlocoMinutos, disciplinaId);
        BlocosFoco.Add(bloco);
        AtualizadoEm = DateTime.UtcNow;
        return bloco;
    }

    public void RecalcularCargaGrade()
    {
        CargaGradeSegundos = CalculadoraCargaHoraria.CalcularCargaGradeSegundos(BlocosHorario);
        DivergenciaMetaCarga = MetaSemanalSegundos != CargaGradeSegundos && CargaGradeSegundos > 0;
        AtualizadoEm = DateTime.UtcNow;
    }

    /// <summary>
    /// Valida consistência estrutural para novos planos (PD-006/PD-007):
    /// meta semanal deve ser igual à soma das metas diárias (quando informadas).
    /// Planos históricos não são recalculados.
    /// </summary>
    public void ValidarConsistencia()
    {
        if (Historico) return;
        if (MetasDias.Count > 0)
        {
            var soma = MetasDias.Sum(m => m.MetaSegundos);
            if (soma != MetaSemanalSegundos)
                throw new DomainException("META_INCONSISTENTE", "Meta semanal deve ser igual à soma das metas diárias.");
        }
        RecalcularCargaGrade();
    }

    public void Publicar()
    {
        if (Historico) throw new DomainException("PLANO_HISTORICO", "Plano histórico não pode ser publicado.");
        ValidarConsistencia();
        Ativo = true;
        AtualizadoEm = DateTime.UtcNow;
        RegistrarEvento(new PlanoEstudoPublicado(Id, UsuarioId));
    }

    public void Desativar()
    {
        Ativo = false;
        AtualizadoEm = DateTime.UtcNow;
    }

    protected override bool Equals(Entity other) => other is PlanoEstudoSemanal p && p.Id == Id;
}

public sealed class PlanoMetaDia : Entity
{
    public Guid Id { get; private set; }
    public Guid PlanoId { get; private set; }
    public short DiaSemana { get; private set; }
    public int MetaSegundos { get; private set; }

    private PlanoMetaDia() { }

    internal PlanoMetaDia(Guid id, Guid planoId, int diaSemana, int metaSegundos)
    {
        Id = id;
        PlanoId = planoId;
        DiaSemana = (short)diaSemana;
        MetaSegundos = metaSegundos;
    }

    protected override bool Equals(Entity other) => other is PlanoMetaDia m && m.Id == Id;
}

public sealed class PlanoBlocoHorario : Entity
{
    public Guid Id { get; private set; }
    public Guid PlanoId { get; private set; }
    public short DiaSemana { get; private set; }
    public TimeOnly HoraInicio { get; private set; }
    public TimeOnly HoraFim { get; private set; }
    public TipoAtividade TipoAtividade { get; private set; }
    public Guid? DisciplinaId { get; private set; }
    public string? Descricao { get; private set; }
    public short Ordem { get; private set; }

    private PlanoBlocoHorario() { }

    internal PlanoBlocoHorario(Guid id, Guid planoId, int diaSemana, TimeOnly horaInicio, TimeOnly horaFim, TipoAtividade tipoAtividade, Guid? disciplinaId, string? descricao, short ordem)
    {
        Id = id;
        PlanoId = planoId;
        DiaSemana = (short)diaSemana;
        HoraInicio = horaInicio;
        HoraFim = horaFim;
        TipoAtividade = tipoAtividade;
        DisciplinaId = disciplinaId;
        Descricao = descricao;
        Ordem = ordem;
    }

    public int DuracaoSegundos => (int)(HoraFim - HoraInicio).TotalSeconds;

    protected override bool Equals(Entity other) => other is PlanoBlocoHorario b && b.Id == Id;
}

public sealed class PlanoBlocoFoco : Entity
{
    public Guid Id { get; private set; }
    public Guid PlanoId { get; private set; }
    public OrigemBlocoFoco Origem { get; private set; }
    public short Ordem { get; private set; }
    public string DisciplinaTexto { get; private set; } = string.Empty;
    public string? Carga { get; private set; }
    public int? QuantidadeBlocos { get; private set; }
    public int? DuracaoBlocoMinutos { get; private set; }
    public Guid? DisciplinaId { get; private set; }

    private PlanoBlocoFoco() { }

    internal PlanoBlocoFoco(Guid id, Guid planoId, OrigemBlocoFoco origem, short ordem, string disciplinaTexto, string? carga, int? quantidadeBlocos, int? duracaoBlocoMinutos, Guid? disciplinaId)
    {
        Id = id;
        PlanoId = planoId;
        Origem = origem;
        Ordem = ordem;
        DisciplinaTexto = disciplinaTexto.Trim();
        Carga = carga;
        QuantidadeBlocos = quantidadeBlocos;
        DuracaoBlocoMinutos = duracaoBlocoMinutos;
        DisciplinaId = disciplinaId;
    }

    protected override bool Equals(Entity other) => other is PlanoBlocoFoco b && b.Id == Id;
}

/// <summary>Domain Service: carga horária do plano (RN-PE-02/03; PD-006/PD-007).</summary>
public static class CalculadoraCargaHoraria
{
    /// <summary>Carga da grade = Σ durações dos blocos exceto ALMOCO.</summary>
    public static int CalcularCargaGradeSegundos(IEnumerable<PlanoBlocoHorario> blocos)
        => blocos.Where(b => b.TipoAtividade != TipoAtividade.ALMOCO).Sum(b => b.DuracaoSegundos);

    public static int CalcularMetaSemanalSegundos(IEnumerable<PlanoMetaDia> metas) => metas.Sum(m => m.MetaSegundos);

    public static bool HaDivergencia(int metaSemanalSegundos, int cargaGradeSegundos)
        => cargaGradeSegundos > 0 && metaSemanalSegundos != cargaGradeSegundos;
}

/// <summary>Aggregate Root: EstrategiaQuestoes (PD-008 - versões separadas, apenas uma ativa).</summary>
public sealed class EstrategiaQuestoes : AggregateRoot
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public string Versao { get; private set; } = string.Empty;
    public bool Ativa { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    public List<GrupoEstrategia> Grupos { get; private set; } = new();
    public List<ItemEstrategia> Itens { get; private set; } = new();

    private EstrategiaQuestoes() { }

    public static EstrategiaQuestoes Criar(Guid usuarioId, string nome, string versao)
    {
        if (usuarioId == Guid.Empty) throw new DomainException("TENANT_OBRIGATORIO", "UsuarioId é obrigatório.");
        if (string.IsNullOrWhiteSpace(nome)) throw new DomainException("NOME_OBRIGATORIO", "Nome da estratégia é obrigatório.");
        if (string.IsNullOrWhiteSpace(versao)) throw new DomainException("VERSAO_OBRIGATORIA", "Versão da estratégia é obrigatória.");

        return new EstrategiaQuestoes
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Nome = nome.Trim(),
            Versao = versao.Trim(),
            Ativa = false,
            CriadoEm = DateTime.UtcNow,
            AtualizadoEm = DateTime.UtcNow
        };
    }

    public GrupoEstrategia AdicionarGrupo(short numero, string nome, int totalQuestoes)
    {
        if (numero <= 0) throw new DomainException("GRUPO_INVALIDO", "Número do grupo deve ser maior que zero.");
        if (string.IsNullOrWhiteSpace(nome)) throw new DomainException("NOME_OBRIGATORIO", "Nome do grupo é obrigatório.");
        if (totalQuestoes < 0) throw new DomainException("QUANTIDADE_INVALIDA", "Total de questões não pode ser negativo.");
        if (Grupos.Any(g => g.Numero == numero)) throw new DomainException("GRUPO_DUPLICADO", "Já existe grupo com este número.");

        var grupo = new GrupoEstrategia(Guid.NewGuid(), Id, numero, nome.Trim(), totalQuestoes);
        Grupos.Add(grupo);
        AtualizadoEm = DateTime.UtcNow;
        return grupo;
    }

    public ItemEstrategia AdicionarItem(string disciplinaTexto, int ordemGlobal, int quantidadeQuestoes, Guid? disciplinaId = null, Dificuldade? dificuldade = null, bool noCiclo = false, int? ordemCiclo = null, Guid? grupoId = null)
    {
        if (string.IsNullOrWhiteSpace(disciplinaTexto)) throw new DomainException("DISCIPLINA_TEXTO_OBRIGATORIO", "Texto da disciplina é obrigatório.");
        if (ordemGlobal <= 0) throw new DomainException("ORDEM_INVALIDA", "Ordem global deve ser maior que zero.");
        if (quantidadeQuestoes < 0) throw new DomainException("QUANTIDADE_INVALIDA", "Quantidade de questões não pode ser negativa.");
        if (Itens.Any(i => i.OrdemGlobal == ordemGlobal)) throw new DomainException("ORDEM_DUPLICADA", "Já existe item com esta ordem global.");

        var item = new ItemEstrategia(Guid.NewGuid(), Id, grupoId, disciplinaId, disciplinaTexto.Trim(), (short)ordemGlobal, quantidadeQuestoes, dificuldade, noCiclo, ordemCiclo);
        Itens.Add(item);
        AtualizadoEm = DateTime.UtcNow;
        return item;
    }

    public void Ativar()
    {
        Ativa = true;
        AtualizadoEm = DateTime.UtcNow;
        RegistrarEvento(new EstrategiaQuestoesAtivada(Id, UsuarioId));
    }

    public void Desativar()
    {
        Ativa = false;
        AtualizadoEm = DateTime.UtcNow;
    }

    public int TotalQuestoes => Itens.Sum(i => i.QuantidadeQuestoes);

    protected override bool Equals(Entity other) => other is EstrategiaQuestoes e && e.Id == Id;
}

public sealed class GrupoEstrategia : Entity
{
    public Guid Id { get; private set; }
    public Guid EstrategiaId { get; private set; }
    public short Numero { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public int TotalQuestoes { get; private set; }

    private GrupoEstrategia() { }

    internal GrupoEstrategia(Guid id, Guid estrategiaId, short numero, string nome, int totalQuestoes)
    {
        Id = id;
        EstrategiaId = estrategiaId;
        Numero = numero;
        Nome = nome;
        TotalQuestoes = totalQuestoes;
    }

    protected override bool Equals(Entity other) => other is GrupoEstrategia g && g.Id == Id;
}

public sealed class ItemEstrategia : Entity
{
    public Guid Id { get; private set; }
    public Guid EstrategiaId { get; private set; }
    public Guid? GrupoId { get; private set; }
    public Guid? DisciplinaId { get; private set; }
    public string DisciplinaTexto { get; private set; } = string.Empty;
    public short OrdemGlobal { get; private set; }
    public int QuantidadeQuestoes { get; private set; }
    public Dificuldade? Dificuldade { get; private set; }
    public bool NoCiclo { get; private set; }
    public int? OrdemCiclo { get; private set; }

    private ItemEstrategia() { }

    internal ItemEstrategia(Guid id, Guid estrategiaId, Guid? grupoId, Guid? disciplinaId, string disciplinaTexto, short ordemGlobal, int quantidadeQuestoes, Dificuldade? dificuldade, bool noCiclo, int? ordemCiclo)
    {
        Id = id;
        EstrategiaId = estrategiaId;
        GrupoId = grupoId;
        DisciplinaId = disciplinaId;
        DisciplinaTexto = disciplinaTexto;
        OrdemGlobal = ordemGlobal;
        QuantidadeQuestoes = quantidadeQuestoes;
        Dificuldade = dificuldade;
        NoCiclo = noCiclo;
        OrdemCiclo = ordemCiclo;
    }

    protected override bool Equals(Entity other) => other is ItemEstrategia i && i.Id == Id;
}

/// <summary>Domain Service: totais por grupo e geral (RN-PE-06..08).</summary>
public static class CalculadoraEstrategiaQuestoes
{
    public static int TotalGeral(IEnumerable<ItemEstrategia> itens) => itens.Sum(i => i.QuantidadeQuestoes);

    public static IReadOnlyDictionary<Guid, int> TotalPorGrupo(IEnumerable<ItemEstrategia> itens)
        => itens.Where(i => i.GrupoId.HasValue).GroupBy(i => i.GrupoId!.Value).ToDictionary(g => g.Key, g => g.Sum(i => i.QuantidadeQuestoes));
}
