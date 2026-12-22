using Microsoft.EntityFrameworkCore;
using StudySystem.Domain.Contexts.Acompanhamento;
using StudySystem.Domain.Contexts.Avaliacao;
using StudySystem.Domain.Contexts.ConteudoProgramatico;
using StudySystem.Domain.Contexts.IdentidadeAcesso;
using StudySystem.Domain.Contexts.MateriaisLeitura;
using StudySystem.Domain.Contexts.Planejamento;
using StudySystem.Domain.Repositories;
using StudySystem.Infrastructure.Persistence;

namespace StudySystem.Infrastructure.Repositories;

public class Repositorio<T> : IRepositorio<T> where T : class
{
    protected readonly AppDbContext Contexto;
    protected readonly DbSet<T> Conjunto;

    public Repositorio(AppDbContext contexto)
    {
        Contexto = contexto;
        Conjunto = contexto.Set<T>();
    }

    public virtual Task<T?> ObterPorIdAsync(Guid id, CancellationToken ct = default)
        => Conjunto.FirstOrDefaultAsync(e => EF.Property<Guid>(e, "Id") == id, ct);

    public virtual async Task<IReadOnlyList<T>> ListarAsync(CancellationToken ct = default)
        => await Conjunto.ToListAsync(ct);

    public virtual async Task AdicionarAsync(T entidade, CancellationToken ct = default)
        => await Conjunto.AddAsync(entidade, ct);

    public virtual void Atualizar(T entidade)
    {
        if (Contexto.Entry(entidade).State == EntityState.Detached)
            Conjunto.Update(entidade);
    }

    public virtual void Remover(T entidade) => Conjunto.Remove(entidade);
}

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _contexto;
    public UnitOfWork(AppDbContext contexto) => _contexto = contexto;
    public Task<int> SalvarAlteracoesAsync(CancellationToken ct = default) => _contexto.SaveChangesAsync(ct);
}

public sealed class UsuarioRepository : Repositorio<Usuario>, IUsuarioRepository
{
    public UsuarioRepository(AppDbContext contexto) : base(contexto) { }

    public Task<Usuario?> ObterPorUserNameAsync(string userName, CancellationToken ct = default)
    {
        var alvo = userName.Trim().ToLowerInvariant();
        return Conjunto.FirstOrDefaultAsync(u => u.UserName.ToLower() == alvo, ct);
    }

    public Task<Usuario?> ObterPorEmailAsync(string email, CancellationToken ct = default)
    {
        var alvo = email.Trim().ToLowerInvariant();
        return Conjunto.FirstOrDefaultAsync(u => u.Email.ToLower() == alvo, ct);
    }

    public Task<bool> ExisteUserNameAsync(string userName, CancellationToken ct = default)
    {
        var alvo = userName.Trim().ToLowerInvariant();
        return Conjunto.AnyAsync(u => u.UserName.ToLower() == alvo, ct);
    }

    public Task<bool> ExisteEmailAsync(string email, CancellationToken ct = default)
    {
        var alvo = email.Trim().ToLowerInvariant();
        return Conjunto.AnyAsync(u => u.Email.ToLower() == alvo, ct);
    }

    public Task<Usuario?> ObterPorRefreshTokenHashAsync(string tokenHash, CancellationToken ct = default)
        => Conjunto.FirstOrDefaultAsync(u => u.RefreshTokens.Any(r => r.TokenHash == tokenHash), ct);
}

public sealed class DisciplinaRepository : Repositorio<Disciplina>, IDisciplinaRepository
{
    public DisciplinaRepository(AppDbContext contexto) : base(contexto) { }

    public Task<Disciplina?> ObterPorNomeNormalizadoAsync(Guid usuarioId, string nomeNormalizado, CancellationToken ct = default)
        => Conjunto.FirstOrDefaultAsync(d => d.UsuarioId == usuarioId && d.NomeNormalizado == nomeNormalizado, ct);

    public Task<Disciplina?> ObterPorSiglaAsync(Guid usuarioId, string sigla, CancellationToken ct = default)
    {
        var alvo = sigla.Trim().ToUpperInvariant();
        return Conjunto.FirstOrDefaultAsync(d => d.UsuarioId == usuarioId && d.Sigla == alvo, ct);
    }

    public async Task<IReadOnlyList<Disciplina>> ListarAtivasAsync(Guid usuarioId, CancellationToken ct = default)
        => await Conjunto.Where(d => d.UsuarioId == usuarioId && d.Ativo).OrderBy(d => d.OrdemEstrategia ?? 99).ThenBy(d => d.Nome).ToListAsync(ct);
}

public sealed class AliasPendenteRepository : Repositorio<AliasPendente>, IAliasPendenteRepository
{
    public AliasPendenteRepository(AppDbContext contexto) : base(contexto) { }

    public async Task<IReadOnlyList<AliasPendente>> ListarPendentesAsync(Guid usuarioId, CancellationToken ct = default)
        => await Conjunto.Where(a => a.UsuarioId == usuarioId && a.Status == Domain.Enums.StatusAliasPendente.PENDENTE).OrderBy(a => a.CriadoEm).ToListAsync(ct);
}

public sealed class TopicoProgramaticoRepository : Repositorio<TopicoProgramatico>, ITopicoProgramaticoRepository
{
    public TopicoProgramaticoRepository(AppDbContext contexto) : base(contexto) { }

