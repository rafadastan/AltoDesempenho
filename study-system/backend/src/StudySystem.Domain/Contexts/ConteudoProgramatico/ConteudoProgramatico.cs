using StudySystem.Domain.Common;
using StudySystem.Domain.Events;
using StudySystem.Domain.Services;

namespace StudySystem.Domain.Contexts.ConteudoProgramatico;

/// <summary>
/// Aggregate Root: Disciplina (PD-027 - catálogo canônico por usuário + aliases explícitos).
/// "Matéria" e "disciplina" convergem para esta entidade.
/// </summary>
public sealed class Disciplina : AggregateRoot
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public string NomeNormalizado { get; private set; } = string.Empty;
    public string? Sigla { get; private set; }
    public short? OrdemEstrategia { get; private set; }
    public bool Ativo { get; private set; } = true;
    public Guid? OrigemImportacaoId { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    public List<DisciplinaAlias> Aliases { get; private set; } = new();

    private Disciplina() { }

    public static Disciplina Criar(Guid usuarioId, string nome, string? sigla = null, short? ordemEstrategia = null, Guid? origemImportacaoId = null)
    {
        if (usuarioId == Guid.Empty) throw new DomainException("TENANT_OBRIGATORIO", "UsuarioId é obrigatório.");
        var nomeLimpo = ValidarNome(nome);
        var disciplina = new Disciplina
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Nome = nomeLimpo,
            NomeNormalizado = NormalizadorTexto.Normalizar(nomeLimpo),
            OrdemEstrategia = ordemEstrategia,
            Ativo = true,
            OrigemImportacaoId = origemImportacaoId,
            CriadoEm = DateTime.UtcNow,
            AtualizadoEm = DateTime.UtcNow
        };
        disciplina.DefinirSigla(sigla);
        return disciplina;
    }

    public void AtualizarNome(string nome)
    {
        var nomeLimpo = ValidarNome(nome);
        Nome = nomeLimpo;
        NomeNormalizado = NormalizadorTexto.Normalizar(nomeLimpo);
        AtualizadoEm = DateTime.UtcNow;
    }

    public void DefinirSigla(string? sigla)
    {
        if (string.IsNullOrWhiteSpace(sigla))
        {
            Sigla = null;
            return;
        }
        var valor = sigla.Trim().ToUpperInvariant();
        if (valor.Length > 10) throw new DomainException("SIGLA_INVALIDA", "Sigla deve ter até 10 caracteres.");
        Sigla = valor;
        AtualizadoEm = DateTime.UtcNow;
    }

    public void DefinirOrdemEstrategia(short? ordem)
    {
        if (ordem is < 1 or > 10)
            throw new DomainException("ORDEM_ESTRATEGIA_INVALIDA", "Ordem da estratégia deve estar entre 1 e 10.");
        OrdemEstrategia = ordem;
        AtualizadoEm = DateTime.UtcNow;
    }

    /// <summary>Soft delete: disciplina com histórico nunca é excluída fisicamente.</summary>
    public void Desativar()
    {
        Ativo = false;
        AtualizadoEm = DateTime.UtcNow;
    }

    public DisciplinaAlias AdicionarAlias(string alias, string origem, bool confirmadoPorUsuario = true)
    {
        if (string.IsNullOrWhiteSpace(alias)) throw new DomainException("ALIAS_INVALIDO", "Alias é obrigatório.");
        var normalizado = NormalizadorTexto.Normalizar(alias);
        if (Aliases.Any(a => a.AliasNormalizado == normalizado))
            throw new DomainException("ALIAS_DUPLICADO", "Alias já cadastrado para esta disciplina.");
        var novo = new DisciplinaAlias(Guid.NewGuid(), UsuarioId, Id, alias.Trim(), normalizado, origem, confirmadoPorUsuario, DateTime.UtcNow);
        Aliases.Add(novo);
        AtualizadoEm = DateTime.UtcNow;
        return novo;
    }

    private static string ValidarNome(string nome)
    {
        var valor = nome?.Trim() ?? string.Empty;
        if (valor.Length == 0) throw new DomainException("NOME_OBRIGATORIO", "Nome da disciplina é obrigatório.");
        if (valor.Length > 200) throw new DomainException("NOME_MUITO_LONGO", "Nome da disciplina deve ter até 200 caracteres.");
        return valor;
    }

    protected override bool Equals(Entity other) => other is Disciplina d && d.Id == Id;
}

/// <summary>Entidade filha: alias explícito de disciplina (PD-027).</summary>
public sealed class DisciplinaAlias : Entity
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public Guid DisciplinaId { get; private set; }
    public string Alias { get; private set; } = string.Empty;
    public string AliasNormalizado { get; private set; } = string.Empty;
    public string Origem { get; private set; } = string.Empty;
    public bool ConfirmadoPorUsuario { get; private set; }
    public DateTime CriadoEm { get; private set; }

    private DisciplinaAlias() { }

    internal DisciplinaAlias(Guid id, Guid usuarioId, Guid disciplinaId, string alias, string aliasNormalizado, string origem, bool confirmadoPorUsuario, DateTime criadoEm)
    {
        Id = id;
        UsuarioId = usuarioId;
        DisciplinaId = disciplinaId;
        Alias = alias;
        AliasNormalizado = aliasNormalizado;
        Origem = origem;
        ConfirmadoPorUsuario = confirmadoPorUsuario;
        CriadoEm = criadoEm;
    }

    protected override bool Equals(Entity other) => other is DisciplinaAlias a && a.Id == Id;
}

