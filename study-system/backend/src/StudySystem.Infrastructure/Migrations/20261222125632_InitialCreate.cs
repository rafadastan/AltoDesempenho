using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudySystem.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "aliases_pendentes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    importacao_id = table.Column<Guid>(type: "uuid", nullable: true),
                    aba_origem = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    celula_origem = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    texto_original = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    texto_normalizado = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    disciplina_sugerida_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    disciplina_confirmada_id = table.Column<Guid>(type: "uuid", nullable: true),
                    resolvido_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_aliases_pendentes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "analises_materia",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tema_pdf = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    disciplina_id = table.Column<Guid>(type: "uuid", nullable: true),
                    disciplina_texto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    data_inicio = table.Column<DateOnly>(type: "date", nullable: true),
                    data_termino = table.Column<DateOnly>(type: "date", nullable: true),
                    status_texto = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    ultima_revisao = table.Column<DateOnly>(type: "date", nullable: true),
                    observacoes = table.Column<string>(type: "text", nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_analises_materia", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "checklists_revisao_simulado",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    observacao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_checklists_revisao_simulado", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "desempenhos_topico",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    topico_id = table.Column<Guid>(type: "uuid", nullable: false),
                    disciplina_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status_texto = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    total_questoes = table.Column<int>(type: "integer", nullable: false),
                    certas = table.Column<int>(type: "integer", nullable: false),
                    erradas = table.Column<int>(type: "integer", nullable: false),
                    brancas = table.Column<int>(type: "integer", nullable: false),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_desempenhos_topico", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "disciplinas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    nome_normalizado = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    sigla = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    ordem_estrategia = table.Column<short>(type: "smallint", nullable: true),
                    ativo = table.Column<bool>(type: "boolean", nullable: false),
                    origem_importacao_id = table.Column<Guid>(type: "uuid", nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_disciplinas", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "estrategias_questoes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    versao = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ativa = table.Column<bool>(type: "boolean", nullable: false),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_estrategias_questoes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "materiais_estudo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    disciplina_id = table.Column<Guid>(type: "uuid", nullable: true),
                    disciplina_texto = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    tipo = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    titulo = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    autor_professor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    editora = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ano = table.Column<short>(type: "smallint", nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_materiais_estudo", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "planos_estudo_semanal",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    meta_semanal_segundos = table.Column<int>(type: "integer", nullable: false),
                    meta_semanal_snapshot_segundos = table.Column<int>(type: "integer", nullable: true),
                    metas_diarias_informadas = table.Column<int>(type: "integer", nullable: true),
                    carga_grade_segundos = table.Column<int>(type: "integer", nullable: false),
                    divergencia_meta_carga = table.Column<bool>(type: "boolean", nullable: false),
                    ativo = table.Column<bool>(type: "boolean", nullable: false),
                    historico = table.Column<bool>(type: "boolean", nullable: false),
                    origem_importacao_id = table.Column<Guid>(type: "uuid", nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_planos_estudo_semanal", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "progressos_leitura_pdf",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    origem_importacao_id = table.Column<Guid>(type: "uuid", nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_progressos_leitura_pdf", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "registros_aula",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    data = table.Column<DateOnly>(type: "date", nullable: false),
                    dia_original = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    video_aula_segundos = table.Column<int>(type: "integer", nullable: false),
                    total_aula_segundos = table.Column<int>(type: "integer", nullable: false),
                    questoes = table.Column<int>(type: "integer", nullable: true),
                    pontos_liquidos = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    horas_liquidas = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    horas_estudadas = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_registros_aula", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "registros_horas_semanal",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    periodo_semana = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ano = table.Column<short>(type: "smallint", nullable: false),
                    meta_semanal_snapshot_segundos = table.Column<int>(type: "integer", nullable: false),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_registros_horas_semanal", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "simulados",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    titulo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    data = table.Column<DateOnly>(type: "date", nullable: true),
                    origem_importacao_id = table.Column<Guid>(type: "uuid", nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_simulados", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "snapshots_raio_x",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    descricao = table.Column<string>(type: "text", nullable: true),
                    origem = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    data_referencia = table.Column<DateOnly>(type: "date", nullable: true),
                    origem_importacao_id = table.Column<Guid>(type: "uuid", nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_snapshots_raio_x", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "topicos_programaticos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    disciplina_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    nome_normalizado = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    ordem = table.Column<short>(type: "smallint", nullable: false),
                    ativo = table.Column<bool>(type: "boolean", nullable: false),
                    origem_importacao_id = table.Column<Guid>(type: "uuid", nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_topicos_programaticos", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "usuarios",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    user_name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    email = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    email_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    password_hash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    consentimento_lgpd_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuarios", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "checklists_itens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    checklist_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ordem = table.Column<short>(type: "smallint", nullable: false),
                    disciplina_id = table.Column<Guid>(type: "uuid", nullable: true),
                    disciplina_texto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    topico_id = table.Column<Guid>(type: "uuid", nullable: true),
                    topico_texto = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    status_texto = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    observacao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_checklists_itens", x => x.id);
                    table.ForeignKey(
                        name: "FK_checklists_itens_checklists_revisao_simulado_checklist_id",
                        column: x => x.checklist_id,
                        principalTable: "checklists_revisao_simulado",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "topicos_revisoes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    desempenho_topico_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<short>(type: "smallint", nullable: false),
                    concluida = table.Column<bool>(type: "boolean", nullable: false),
                    data = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_topicos_revisoes", x => x.id);
                    table.ForeignKey(
                        name: "FK_topicos_revisoes_desempenhos_topico_desempenho_topico_id",
                        column: x => x.desempenho_topico_id,
                        principalTable: "desempenhos_topico",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "disciplinas_alias",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    disciplina_id = table.Column<Guid>(type: "uuid", nullable: false),
                    alias = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    alias_normalizado = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    origem = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    confirmado_por_usuario = table.Column<bool>(type: "boolean", nullable: false),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_disciplinas_alias", x => x.id);
                    table.ForeignKey(
                        name: "FK_disciplinas_alias_disciplinas_disciplina_id",
                        column: x => x.disciplina_id,
                        principalTable: "disciplinas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "estrategias_grupos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    estrategia_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<short>(type: "smallint", nullable: false),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    total_questoes = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_estrategias_grupos", x => x.id);
                    table.ForeignKey(
                        name: "FK_estrategias_grupos_estrategias_questoes_estrategia_id",
                        column: x => x.estrategia_id,
                        principalTable: "estrategias_questoes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "estrategias_itens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    estrategia_id = table.Column<Guid>(type: "uuid", nullable: false),
                    grupo_id = table.Column<Guid>(type: "uuid", nullable: true),
                    disciplina_id = table.Column<Guid>(type: "uuid", nullable: true),
                    disciplina_texto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ordem_global = table.Column<short>(type: "smallint", nullable: false),
                    quantidade_questoes = table.Column<int>(type: "integer", nullable: false),
                    dificuldade = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    no_ciclo = table.Column<bool>(type: "boolean", nullable: false),
                    ordem_ciclo = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_estrategias_itens", x => x.id);
                    table.ForeignKey(
                        name: "FK_estrategias_itens_estrategias_questoes_estrategia_id",
                        column: x => x.estrategia_id,
                        principalTable: "estrategias_questoes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "planos_blocos_foco",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    plano_id = table.Column<Guid>(type: "uuid", nullable: false),
                    origem = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ordem = table.Column<short>(type: "smallint", nullable: false),
                    disciplina_texto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    carga = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    quantidade_blocos = table.Column<int>(type: "integer", nullable: true),
                    duracao_bloco_minutos = table.Column<int>(type: "integer", nullable: true),
                    disciplina_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_planos_blocos_foco", x => x.id);
                    table.ForeignKey(
                        name: "FK_planos_blocos_foco_planos_estudo_semanal_plano_id",
                        column: x => x.plano_id,
                        principalTable: "planos_estudo_semanal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "planos_blocos_horario",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    plano_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dia_semana = table.Column<short>(type: "smallint", nullable: false),
                    hora_inicio = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    hora_fim = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    tipo_atividade = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    disciplina_id = table.Column<Guid>(type: "uuid", nullable: true),
                    descricao = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ordem = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_planos_blocos_horario", x => x.id);
                    table.ForeignKey(
                        name: "FK_planos_blocos_horario_planos_estudo_semanal_plano_id",
                        column: x => x.plano_id,
                        principalTable: "planos_estudo_semanal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "planos_metas_dia",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    plano_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dia_semana = table.Column<short>(type: "smallint", nullable: false),
                    meta_segundos = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_planos_metas_dia", x => x.id);
                    table.ForeignKey(
                        name: "FK_planos_metas_dia_planos_estudo_semanal_plano_id",
                        column: x => x.plano_id,
                        principalTable: "planos_estudo_semanal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "progressos_leitura_pdf_itens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    progresso_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ordem = table.Column<short>(type: "smallint", nullable: false),
                    disciplina_id = table.Column<Guid>(type: "uuid", nullable: true),
                    disciplina_texto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    total_pdfs = table.Column<int>(type: "integer", nullable: false),
                    lidos = table.Column<int>(type: "integer", nullable: false),
                    ultima_leitura = table.Column<DateOnly>(type: "date", nullable: true),
                    pendentes_importado = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_progressos_leitura_pdf_itens", x => x.id);
                    table.ForeignKey(
                        name: "FK_progressos_leitura_pdf_itens_progressos_leitura_pdf_progres~",
                        column: x => x.progresso_id,
                        principalTable: "progressos_leitura_pdf",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "registros_horas_dia",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    registro_semanal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dia_semana = table.Column<short>(type: "smallint", nullable: false),
                    duracao_segundos = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_registros_horas_dia", x => x.id);
                    table.ForeignKey(
                        name: "FK_registros_horas_dia_registros_horas_semanal_registro_semana~",
                        column: x => x.registro_semanal_id,
                        principalTable: "registros_horas_semanal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "simulados_resultados",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    simulado_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ordem = table.Column<short>(type: "smallint", nullable: false),
                    disciplina_id = table.Column<Guid>(type: "uuid", nullable: true),
                    disciplina_texto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    total_questoes = table.Column<int>(type: "integer", nullable: false),
                    certas = table.Column<int>(type: "integer", nullable: false),
                    erradas = table.Column<int>(type: "integer", nullable: false),
                    em_branco = table.Column<int>(type: "integer", nullable: false),
                    rendimento = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: true),
                    nivel = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    usar_excecao_limite51 = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_simulados_resultados", x => x.id);
                    table.ForeignKey(
                        name: "FK_simulados_resultados_simulados_simulado_id",
                        column: x => x.simulado_id,
                        principalTable: "simulados",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "itens_raio_x",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    snapshot_id = table.Column<Guid>(type: "uuid", nullable: false),
                    disciplina_id = table.Column<Guid>(type: "uuid", nullable: true),
                    disciplina_texto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ordem = table.Column<short>(type: "smallint", nullable: false),
                    topico_id = table.Column<Guid>(type: "uuid", nullable: true),
                    topico_texto = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    quantidade = table.Column<int>(type: "integer", nullable: true),
                    percentual = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: true),
                    percentual_acumulado = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: true),
                    revisao_texto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    revisao_data = table.Column<DateOnly>(type: "date", nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_itens_raio_x", x => x.id);
                    table.ForeignKey(
                        name: "FK_itens_raio_x_snapshots_raio_x_snapshot_id",
                        column: x => x.snapshot_id,
                        principalTable: "snapshots_raio_x",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "codigos_verificacao_email",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo_hash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    expira_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    tentativas = table.Column<int>(type: "integer", nullable: false),
                    usado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    invalidado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_codigos_verificacao_email", x => x.id);
                    table.ForeignKey(
                        name: "FK_codigos_verificacao_email_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    expira_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    revogado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    substituido_por_id = table.Column<Guid>(type: "uuid", nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refresh_tokens", x => x.id);
                    table.ForeignKey(
                        name: "FK_refresh_tokens_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "usuarios_logins_externos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    provedor = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    provedor_user_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    email_provedor = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuarios_logins_externos", x => x.id);
                    table.ForeignKey(
                        name: "FK_usuarios_logins_externos_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_checklists_itens_checklist_id",
                table: "checklists_itens",
                column: "checklist_id");

            migrationBuilder.CreateIndex(
                name: "IX_codigos_verificacao_email_usuario_id_criado_em",
                table: "codigos_verificacao_email",
                columns: new[] { "usuario_id", "criado_em" });

            migrationBuilder.CreateIndex(
                name: "ux_desempenhos_usuario_topico",
                table: "desempenhos_topico",
                columns: new[] { "usuario_id", "topico_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_disciplinas_usuario_nome",
                table: "disciplinas",
                columns: new[] { "usuario_id", "nome_normalizado" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_disciplinas_alias_disciplina_id",
                table: "disciplinas_alias",
                column: "disciplina_id");

            migrationBuilder.CreateIndex(
                name: "ux_disciplinas_alias_usuario_alias",
                table: "disciplinas_alias",
                columns: new[] { "usuario_id", "alias_normalizado" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_estrategias_grupos_estrategia_id",
                table: "estrategias_grupos",
                column: "estrategia_id");

            migrationBuilder.CreateIndex(
                name: "ux_estrategias_itens_ordem",
                table: "estrategias_itens",
                columns: new[] { "estrategia_id", "ordem_global" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_estrategias_usuario_nome",
                table: "estrategias_questoes",
                columns: new[] { "usuario_id", "nome" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_estrategias_usuario_versao",
                table: "estrategias_questoes",
                columns: new[] { "usuario_id", "versao" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_itens_raio_x_snapshot_id",
                table: "itens_raio_x",
                column: "snapshot_id");

            migrationBuilder.CreateIndex(
                name: "IX_planos_blocos_foco_plano_id",
                table: "planos_blocos_foco",
                column: "plano_id");

            migrationBuilder.CreateIndex(
                name: "IX_planos_blocos_horario_plano_id",
                table: "planos_blocos_horario",
                column: "plano_id");

            migrationBuilder.CreateIndex(
                name: "ux_planos_usuario_nome",
                table: "planos_estudo_semanal",
                columns: new[] { "usuario_id", "nome" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_planos_metas_dia_plano_id",
                table: "planos_metas_dia",
                column: "plano_id");

            migrationBuilder.CreateIndex(
                name: "ux_progressos_pdf_usuario_nome",
                table: "progressos_leitura_pdf",
                columns: new[] { "usuario_id", "nome" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_progressos_leitura_pdf_itens_progresso_id",
                table: "progressos_leitura_pdf_itens",
                column: "progresso_id");

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_usuario_id",
                table: "refresh_tokens",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ux_refresh_tokens_hash",
                table: "refresh_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_aulas_usuario_data",
                table: "registros_aula",
                columns: new[] { "usuario_id", "data" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_horas_dia_registro_dia",
                table: "registros_horas_dia",
                columns: new[] { "registro_semanal_id", "dia_semana" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_horas_usuario_ano_periodo",
                table: "registros_horas_semanal",
                columns: new[] { "usuario_id", "ano", "periodo_semana" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_simulados_resultados_simulado_id",
                table: "simulados_resultados",
                column: "simulado_id");

            migrationBuilder.CreateIndex(
                name: "ux_topicos_usuario_disciplina_nome",
                table: "topicos_programaticos",
                columns: new[] { "usuario_id", "disciplina_id", "nome_normalizado" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_revisoes_desempenho_numero",
                table: "topicos_revisoes",
                columns: new[] { "desempenho_topico_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_usuarios_email",
                table: "usuarios",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_usuarios_user_name",
                table: "usuarios",
                column: "user_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_logins_externos_usuario_id",
                table: "usuarios_logins_externos",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ux_logins_externos_provedor",
                table: "usuarios_logins_externos",
                columns: new[] { "provedor", "provedor_user_id" },
                unique: true);

            // RLS multi-tenant (PD-028): políticas por usuario_id via app.current_usuario_id.
            migrationBuilder.Sql("""
                DO $$
                DECLARE t text;
                BEGIN
                  FOREACH t IN ARRAY ARRAY[
                    'aliases_pendentes','analises_materia','checklists_revisao_simulado','desempenhos_topico',
                    'disciplinas','disciplinas_alias','estrategias_questoes','materiais_estudo',
                    'planos_estudo_semanal','progressos_leitura_pdf','registros_aula','registros_horas_semanal',
                    'simulados','snapshots_raio_x','topicos_programaticos'
                  ] LOOP
                    EXECUTE format('ALTER TABLE %I ENABLE ROW LEVEL SECURITY', t);
                    EXECUTE format('ALTER TABLE %I FORCE ROW LEVEL SECURITY', t);
                    EXECUTE format('DROP POLICY IF EXISTS tenant_isolation ON %I', t);
                    EXECUTE format('CREATE POLICY tenant_isolation ON %I USING (usuario_id = NULLIF(current_setting(''app.current_usuario_id'', true), '''')::uuid) WITH CHECK (usuario_id = NULLIF(current_setting(''app.current_usuario_id'', true), '''')::uuid)', t);
                  END LOOP;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "aliases_pendentes");

            migrationBuilder.DropTable(
                name: "analises_materia");

            migrationBuilder.DropTable(
                name: "checklists_itens");

            migrationBuilder.DropTable(
                name: "codigos_verificacao_email");

            migrationBuilder.DropTable(
                name: "disciplinas_alias");

            migrationBuilder.DropTable(
                name: "estrategias_grupos");

            migrationBuilder.DropTable(
                name: "estrategias_itens");

            migrationBuilder.DropTable(
                name: "itens_raio_x");

            migrationBuilder.DropTable(
                name: "materiais_estudo");

            migrationBuilder.DropTable(
                name: "planos_blocos_foco");

            migrationBuilder.DropTable(
                name: "planos_blocos_horario");

            migrationBuilder.DropTable(
                name: "planos_metas_dia");

            migrationBuilder.DropTable(
                name: "progressos_leitura_pdf_itens");

            migrationBuilder.DropTable(
                name: "refresh_tokens");

            migrationBuilder.DropTable(
                name: "registros_aula");

            migrationBuilder.DropTable(
                name: "registros_horas_dia");

            migrationBuilder.DropTable(
                name: "simulados_resultados");

            migrationBuilder.DropTable(
                name: "topicos_programaticos");

            migrationBuilder.DropTable(
                name: "topicos_revisoes");

            migrationBuilder.DropTable(
                name: "usuarios_logins_externos");

            migrationBuilder.DropTable(
                name: "checklists_revisao_simulado");

            migrationBuilder.DropTable(
                name: "disciplinas");

            migrationBuilder.DropTable(
                name: "estrategias_questoes");

            migrationBuilder.DropTable(
                name: "snapshots_raio_x");

            migrationBuilder.DropTable(
                name: "planos_estudo_semanal");

            migrationBuilder.DropTable(
                name: "progressos_leitura_pdf");

            migrationBuilder.DropTable(
                name: "registros_horas_semanal");

            migrationBuilder.DropTable(
                name: "simulados");

            migrationBuilder.DropTable(
                name: "desempenhos_topico");

            migrationBuilder.DropTable(
                name: "usuarios");
        }
    }
}