    public async Task<IReadOnlyList<TopicoProgramatico>> ListarPorDisciplinaAsync(Guid usuarioId, Guid disciplinaId, CancellationToken ct = default)
        => await Conjunto.Where(t => t.UsuarioId == usuarioId && t.DisciplinaId == disciplinaId).OrderBy(t => t.Ordem).ToListAsync(ct);
}

public sealed class SnapshotRaioXRepository : Repositorio<SnapshotRaioX>, ISnapshotRaioXRepository
{
    public SnapshotRaioXRepository(AppDbContext contexto) : base(contexto) { }

    public async Task<IReadOnlyList<SnapshotRaioX>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default)
        => await Conjunto.Where(s => s.UsuarioId == usuarioId).OrderByDescending(s => s.CriadoEm).ToListAsync(ct);
}

public sealed class PlanoEstudoSemanalRepository : Repositorio<PlanoEstudoSemanal>, IPlanoEstudoSemanalRepository
{
    public PlanoEstudoSemanalRepository(AppDbContext contexto) : base(contexto) { }

    public Task<PlanoEstudoSemanal?> ObterAtivoAsync(Guid usuarioId, CancellationToken ct = default)
        => Conjunto.FirstOrDefaultAsync(p => p.UsuarioId == usuarioId && p.Ativo, ct);

    public async Task<IReadOnlyList<PlanoEstudoSemanal>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default)
        => await Conjunto.Where(p => p.UsuarioId == usuarioId).OrderByDescending(p => p.CriadoEm).ToListAsync(ct);
}

public sealed class EstrategiaQuestoesRepository : Repositorio<EstrategiaQuestoes>, IEstrategiaQuestoesRepository
{
    public EstrategiaQuestoesRepository(AppDbContext contexto) : base(contexto) { }

    public Task<EstrategiaQuestoes?> ObterAtivaAsync(Guid usuarioId, CancellationToken ct = default)
        => Conjunto.FirstOrDefaultAsync(e => e.UsuarioId == usuarioId && e.Ativa, ct);

    public async Task<IReadOnlyList<EstrategiaQuestoes>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default)
        => await Conjunto.Where(e => e.UsuarioId == usuarioId).OrderByDescending(e => e.CriadoEm).ToListAsync(ct);
}

public sealed class RegistroHorasSemanalRepository : Repositorio<RegistroHorasSemanal>, IRegistroHorasSemanalRepository
{
    public RegistroHorasSemanalRepository(AppDbContext contexto) : base(contexto) { }

    public async Task<IReadOnlyList<RegistroHorasSemanal>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default)
        => await Conjunto.Where(r => r.UsuarioId == usuarioId).ToListAsync(ct);
}

public sealed class DesempenhoTopicoRepository : Repositorio<DesempenhoTopico>, IDesempenhoTopicoRepository
{
    public DesempenhoTopicoRepository(AppDbContext contexto) : base(contexto) { }

    public async Task<IReadOnlyList<DesempenhoTopico>> ListarPorDisciplinaAsync(Guid usuarioId, Guid disciplinaId, CancellationToken ct = default)
        => await Conjunto.Where(d => d.UsuarioId == usuarioId && d.DisciplinaId == disciplinaId).ToListAsync(ct);
}

public sealed class RegistroAulaRepository : Repositorio<RegistroAula>, IRegistroAulaRepository
{
    public RegistroAulaRepository(AppDbContext contexto) : base(contexto) { }

    public async Task<IReadOnlyList<RegistroAula>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default)
        => await Conjunto.Where(r => r.UsuarioId == usuarioId).ToListAsync(ct);
}

public sealed class SimuladoRepository : Repositorio<Simulado>, ISimuladoRepository
{
    public SimuladoRepository(AppDbContext contexto) : base(contexto) { }

    public async Task<IReadOnlyList<Simulado>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default)
        => await Conjunto.Where(s => s.UsuarioId == usuarioId).ToListAsync(ct);
}

public sealed class ChecklistRevisaoSimuladoRepository : Repositorio<ChecklistRevisaoSimulado>, IChecklistRevisaoSimuladoRepository
{
    public ChecklistRevisaoSimuladoRepository(AppDbContext contexto) : base(contexto) { }

    public async Task<IReadOnlyList<ChecklistRevisaoSimulado>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default)
        => await Conjunto.Where(c => c.UsuarioId == usuarioId).ToListAsync(ct);
}

public sealed class MaterialEstudoRepository : Repositorio<MaterialEstudo>, IMaterialEstudoRepository
{
    public MaterialEstudoRepository(AppDbContext contexto) : base(contexto) { }

    public async Task<IReadOnlyList<MaterialEstudo>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default)
        => await Conjunto.Where(m => m.UsuarioId == usuarioId).OrderBy(m => m.Titulo).ToListAsync(ct);
}

public sealed class ProgressoLeituraPDFRepository : Repositorio<ProgressoLeituraPDF>, IProgressoLeituraPDFRepository
{
    public ProgressoLeituraPDFRepository(AppDbContext contexto) : base(contexto) { }

    public async Task<IReadOnlyList<ProgressoLeituraPDF>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default)
        => await Conjunto.Where(p => p.UsuarioId == usuarioId).ToListAsync(ct);
}

public sealed class AnaliseMateriaRepository : Repositorio<AnaliseMateria>, IAnaliseMateriaRepository
{
    public AnaliseMateriaRepository(AppDbContext contexto) : base(contexto) { }

    public async Task<IReadOnlyList<AnaliseMateria>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default)
        => await Conjunto.Where(a => a.UsuarioId == usuarioId).ToListAsync(ct);
}
