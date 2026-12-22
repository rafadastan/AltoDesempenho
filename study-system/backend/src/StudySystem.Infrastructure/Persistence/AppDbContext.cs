using Microsoft.EntityFrameworkCore;
using StudySystem.Application.Common;
using StudySystem.Domain.Contexts.Acompanhamento;
using StudySystem.Domain.Contexts.Avaliacao;
using StudySystem.Domain.Contexts.ConteudoProgramatico;
using StudySystem.Domain.Contexts.IdentidadeAcesso;
using StudySystem.Domain.Contexts.MateriaisLeitura;
using StudySystem.Domain.Contexts.Planejamento;

namespace StudySystem.Infrastructure.Persistence;

/// <summary>
/// DbContext único com isolamento multi-tenant via Global Query Filter (PD-028).
/// Todas as entidades de domínio possuem UsuarioId; o filtro usa TenantId (definido por requisição).
/// </summary>
public sealed class AppDbContext : DbContext
{
    private readonly ITenantContext? _tenant;

    /// <summary>Tenant da requisição atual. Nulo = sem tenant (nenhuma linha de domínio é visível).</summary>
    public Guid? TenantId { get; set; }

    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext? tenant = null) : base(options)
    {
        _tenant = tenant;
        TenantId = tenant?.UsuarioId;
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Disciplina> Disciplinas => Set<Disciplina>();
    public DbSet<AliasPendente> AliasesPendentes => Set<AliasPendente>();
    public DbSet<TopicoProgramatico> TopicosProgramaticos => Set<TopicoProgramatico>();
    public DbSet<SnapshotRaioX> SnapshotsRaioX => Set<SnapshotRaioX>();
    public DbSet<PlanoEstudoSemanal> PlanosEstudoSemanal => Set<PlanoEstudoSemanal>();
    public DbSet<EstrategiaQuestoes> EstrategiasQuestoes => Set<EstrategiaQuestoes>();
    public DbSet<RegistroHorasSemanal> RegistrosHorasSemanal => Set<RegistroHorasSemanal>();
    public DbSet<DesempenhoTopico> DesempenhosTopico => Set<DesempenhoTopico>();
    public DbSet<RegistroAula> RegistrosAula => Set<RegistroAula>();
    public DbSet<Simulado> Simulados => Set<Simulado>();
    public DbSet<ChecklistRevisaoSimulado> ChecklistsRevisaoSimulado => Set<ChecklistRevisaoSimulado>();
    public DbSet<MaterialEstudo> MateriaisEstudo => Set<MaterialEstudo>();
    public DbSet<ProgressoLeituraPDF> ProgressosLeituraPdf => Set<ProgressoLeituraPDF>();
    public DbSet<AnaliseMateria> AnalisesMateria => Set<AnaliseMateria>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        ConfigurarIdentidade(b);
        ConfigurarConteudo(b);
        ConfigurarPlanejamento(b);
        ConfigurarAcompanhamento(b);
        ConfigurarAvaliacao(b);
        ConfigurarMateriais(b);

        // Global Query Filters (PD-028) — entidades de domínio com UsuarioId.
        b.Entity<Disciplina>().HasQueryFilter(e => TenantId != null && e.UsuarioId == TenantId);
        b.Entity<AliasPendente>().HasQueryFilter(e => TenantId != null && e.UsuarioId == TenantId);
        b.Entity<TopicoProgramatico>().HasQueryFilter(e => TenantId != null && e.UsuarioId == TenantId);
        b.Entity<SnapshotRaioX>().HasQueryFilter(e => TenantId != null && e.UsuarioId == TenantId);
        b.Entity<PlanoEstudoSemanal>().HasQueryFilter(e => TenantId != null && e.UsuarioId == TenantId);
        b.Entity<EstrategiaQuestoes>().HasQueryFilter(e => TenantId != null && e.UsuarioId == TenantId);
        b.Entity<RegistroHorasSemanal>().HasQueryFilter(e => TenantId != null && e.UsuarioId == TenantId);
        b.Entity<DesempenhoTopico>().HasQueryFilter(e => TenantId != null && e.UsuarioId == TenantId);
        b.Entity<RegistroAula>().HasQueryFilter(e => TenantId != null && e.UsuarioId == TenantId);
        b.Entity<Simulado>().HasQueryFilter(e => TenantId != null && e.UsuarioId == TenantId);
        b.Entity<ChecklistRevisaoSimulado>().HasQueryFilter(e => TenantId != null && e.UsuarioId == TenantId);
        b.Entity<MaterialEstudo>().HasQueryFilter(e => TenantId != null && e.UsuarioId == TenantId);
        b.Entity<ProgressoLeituraPDF>().HasQueryFilter(e => TenantId != null && e.UsuarioId == TenantId);
        b.Entity<AnaliseMateria>().HasQueryFilter(e => TenantId != null && e.UsuarioId == TenantId);
    }

    private static void ConfigurarIdentidade(ModelBuilder b)
    {
        b.Entity<Usuario>(e =>
        {
            e.ToTable("usuarios");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(120).IsRequired();
            e.Property(x => x.UserName).HasColumnName("user_name").HasMaxLength(60).IsRequired();
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(180).IsRequired();
            e.Property(x => x.EmailConfirmed).HasColumnName("email_confirmed");
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(500);
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ConsentimentoLgpdEm).HasColumnName("consentimento_lgpd_em");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.UserName).IsUnique().HasDatabaseName("ux_usuarios_user_name");
            e.HasIndex(x => x.Email).IsUnique().HasDatabaseName("ux_usuarios_email");
            e.Ignore(x => x.EventosDominio);

            e.OwnsMany(x => x.CodigosVerificacao, c =>
            {
                c.ToTable("codigos_verificacao_email");
                c.WithOwner().HasForeignKey(x => x.UsuarioId);
                c.HasKey(x => x.Id);
                c.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
                c.Property(x => x.UsuarioId).HasColumnName("usuario_id");
                c.Property(x => x.CodigoHash).HasColumnName("codigo_hash").HasMaxLength(200).IsRequired();
                c.Property(x => x.ExpiraEm).HasColumnName("expira_em");
                c.Property(x => x.Tentativas).HasColumnName("tentativas");
                c.Property(x => x.UsadoEm).HasColumnName("usado_em");
                c.Property(x => x.InvalidadoEm).HasColumnName("invalidado_em");
                c.Property(x => x.CriadoEm).HasColumnName("criado_em");
                c.HasIndex(x => new { x.UsuarioId, x.CriadoEm });
            });

            e.OwnsMany(x => x.RefreshTokens, c =>
            {
                c.ToTable("refresh_tokens");
                c.WithOwner().HasForeignKey(x => x.UsuarioId);
                c.HasKey(x => x.Id);
                c.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
                c.Property(x => x.UsuarioId).HasColumnName("usuario_id");
                c.Property(x => x.TokenHash).HasColumnName("token_hash").HasMaxLength(200).IsRequired();
                c.Property(x => x.ExpiraEm).HasColumnName("expira_em");
                c.Property(x => x.RevogadoEm).HasColumnName("revogado_em");
                c.Property(x => x.SubstituidoPorId).HasColumnName("substituido_por_id");
                c.Property(x => x.CriadoEm).HasColumnName("criado_em");
                c.HasIndex(x => x.TokenHash).IsUnique().HasDatabaseName("ux_refresh_tokens_hash");
            });

            e.OwnsMany(x => x.LoginsExternos, c =>
            {
                c.ToTable("usuarios_logins_externos");
                c.WithOwner().HasForeignKey(x => x.UsuarioId);
                c.HasKey(x => x.Id);
                c.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
                c.Property(x => x.UsuarioId).HasColumnName("usuario_id");
                c.Property(x => x.Provedor).HasColumnName("provedor").HasConversion<string>().HasMaxLength(20);
                c.Property(x => x.ProvedorUserId).HasColumnName("provedor_user_id").HasMaxLength(200).IsRequired();
                c.Property(x => x.EmailProvedor).HasColumnName("email_provedor").HasMaxLength(180);
                c.Property(x => x.CriadoEm).HasColumnName("criado_em");
                c.HasIndex(x => new { x.Provedor, x.ProvedorUserId }).IsUnique().HasDatabaseName("ux_logins_externos_provedor");
            });
        });
    }

    private static void ConfigurarConteudo(ModelBuilder b)
    {
        b.Entity<Disciplina>(e =>
        {
            e.ToTable("disciplinas");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UsuarioId).HasColumnName("usuario_id").IsRequired();
            e.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(200).IsRequired();
            e.Property(x => x.NomeNormalizado).HasColumnName("nome_normalizado").HasMaxLength(200).IsRequired();
            e.Property(x => x.Sigla).HasColumnName("sigla").HasMaxLength(10);
            e.Property(x => x.OrdemEstrategia).HasColumnName("ordem_estrategia");
            e.Property(x => x.Ativo).HasColumnName("ativo");
            e.Property(x => x.OrigemImportacaoId).HasColumnName("origem_importacao_id");
            e.Property(x => x.CriadoEm).HasColumnName("criado_em");
            e.Property(x => x.AtualizadoEm).HasColumnName("atualizado_em");
            e.HasIndex(x => new { x.UsuarioId, x.NomeNormalizado }).IsUnique().HasDatabaseName("ux_disciplinas_usuario_nome");
            e.Ignore(x => x.EventosDominio);

            e.OwnsMany(x => x.Aliases, c =>
            {
                c.ToTable("disciplinas_alias");
                c.WithOwner().HasForeignKey(x => x.DisciplinaId);
                c.HasKey(x => x.Id);
                c.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
                c.Property(x => x.UsuarioId).HasColumnName("usuario_id");
                c.Property(x => x.DisciplinaId).HasColumnName("disciplina_id");
                c.Property(x => x.Alias).HasColumnName("alias").HasMaxLength(200).IsRequired();
                c.Property(x => x.AliasNormalizado).HasColumnName("alias_normalizado").HasMaxLength(200).IsRequired();
                c.Property(x => x.Origem).HasColumnName("origem").HasMaxLength(50).IsRequired();
                c.Property(x => x.ConfirmadoPorUsuario).HasColumnName("confirmado_por_usuario");
                c.Property(x => x.CriadoEm).HasColumnName("criado_em");
                c.HasIndex(x => new { x.UsuarioId, x.AliasNormalizado }).IsUnique().HasDatabaseName("ux_disciplinas_alias_usuario_alias");
            });
        });

        b.Entity<AliasPendente>(e =>
        {
            e.ToTable("aliases_pendentes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UsuarioId).HasColumnName("usuario_id").IsRequired();
            e.Property(x => x.ImportacaoId).HasColumnName("importacao_id");
            e.Property(x => x.AbaOrigem).HasColumnName("aba_origem").HasMaxLength(100);
            e.Property(x => x.CelulaOrigem).HasColumnName("celula_origem").HasMaxLength(20);
            e.Property(x => x.TextoOriginal).HasColumnName("texto_original").HasMaxLength(250).IsRequired();
            e.Property(x => x.TextoNormalizado).HasColumnName("texto_normalizado").HasMaxLength(250).IsRequired();
            e.Property(x => x.DisciplinaSugeridaId).HasColumnName("disciplina_sugerida_id");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.DisciplinaConfirmadaId).HasColumnName("disciplina_confirmada_id");
            e.Property(x => x.ResolvidoEm).HasColumnName("resolvido_em");
            e.Property(x => x.CriadoEm).HasColumnName("criado_em");
            e.Property(x => x.AtualizadoEm).HasColumnName("atualizado_em");
            e.Ignore(x => x.EventosDominio);
        });

        b.Entity<TopicoProgramatico>(e =>
        {
            e.ToTable("topicos_programaticos");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UsuarioId).HasColumnName("usuario_id").IsRequired();
            e.Property(x => x.DisciplinaId).HasColumnName("disciplina_id").IsRequired();
            e.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(300).IsRequired();
            e.Property(x => x.NomeNormalizado).HasColumnName("nome_normalizado").HasMaxLength(300).IsRequired();
            e.Property(x => x.Ordem).HasColumnName("ordem");
            e.Property(x => x.Ativo).HasColumnName("ativo");
            e.Property(x => x.OrigemImportacaoId).HasColumnName("origem_importacao_id");
            e.Property(x => x.CriadoEm).HasColumnName("criado_em");
            e.Property(x => x.AtualizadoEm).HasColumnName("atualizado_em");
            e.HasIndex(x => new { x.UsuarioId, x.DisciplinaId, x.NomeNormalizado }).IsUnique().HasDatabaseName("ux_topicos_usuario_disciplina_nome");
            e.Ignore(x => x.EventosDominio);
        });

        b.Entity<SnapshotRaioX>(e =>
        {
            e.ToTable("snapshots_raio_x");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UsuarioId).HasColumnName("usuario_id").IsRequired();
            e.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(200).IsRequired();
            e.Property(x => x.Descricao).HasColumnName("descricao");
            e.Property(x => x.Origem).HasColumnName("origem").HasMaxLength(200);
            e.Property(x => x.DataReferencia).HasColumnName("data_referencia");
            e.Property(x => x.OrigemImportacaoId).HasColumnName("origem_importacao_id");
            e.Property(x => x.CriadoEm).HasColumnName("criado_em");
            e.Property(x => x.AtualizadoEm).HasColumnName("atualizado_em");
            e.Ignore(x => x.EventosDominio);

            e.OwnsMany(x => x.Itens, c =>
            {
                c.ToTable("itens_raio_x");
                c.WithOwner().HasForeignKey(x => x.SnapshotId);
                c.HasKey(x => x.Id);
                c.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
                c.Property(x => x.SnapshotId).HasColumnName("snapshot_id");
                c.Property(x => x.DisciplinaId).HasColumnName("disciplina_id");
                c.Property(x => x.DisciplinaTexto).HasColumnName("disciplina_texto").HasMaxLength(200).IsRequired();
                c.Property(x => x.Ordem).HasColumnName("ordem");
                c.Property(x => x.TopicoId).HasColumnName("topico_id");
                c.Property(x => x.TopicoTexto).HasColumnName("topico_texto").HasMaxLength(300).IsRequired();
                c.Property(x => x.Quantidade).HasColumnName("quantidade");
                c.Property(x => x.Percentual).HasColumnName("percentual").HasPrecision(9, 4);
                c.Property(x => x.PercentualAcumulado).HasColumnName("percentual_acumulado").HasPrecision(9, 4);
                c.Property(x => x.RevisaoTexto).HasColumnName("revisao_texto").HasMaxLength(200);
                c.Property(x => x.RevisaoData).HasColumnName("revisao_data");
                c.Property(x => x.CriadoEm).HasColumnName("criado_em");
                c.Property(x => x.AtualizadoEm).HasColumnName("atualizado_em");
            });
        });
    }

    private static void ConfigurarPlanejamento(ModelBuilder b)
    {
        b.Entity<PlanoEstudoSemanal>(e =>
        {
            e.ToTable("planos_estudo_semanal");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UsuarioId).HasColumnName("usuario_id").IsRequired();
            e.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(200).IsRequired();
            e.Property(x => x.MetaSemanalSegundos).HasColumnName("meta_semanal_segundos");
            e.Property(x => x.MetaSemanalSnapshotSegundos).HasColumnName("meta_semanal_snapshot_segundos");
            e.Property(x => x.MetasDiariasInformadas).HasColumnName("metas_diarias_informadas");
            e.Property(x => x.CargaGradeSegundos).HasColumnName("carga_grade_segundos");
            e.Property(x => x.DivergenciaMetaCarga).HasColumnName("divergencia_meta_carga");
            e.Property(x => x.Ativo).HasColumnName("ativo");
            e.Property(x => x.Historico).HasColumnName("historico");
            e.Property(x => x.OrigemImportacaoId).HasColumnName("origem_importacao_id");
            e.Property(x => x.CriadoEm).HasColumnName("criado_em");
            e.Property(x => x.AtualizadoEm).HasColumnName("atualizado_em");
            e.HasIndex(x => new { x.UsuarioId, x.Nome }).IsUnique().HasDatabaseName("ux_planos_usuario_nome");
            e.Ignore(x => x.EventosDominio);

            e.OwnsMany(x => x.MetasDias, c =>
            {
                c.ToTable("planos_metas_dia");
                c.WithOwner().HasForeignKey(x => x.PlanoId);
                c.HasKey(x => x.Id);
                c.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
                c.Property(x => x.PlanoId).HasColumnName("plano_id");
                c.Property(x => x.DiaSemana).HasColumnName("dia_semana");
                c.Property(x => x.MetaSegundos).HasColumnName("meta_segundos");
            });

            e.OwnsMany(x => x.BlocosHorario, c =>
            {
                c.ToTable("planos_blocos_horario");
                c.WithOwner().HasForeignKey(x => x.PlanoId);
                c.HasKey(x => x.Id);
                c.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
                c.Property(x => x.PlanoId).HasColumnName("plano_id");
                c.Property(x => x.DiaSemana).HasColumnName("dia_semana");
                c.Property(x => x.HoraInicio).HasColumnName("hora_inicio");
                c.Property(x => x.HoraFim).HasColumnName("hora_fim");
                c.Property(x => x.TipoAtividade).HasColumnName("tipo_atividade").HasConversion<string>().HasMaxLength(20);
                c.Property(x => x.DisciplinaId).HasColumnName("disciplina_id");
                c.Property(x => x.Descricao).HasColumnName("descricao").HasMaxLength(200);
                c.Property(x => x.Ordem).HasColumnName("ordem");
            });

            e.OwnsMany(x => x.BlocosFoco, c =>
            {
                c.ToTable("planos_blocos_foco");
                c.WithOwner().HasForeignKey(x => x.PlanoId);
                c.HasKey(x => x.Id);
                c.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
                c.Property(x => x.PlanoId).HasColumnName("plano_id");
                c.Property(x => x.Origem).HasColumnName("origem").HasConversion<string>().HasMaxLength(30);
                c.Property(x => x.Ordem).HasColumnName("ordem");
                c.Property(x => x.DisciplinaTexto).HasColumnName("disciplina_texto").HasMaxLength(200).IsRequired();
                c.Property(x => x.Carga).HasColumnName("carga").HasMaxLength(50);
                c.Property(x => x.QuantidadeBlocos).HasColumnName("quantidade_blocos");
                c.Property(x => x.DuracaoBlocoMinutos).HasColumnName("duracao_bloco_minutos");
                c.Property(x => x.DisciplinaId).HasColumnName("disciplina_id");
            });
        });

        b.Entity<EstrategiaQuestoes>(e =>
        {
            e.ToTable("estrategias_questoes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UsuarioId).HasColumnName("usuario_id").IsRequired();
            e.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(200).IsRequired();
            e.Property(x => x.Versao).HasColumnName("versao").HasMaxLength(50).IsRequired();
            e.Property(x => x.Ativa).HasColumnName("ativa");
            e.Property(x => x.CriadoEm).HasColumnName("criado_em");
            e.Property(x => x.AtualizadoEm).HasColumnName("atualizado_em");
            e.HasIndex(x => new { x.UsuarioId, x.Versao }).IsUnique().HasDatabaseName("ux_estrategias_usuario_versao");
            e.HasIndex(x => new { x.UsuarioId, x.Nome }).IsUnique().HasDatabaseName("ux_estrategias_usuario_nome");
            e.Ignore(x => x.EventosDominio);

            e.OwnsMany(x => x.Grupos, c =>
            {
                c.ToTable("estrategias_grupos");
                c.WithOwner().HasForeignKey(x => x.EstrategiaId);
                c.HasKey(x => x.Id);
                c.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
                c.Property(x => x.EstrategiaId).HasColumnName("estrategia_id");
                c.Property(x => x.Numero).HasColumnName("numero");
                c.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(200).IsRequired();
                c.Property(x => x.TotalQuestoes).HasColumnName("total_questoes");
            });

            e.OwnsMany(x => x.Itens, c =>
            {
                c.ToTable("estrategias_itens");
                c.WithOwner().HasForeignKey(x => x.EstrategiaId);
                c.HasKey(x => x.Id);
                c.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
                c.Property(x => x.EstrategiaId).HasColumnName("estrategia_id");
                c.Property(x => x.GrupoId).HasColumnName("grupo_id");
                c.Property(x => x.DisciplinaId).HasColumnName("disciplina_id");
                c.Property(x => x.DisciplinaTexto).HasColumnName("disciplina_texto").HasMaxLength(200).IsRequired();
                c.Property(x => x.OrdemGlobal).HasColumnName("ordem_global");
                c.Property(x => x.QuantidadeQuestoes).HasColumnName("quantidade_questoes");
                c.Property(x => x.Dificuldade).HasColumnName("dificuldade").HasConversion<string>().HasMaxLength(10);
                c.Property(x => x.NoCiclo).HasColumnName("no_ciclo");
                c.Property(x => x.OrdemCiclo).HasColumnName("ordem_ciclo");
                c.HasIndex(x => new { x.EstrategiaId, x.OrdemGlobal }).IsUnique().HasDatabaseName("ux_estrategias_itens_ordem");
            });
        });
    }

    private static void ConfigurarAcompanhamento(ModelBuilder b)
    {
        b.Entity<RegistroHorasSemanal>(e =>
        {
            e.ToTable("registros_horas_semanal");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UsuarioId).HasColumnName("usuario_id").IsRequired();
            e.Property(x => x.PeriodoSemana).HasColumnName("periodo_semana").HasMaxLength(30).IsRequired();
            e.Property(x => x.Ano).HasColumnName("ano");
            e.Property(x => x.MetaSemanalSnapshotSegundos).HasColumnName("meta_semanal_snapshot_segundos");
            e.Property(x => x.CriadoEm).HasColumnName("criado_em");
            e.Property(x => x.AtualizadoEm).HasColumnName("atualizado_em");
            e.HasIndex(x => new { x.UsuarioId, x.Ano, x.PeriodoSemana }).IsUnique().HasDatabaseName("ux_horas_usuario_ano_periodo");
            e.Ignore(x => x.EventosDominio);
            e.Ignore(x => x.HorasCumpridasSegundos);
            e.Ignore(x => x.PercentualCumprimento);
            e.Ignore(x => x.AlertaMeta);

            e.OwnsMany(x => x.Dias, c =>
            {
                c.ToTable("registros_horas_dia");
                c.WithOwner().HasForeignKey(x => x.RegistroSemanalId);
                c.HasKey(x => x.Id);
                c.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
                c.Property(x => x.RegistroSemanalId).HasColumnName("registro_semanal_id");
                c.Property(x => x.DiaSemana).HasColumnName("dia_semana");
                c.Property(x => x.DuracaoSegundos).HasColumnName("duracao_segundos");
                c.HasIndex(x => new { x.RegistroSemanalId, x.DiaSemana }).IsUnique().HasDatabaseName("ux_horas_dia_registro_dia");
            });
        });

        b.Entity<DesempenhoTopico>(e =>
        {
            e.ToTable("desempenhos_topico");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UsuarioId).HasColumnName("usuario_id").IsRequired();
            e.Property(x => x.TopicoId).HasColumnName("topico_id").IsRequired();
            e.Property(x => x.DisciplinaId).HasColumnName("disciplina_id").IsRequired();
            e.Property(x => x.StatusTexto).HasColumnName("status_texto").HasMaxLength(60);
            e.Property(x => x.TotalQuestoes).HasColumnName("total_questoes");
            e.Property(x => x.Certas).HasColumnName("certas");
            e.Property(x => x.Erradas).HasColumnName("erradas");
            e.Property(x => x.Brancas).HasColumnName("brancas");
            e.Property(x => x.CriadoEm).HasColumnName("criado_em");
            e.Property(x => x.AtualizadoEm).HasColumnName("atualizado_em");
            e.HasIndex(x => new { x.UsuarioId, x.TopicoId }).IsUnique().HasDatabaseName("ux_desempenhos_usuario_topico");
            e.Ignore(x => x.EventosDominio);
            e.Ignore(x => x.Rendimento);
            e.Ignore(x => x.AlertaRendimentoBaixo);

            e.OwnsMany(x => x.Revisoes, c =>
            {
                c.ToTable("topicos_revisoes");
                c.WithOwner().HasForeignKey(x => x.DesempenhoTopicoId);
                c.HasKey(x => x.Id);
                c.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
                c.Property(x => x.DesempenhoTopicoId).HasColumnName("desempenho_topico_id");
                c.Property(x => x.Numero).HasColumnName("numero");
                c.Property(x => x.Concluida).HasColumnName("concluida");
                c.Property(x => x.Data).HasColumnName("data");
                c.HasIndex(x => new { x.DesempenhoTopicoId, x.Numero }).IsUnique().HasDatabaseName("ux_revisoes_desempenho_numero");
            });
        });

        b.Entity<RegistroAula>(e =>
        {
            e.ToTable("registros_aula");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UsuarioId).HasColumnName("usuario_id").IsRequired();
            e.Property(x => x.Data).HasColumnName("data").IsRequired();
            e.Property(x => x.DiaOriginal).HasColumnName("dia_original").HasMaxLength(50);
            e.Property(x => x.VideoAulaSegundos).HasColumnName("video_aula_segundos");
            e.Property(x => x.TotalAulaSegundos).HasColumnName("total_aula_segundos");
            e.Property(x => x.Questoes).HasColumnName("questoes");
            e.Property(x => x.PontosLiquidos).HasColumnName("pontos_liquidos").HasPrecision(10, 2);
            e.Property(x => x.HorasLiquidas).HasColumnName("horas_liquidas").HasPrecision(10, 2);
            e.Property(x => x.HorasEstudadas).HasColumnName("horas_estudadas").HasPrecision(10, 2);
            e.Property(x => x.CriadoEm).HasColumnName("criado_em");
            e.Property(x => x.AtualizadoEm).HasColumnName("atualizado_em");
            e.HasIndex(x => new { x.UsuarioId, x.Data }).IsUnique().HasDatabaseName("ux_aulas_usuario_data");
            e.Ignore(x => x.EventosDominio);
            e.Ignore(x => x.Concluido);
            e.Ignore(x => x.RepoAulaSegundos);
        });
    }

    private static void ConfigurarAvaliacao(ModelBuilder b)
    {
        b.Entity<Simulado>(e =>
        {
            e.ToTable("simulados");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UsuarioId).HasColumnName("usuario_id").IsRequired();
            e.Property(x => x.Titulo).HasColumnName("titulo").HasMaxLength(200).IsRequired();
            e.Property(x => x.Data).HasColumnName("data");
            e.Property(x => x.OrigemImportacaoId).HasColumnName("origem_importacao_id");
            e.Property(x => x.CriadoEm).HasColumnName("criado_em");
            e.Property(x => x.AtualizadoEm).HasColumnName("atualizado_em");
            e.Ignore(x => x.EventosDominio);
            e.Ignore(x => x.TotalQuestoes);
            e.Ignore(x => x.TotalCertas);
            e.Ignore(x => x.TotalErradas);
            e.Ignore(x => x.TotalEmBranco);
            e.Ignore(x => x.RendimentoTotal);
            e.Ignore(x => x.NivelTotal);

            e.OwnsMany(x => x.Resultados, c =>
            {
                c.ToTable("simulados_resultados");
                c.WithOwner().HasForeignKey(x => x.SimuladoId);
                c.HasKey(x => x.Id);
                c.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
                c.Property(x => x.SimuladoId).HasColumnName("simulado_id");
                c.Property(x => x.Ordem).HasColumnName("ordem");
                c.Property(x => x.DisciplinaId).HasColumnName("disciplina_id");
                c.Property(x => x.DisciplinaTexto).HasColumnName("disciplina_texto").HasMaxLength(200).IsRequired();
                c.Property(x => x.TotalQuestoes).HasColumnName("total_questoes");
                c.Property(x => x.Certas).HasColumnName("certas");
                c.Property(x => x.Erradas).HasColumnName("erradas");
                c.Property(x => x.EmBranco).HasColumnName("em_branco");
                c.Property(x => x.Rendimento).HasColumnName("rendimento").HasPrecision(9, 4);
                c.Property(x => x.Nivel).HasColumnName("nivel").HasConversion<string>().HasMaxLength(10);
                c.Property(x => x.UsarExcecaoLimite51).HasColumnName("usar_excecao_limite51");
            });
        });

        b.Entity<ChecklistRevisaoSimulado>(e =>
        {
            e.ToTable("checklists_revisao_simulado");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UsuarioId).HasColumnName("usuario_id").IsRequired();
            e.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(200).IsRequired();
            e.Property(x => x.Observacao).HasColumnName("observacao").HasMaxLength(500);
            e.Property(x => x.CriadoEm).HasColumnName("criado_em");
            e.Property(x => x.AtualizadoEm).HasColumnName("atualizado_em");
            e.Ignore(x => x.EventosDominio);

            e.OwnsMany(x => x.Itens, c =>
            {
                c.ToTable("checklists_itens");
                c.WithOwner().HasForeignKey(x => x.ChecklistId);
                c.HasKey(x => x.Id);
                c.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
                c.Property(x => x.ChecklistId).HasColumnName("checklist_id");
                c.Property(x => x.Ordem).HasColumnName("ordem");
                c.Property(x => x.DisciplinaId).HasColumnName("disciplina_id");
                c.Property(x => x.DisciplinaTexto).HasColumnName("disciplina_texto").HasMaxLength(200).IsRequired();
                c.Property(x => x.TopicoId).HasColumnName("topico_id");
                c.Property(x => x.TopicoTexto).HasColumnName("topico_texto").HasMaxLength(300).IsRequired();
                c.Property(x => x.StatusTexto).HasColumnName("status_texto").HasMaxLength(60);
                c.Property(x => x.Observacao).HasColumnName("observacao").HasMaxLength(500);
            });
        });
    }

    private static void ConfigurarMateriais(ModelBuilder b)
    {
        b.Entity<MaterialEstudo>(e =>
        {
            e.ToTable("materiais_estudo");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UsuarioId).HasColumnName("usuario_id").IsRequired();
            e.Property(x => x.DisciplinaId).HasColumnName("disciplina_id");
            e.Property(x => x.DisciplinaTexto).HasColumnName("disciplina_texto").HasMaxLength(400);
            e.Property(x => x.Tipo).HasColumnName("tipo").HasMaxLength(100).IsRequired();
            e.Property(x => x.Titulo).HasColumnName("titulo").HasMaxLength(400).IsRequired();
            e.Property(x => x.AutorProfessor).HasColumnName("autor_professor").HasMaxLength(200);
            e.Property(x => x.Editora).HasColumnName("editora").HasMaxLength(200);
            e.Property(x => x.Ano).HasColumnName("ano");
            e.Property(x => x.CriadoEm).HasColumnName("criado_em");
            e.Property(x => x.AtualizadoEm).HasColumnName("atualizado_em");
            e.Ignore(x => x.EventosDominio);
        });

        b.Entity<ProgressoLeituraPDF>(e =>
        {
            e.ToTable("progressos_leitura_pdf");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UsuarioId).HasColumnName("usuario_id").IsRequired();
            e.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(200).IsRequired();
            e.Property(x => x.OrigemImportacaoId).HasColumnName("origem_importacao_id");
            e.Property(x => x.CriadoEm).HasColumnName("criado_em");
            e.Property(x => x.AtualizadoEm).HasColumnName("atualizado_em");
            e.HasIndex(x => new { x.UsuarioId, x.Nome }).IsUnique().HasDatabaseName("ux_progressos_pdf_usuario_nome");
            e.Ignore(x => x.EventosDominio);
            e.Ignore(x => x.IndicadorTotalQueFaltamLegado);
            e.Ignore(x => x.IndicadorPendentesReais);

            e.OwnsMany(x => x.Itens, c =>
            {
                c.ToTable("progressos_leitura_pdf_itens");
                c.WithOwner().HasForeignKey(x => x.ProgressoId);
                c.HasKey(x => x.Id);
                c.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
                c.Property(x => x.ProgressoId).HasColumnName("progresso_id");
                c.Property(x => x.Ordem).HasColumnName("ordem");
                c.Property(x => x.DisciplinaId).HasColumnName("disciplina_id");
                c.Property(x => x.DisciplinaTexto).HasColumnName("disciplina_texto").HasMaxLength(200).IsRequired();
                c.Property(x => x.TotalPDFs).HasColumnName("total_pdfs");
                c.Property(x => x.Lidos).HasColumnName("lidos");
                c.Property(x => x.UltimaLeitura).HasColumnName("ultima_leitura");
                c.Property(x => x.PendentesImportado).HasColumnName("pendentes_importado");
                c.Ignore(x => x.Pendentes);
                c.Ignore(x => x.Progresso);
                c.Ignore(x => x.HaDivergenciaPendentes);
            });
        });

        b.Entity<AnaliseMateria>(e =>
        {
            e.ToTable("analises_materia");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UsuarioId).HasColumnName("usuario_id").IsRequired();
            e.Property(x => x.TemaPDF).HasColumnName("tema_pdf").HasMaxLength(300).IsRequired();
            e.Property(x => x.DisciplinaId).HasColumnName("disciplina_id");
            e.Property(x => x.DisciplinaTexto).HasColumnName("disciplina_texto").HasMaxLength(200).IsRequired();
            e.Property(x => x.DataInicio).HasColumnName("data_inicio");
            e.Property(x => x.DataTermino).HasColumnName("data_termino");
            e.Property(x => x.StatusTexto).HasColumnName("status_texto").HasMaxLength(60);
            e.Property(x => x.UltimaRevisao).HasColumnName("ultima_revisao");
            e.Property(x => x.Observacoes).HasColumnName("observacoes");
            e.Property(x => x.CriadoEm).HasColumnName("criado_em");
            e.Property(x => x.AtualizadoEm).HasColumnName("atualizado_em");
            e.Ignore(x => x.EventosDominio);
        });
    }
}
