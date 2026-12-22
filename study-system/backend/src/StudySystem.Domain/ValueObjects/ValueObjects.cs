using StudySystem.Domain.Common;

namespace StudySystem.Domain.ValueObjects;

/// <summary>
/// Percentual como fração decimal 0..1 (ex.: 0.5694 = 56,94%).
/// Preserva a semântica da planilha (percentuais armazenados como fração).
/// </summary>
public sealed class Percentual : ValueObject
{
    public decimal Valor { get; }

    private Percentual(decimal valor) => Valor = valor;

    public static Percentual Criar(decimal valor)
    {
        if (valor < 0m || valor > 1m)
            throw new DomainException("PERCENTUAL_INVALIDO", "Percentual deve estar entre 0 e 1.");
        return new Percentual(valor);
    }

    public static Percentual Zero => new(0m);
    public static Percentual Total => new(1m);

    /// <summary>Percentual em pontos (0..100) arredondado conforme precisão informada.</summary>
    public decimal EmPontos(int casas = 2) => Math.Round(Valor * 100m, casas, MidpointRounding.AwayFromZero);

    public decimal Arredondado(int casas = 4) => Math.Round(Valor, casas, MidpointRounding.AwayFromZero);

    public bool EhZero => Valor == 0m;
    public bool EhTotal => Valor == 1m;

    public static Percentual operator *(Percentual p, decimal fator) => Criar(Math.Round(p.Valor * fator, 6));

    public override string ToString() => (Valor * 100m).ToString("0.##") + "%";

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Valor;
    }
}

/// <summary>Duração de estudo em segundos (nunca hora do relógio).</summary>
public sealed class DuracaoEstudo : ValueObject, IComparable<DuracaoEstudo>
{
    public int Segundos { get; }

    private DuracaoEstudo(int segundos) => Segundos = segundos;

    public static DuracaoEstudo DeSegundos(int segundos)
    {
        if (segundos < 0) throw new DomainException("DURACAO_INVALIDA", "Duração não pode ser negativa.");
        return new DuracaoEstudo(segundos);
    }

    public static DuracaoEstudo DeHoras(decimal horas)
        => DeSegundos((int)Math.Round(horas * 3600m, MidpointRounding.AwayFromZero));

    public static DuracaoEstudo Zero => new(0);

    public decimal EmHoras => Math.Round(Segundos / 3600m, 4);

    public DuracaoEstudo Somar(DuracaoEstudo outra) => new(Segundos + outra.Segundos);
    public DuracaoEstudo Subtrair(DuracaoEstudo outra) => new(Segundos - outra.Segundos);

    public int CompareTo(DuracaoEstudo? other) => Segundos.CompareTo(other?.Segundos ?? 0);

    public override string ToString()
    {
        var h = Segundos / 3600;
        var m = (Segundos % 3600) / 60;
        return $"{h:00}h{m:00}";
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Segundos;
    }
}

/// <summary>
/// Texto de status livre validado (PD-012 e PD-025): até 60 caracteres, sem enum fechado.
/// Preserva exatamente a grafia original (contagem case-sensitive).
/// </summary>
public sealed class StatusTexto : ValueObject
{
    public const int TamanhoMaximo = 60;

    public string Valor { get; }

    private StatusTexto(string valor) => Valor = valor;

    public static StatusTexto? Criar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        if (valor.Length > TamanhoMaximo)
            throw new DomainException("STATUS_MUITO_LONGO", $"Status deve ter no máximo {TamanhoMaximo} caracteres.");
        return new StatusTexto(valor);
    }

    public bool EqualsExato(StatusTexto? outro) => outro is not null && string.Equals(Valor, outro.Valor, StringComparison.Ordinal);

    public override string ToString() => Valor;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Valor;
    }
}

/// <summary>Hash SHA-256 de arquivo (PD-030 - idempotência por usuário).</summary>
public sealed class HashArquivo : ValueObject
{
    public string Valor { get; }

    private HashArquivo(string valor) => Valor = valor;

    public static HashArquivo Criar(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new DomainException("HASH_INVALIDO", "Hash do arquivo é obrigatório.");
        var normalizado = valor.Trim().ToUpperInvariant();
        if (normalizado.Length != 64 || normalizado.Any(c => !Uri.IsHexDigit(c)))
            throw new DomainException("HASH_INVALIDO", "Hash SHA-256 deve ter 64 caracteres hexadecimais.");
        return new HashArquivo(normalizado);
    }

    public override string ToString() => Valor;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Valor;
    }
}
