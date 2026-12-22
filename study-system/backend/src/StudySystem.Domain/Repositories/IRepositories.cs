using StudySystem.Domain.Contexts.Acompanhamento;
using StudySystem.Domain.Contexts.Avaliacao;
using StudySystem.Domain.Contexts.ConteudoProgramatico;
using StudySystem.Domain.Contexts.IdentidadeAcesso;
using StudySystem.Domain.Contexts.MateriaisLeitura;
using StudySystem.Domain.Contexts.Planejamento;

namespace StudySystem.Domain.Repositories;

/// <summary>Contrato genérico de repositório de aggregate roots com escopo de tenant (PD-028).</summary>
public interface IRepositorio<T> where T : class
{
    Task<T?> ObterPorIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<T>> ListarAsync(CancellationToken ct = default);
    Task AdicionarAsync(T entidade, CancellationToken ct = default);
    void Atualizar(T entidade);
    void Remover(T entidade);
}

public interface IUnitOfWork
{
    Task<int> SalvarAlteracoesAsync(CancellationToken ct = default);
}

public interface IUsuarioRepository : IRepositorio<Usuario>
{
    Task<Usuario?> ObterPorUserNameAsync(string userName, CancellationToken ct = default);
    Task<Usuario?> ObterPorEmailAsync(string email, CancellationToken ct = default);
    Task<bool> ExisteUserNameAsync(string userName, CancellationToken ct = default);
    Task<bool> ExisteEmailAsync(string email, CancellationToken ct = default);
    Task<Usuario?> ObterPorRefreshTokenHashAsync(string tokenHash, CancellationToken ct = default);
}

public interface IDisciplinaRepository : IRepositorio<Disciplina>
{
    Task<Disciplina?> ObterPorNomeNormalizadoAsync(Guid usuarioId, string nomeNormalizado, CancellationToken ct = default);
    Task<Disciplina?> ObterPorSiglaAsync(Guid usuarioId, string sigla, CancellationToken ct = default);
    Task<IReadOnlyList<Disciplina>> ListarAtivasAsync(Guid usuarioId, CancellationToken ct = default);
}

public interface IAliasPendenteRepository : IRepositorio<AliasPendente>
{
    Task<IReadOnlyList<AliasPendente>> ListarPendentesAsync(Guid usuarioId, CancellationToken ct = default);
}

public interface ITopicoProgramaticoRepository : IRepositorio<TopicoProgramatico>
{
    Task<IReadOnlyList<TopicoProgramatico>> ListarPorDisciplinaAsync(Guid usuarioId, Guid disciplinaId, CancellationToken ct = default);
}

public interface ISnapshotRaioXRepository : IRepositorio<SnapshotRaioX>
{
    Task<IReadOnlyList<SnapshotRaioX>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default);
}

public interface IPlanoEstudoSemanalRepository : IRepositorio<PlanoEstudoSemanal>
{
    Task<PlanoEstudoSemanal?> ObterAtivoAsync(Guid usuarioId, CancellationToken ct = default);
    Task<IReadOnlyList<PlanoEstudoSemanal>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default);
}

public interface IEstrategiaQuestoesRepository : IRepositorio<EstrategiaQuestoes>
{
    Task<EstrategiaQuestoes?> ObterAtivaAsync(Guid usuarioId, CancellationToken ct = default);
    Task<IReadOnlyList<EstrategiaQuestoes>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default);
}

public interface IRegistroHorasSemanalRepository : IRepositorio<RegistroHorasSemanal>
{
    Task<IReadOnlyList<RegistroHorasSemanal>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default);
}

public interface IDesempenhoTopicoRepository : IRepositorio<DesempenhoTopico>
{
    Task<IReadOnlyList<DesempenhoTopico>> ListarPorDisciplinaAsync(Guid usuarioId, Guid disciplinaId, CancellationToken ct = default);
}

public interface IRegistroAulaRepository : IRepositorio<RegistroAula>
{
    Task<IReadOnlyList<RegistroAula>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default);
}

public interface ISimuladoRepository : IRepositorio<Simulado>
{
    Task<IReadOnlyList<Simulado>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default);
}

public interface IChecklistRevisaoSimuladoRepository : IRepositorio<ChecklistRevisaoSimulado>
{
    Task<IReadOnlyList<ChecklistRevisaoSimulado>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default);
}

public interface IMaterialEstudoRepository : IRepositorio<MaterialEstudo>
{
    Task<IReadOnlyList<MaterialEstudo>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default);
}

public interface IProgressoLeituraPDFRepository : IRepositorio<ProgressoLeituraPDF>
{
    Task<IReadOnlyList<ProgressoLeituraPDF>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default);
}

public interface IAnaliseMateriaRepository : IRepositorio<AnaliseMateria>
{
    Task<IReadOnlyList<AnaliseMateria>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default);
}
