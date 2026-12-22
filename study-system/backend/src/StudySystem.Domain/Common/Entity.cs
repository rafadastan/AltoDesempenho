namespace StudySystem.Domain.Common;

/// <summary>Marca uma entidade do domínio.</summary>
public abstract class Entity
{
    public override bool Equals(object? obj)
    {
        if (obj is not Entity other || other.GetType() != GetType()) return false;
        return Equals(other);
    }

    protected abstract bool Equals(Entity other);
    public override int GetHashCode() => base.GetHashCode();
}

/// <summary>Raiz de agregado: publica eventos de domínio e garante consistência do agregado.</summary>
public abstract class AggregateRoot : Entity
{
    private readonly List<IDomainEvent> _eventos = new();

    public IReadOnlyCollection<IDomainEvent> EventosDominio => _eventos.AsReadOnly();

    protected void RegistrarEvento(IDomainEvent evento) => _eventos.Add(evento);

    public void LimparEventos() => _eventos.Clear();
}

/// <summary>Contrato base de eventos de domínio (in-process no MVP).</summary>
public interface IDomainEvent
{
    Guid EventoId { get; }
    DateTime OcorridoEm { get; }
}

public abstract record DomainEvent : IDomainEvent
{
    public Guid EventoId { get; } = Guid.NewGuid();
    public DateTime OcorridoEm { get; } = DateTime.UtcNow;
}

/// <summary>Value Object: igualdade estrutural, imutável.</summary>
public abstract class ValueObject
{
    protected abstract IEnumerable<object?> GetEqualityComponents();

    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != GetType()) return false;
        return GetEqualityComponents().SequenceEqual(((ValueObject)obj).GetEqualityComponents());
    }

    public override int GetHashCode()
        => GetEqualityComponents().Aggregate(0, (hash, component) => HashCode.Combine(hash, component));
}

/// <summary>Exceção de violação de regra de negócio/invariante do domínio.</summary>
public class DomainException : Exception
{
    public string Codigo { get; }

    public DomainException(string codigo, string mensagem) : base(mensagem)
    {
        Codigo = codigo;
    }
}
