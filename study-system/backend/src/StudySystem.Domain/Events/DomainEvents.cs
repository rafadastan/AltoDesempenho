using StudySystem.Domain.Common;
using StudySystem.Domain.Enums;

namespace StudySystem.Domain.Events;

public sealed record UsuarioRegistrado(Guid UsuarioId, string Email) : DomainEvent;
public sealed record EmailConfirmado(Guid UsuarioId, string Email) : DomainEvent;
public sealed record ContaBloqueada(Guid UsuarioId) : DomainEvent;
public sealed record RefreshTokenRotacionado(Guid UsuarioId) : DomainEvent;

public sealed record PlanoEstudoPublicado(Guid PlanoEstudoId, Guid UsuarioId) : DomainEvent;
public sealed record EstrategiaQuestoesAtivada(Guid EstrategiaId, Guid UsuarioId) : DomainEvent;
public sealed record RegistroHorasSemanalSalvo(Guid RegistroId, Guid UsuarioId, decimal PercentualCumprimento) : DomainEvent;
public sealed record MetaSemanalNaoAtingida(Guid RegistroId, Guid UsuarioId, decimal PercentualCumprimento) : DomainEvent;
public sealed record DesempenhoTopicoAtualizado(Guid DesempenhoId, Guid UsuarioId) : DomainEvent;
public sealed record RegistroAulaSalvo(Guid RegistroAulaId, Guid UsuarioId) : DomainEvent;
public sealed record AulaConcluida(Guid RegistroAulaId, Guid UsuarioId) : DomainEvent;
public sealed record SimuladoRegistrado(Guid SimuladoId, Guid UsuarioId) : DomainEvent;
public sealed record ChecklistRevisaoAtualizado(Guid ChecklistId, Guid UsuarioId) : DomainEvent;
public sealed record ProgressoPDFAtualizado(Guid ProgressoId, Guid UsuarioId) : DomainEvent;
public sealed record MaterialCadastrado(Guid MaterialId, Guid UsuarioId) : DomainEvent;
public sealed record AnaliseMateriaRegistrada(Guid AnaliseId, Guid UsuarioId) : DomainEvent;
public sealed record SnapshotRaioXImportado(Guid SnapshotId, Guid UsuarioId) : DomainEvent;
public sealed record AliasPendenteRegistrado(Guid AliasPendenteId, Guid UsuarioId) : DomainEvent;