/// <summary>
/// Fila de revisão de aliases (PD-027): grafias não reconhecidas pelo catálogo + aliases.
/// Preserva o texto original e não bloqueia a importação.
/// </summary>
public sealed class AliasPendente : AggregateRoot
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public Guid? ImportacaoId { get; private set; }
    public string AbaOrigem { get; private set; } = string.Empty;
    public string? CelulaOrigem { get; private set; }
    public string TextoOriginal { get; private set; } = string.Empty;
    public string TextoNormalizado { get; private set; } = string.Empty;
    public Guid? DisciplinaSugeridaId { get; private set; }
    public Enums.StatusAliasPendente Status { get; private set; } = Enums.StatusAliasPendente.PENDENTE;
    public Guid? DisciplinaConfirmadaId { get; private set; }
    public DateTime? ResolvidoEm { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    private AliasPendente() { }

    public static AliasPendente Registrar(Guid usuarioId, Guid? importacaoId, string abaOrigem, string? celulaOrigem, string textoOriginal, Guid? disciplinaSugeridaId = null)
    {
        if (usuarioId == Guid.Empty) throw new DomainException("TENANT_OBRIGATORIO", "UsuarioId é obrigatório.");
        if (string.IsNullOrWhiteSpace(textoOriginal)) throw new DomainException("TEXTO_OBRIGATORIO", "Texto original é obrigatório.");
        if (textoOriginal.Length > 250) throw new DomainException("TEXTO_MUITO_LONGO", "Texto original deve ter até 250 caracteres.");

        var item = new AliasPendente
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            ImportacaoId = importacaoId,
            AbaOrigem = abaOrigem?.Trim() ?? string.Empty,
            CelulaOrigem = celulaOrigem,
            TextoOriginal = textoOriginal,
            TextoNormalizado = NormalizadorTexto.Normalizar(textoOriginal),
            DisciplinaSugeridaId = disciplinaSugeridaId,
            Status = Enums.StatusAliasPendente.PENDENTE,
            CriadoEm = DateTime.UtcNow,
            AtualizadoEm = DateTime.UtcNow
        };
        item.RegistrarEvento(new AliasPendenteRegistrado(item.Id, usuarioId));
        return item;
    }

    public void Confirmar(Guid disciplinaId, DateTime agora)
    {
        if (Status != Enums.StatusAliasPendente.PENDENTE)
            throw new DomainException("ALIAS_JA_RESOLVIDO", "Alias pendente já foi resolvido.");
        if (disciplinaId == Guid.Empty) throw new DomainException("DISCIPLINA_OBRIGATORIA", "Disciplina confirmada é obrigatória.");
        DisciplinaConfirmadaId = disciplinaId;
        Status = Enums.StatusAliasPendente.CONFIRMADO;
        ResolvidoEm = agora;
        AtualizadoEm = agora;
    }

    public void Ignorar(DateTime agora)
    {
        if (Status != Enums.StatusAliasPendente.PENDENTE)
            throw new DomainException("ALIAS_JA_RESOLVIDO", "Alias pendente já foi resolvido.");
        Status = Enums.StatusAliasPendente.IGNORADO;
        ResolvidoEm = agora;
        AtualizadoEm = agora;
    }

    protected override bool Equals(Entity other) => other is AliasPendente a && a.Id == Id;
}

/// <summary>Aggregate Root: TopicoProgramatico (catálogo de tópicos por disciplina).</summary>
public sealed class TopicoProgramatico : AggregateRoot
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public Guid DisciplinaId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public string NomeNormalizado { get; private set; } = string.Empty;
    public short Ordem { get; private set; }
    public bool Ativo { get; private set; } = true;
    public Guid? OrigemImportacaoId { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    private TopicoProgramatico() { }

    public static TopicoProgramatico Criar(Guid usuarioId, Guid disciplinaId, string nome, short ordem, Guid? origemImportacaoId = null)
    {
        if (usuarioId == Guid.Empty) throw new DomainException("TENANT_OBRIGATORIO", "UsuarioId é obrigatório.");
        if (disciplinaId == Guid.Empty) throw new DomainException("DISCIPLINA_OBRIGATORIA", "Disciplina é obrigatória.");
        var nomeLimpo = ValidarNome(nome);
        if (ordem <= 0) throw new DomainException("ORDEM_INVALIDA", "Ordem deve ser maior que zero.");

        return new TopicoProgramatico
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            DisciplinaId = disciplinaId,
            Nome = nomeLimpo,
            NomeNormalizado = NormalizadorTexto.Normalizar(nomeLimpo),
            Ordem = ordem,
            Ativo = true,
            OrigemImportacaoId = origemImportacaoId,
            CriadoEm = DateTime.UtcNow,
            AtualizadoEm = DateTime.UtcNow
        };
    }

    public void Renomear(string nome)
    {
        Nome = ValidarNome(nome);
        NomeNormalizado = NormalizadorTexto.Normalizar(Nome);
        AtualizadoEm = DateTime.UtcNow;
    }

    public void Reordenar(short ordem)
    {
        if (ordem <= 0) throw new DomainException("ORDEM_INVALIDA", "Ordem deve ser maior que zero.");
        Ordem = ordem;
        AtualizadoEm = DateTime.UtcNow;
    }

    public void Desativar()
    {
        Ativo = false;
        AtualizadoEm = DateTime.UtcNow;
    }

    private static string ValidarNome(string nome)
    {
        var valor = nome?.Trim() ?? string.Empty;
        if (valor.Length == 0) throw new DomainException("NOME_OBRIGATORIO", "Nome do tópico é obrigatório.");
        if (valor.Length > 300) throw new DomainException("NOME_MUITO_LONGO", "Nome do tópico deve ter até 300 caracteres.");
        return valor;
    }

    protected override bool Equals(Entity other) => other is TopicoProgramatico t && t.Id == Id;
}
