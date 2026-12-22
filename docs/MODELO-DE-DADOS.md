# Modelo de Dados

**Sistema:** Alto Desempenho Concursos (`StudySystem`)  
**Banco-alvo:** PostgreSQL 16+  
**Fonte:** `docs/PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx`  
**Documentos relacionados:** `MODELAGEM-DDD.md`, `ESPECIFICACAO-FUNCIONAL.md`, `CONTRATOS-API.md`, `CONTRATOS-API-AUTH.md`, `PENDENCIAS-E-DUVIDAS.md`  
**Status:** modelo-alvo documentado; nenhuma migration ou banco foi criado nesta etapa. **Fase 0 concluída em 21/12/2026:** o modelo incorpora as 13 decisões — SaaS multiusuário com `usuario_id` em todas as tabelas de domínio e 4 tabelas de identidade (`PD-028`), catálogo canônico/aliases/fila de revisão (`PD-027`), estratégias versionadas com ativa única (`PD-008`), itens de foco independentes (`PD-009`), snapshots de 42h/50h (`PD-006`/`PD-007`), `pendentes_importado` × `pendentes` e dois indicadores de PDFs (`PD-017`/`PD-018`), pontos líquidos manuais (`PD-023`), `status_texto` livre validado (`PD-012`/`PD-025`) e idempotência por hash SHA-256 por usuário (`PD-030`).

---

## 1. Convenções

| Tema | Convenção |
|---|---|
| Nomes | Tabelas e colunas em `snake_case`, sem acentos, em português; tabelas no plural; PK sempre `id`. |
| Chave primária | `uuid` gerado pela aplicação (`Guid`/`uuidv7` ou `gen_random_uuid()`); chaves de negócio são únicas quando evidenciadas. |
| Auditoria | `criado_em timestamptz not null default now()` e `atualizado_em timestamptz not null default now()` nas tabelas de domínio; conversão UTC na aplicação. |
| Exclusão | Catálogos usam `ativo boolean not null default true` (soft delete). Registros históricos importados nunca são apagados fisicamente por padrão. |
| Concorrência | Otimista via coluna de sistema `xmin` do PostgreSQL mapeada pelo Npgsql/EF Core (`IsRowVersion()`) nos aggregates editáveis; conflito → HTTP 409. |
| Enums | `varchar` + `CHECK` (mais simples de evoluir que `CREATE TYPE`); valores em maiúsculas. Exceção: `status_texto` de tópicos e checklist permanecem texto livre validado (até 60 caracteres) — `PD-012` e `PD-025` decididas (sem enum fechado no MVP). |
| Tenant / multi-tenancy (`PD-028`) | Toda tabela de domínio (§4.1 a §4.6) e `aliases_pendentes` possuem `usuario_id uuid not null references usuarios(id) on delete cascade`; `usuarios` é a raiz do tenant. As unicidades de negócio nas raízes incluem `usuario_id` como primeira coluna; tabelas filhas herdam o tenant do pai (validado no domínio e por RLS). O `usuario_id` vem exclusivamente do token (claim `sub`), nunca do corpo/query; `DbContext` aplica Global Query Filter (`HasQueryFilter`) e cada transação executa `SET LOCAL app.usuario_id` para as políticas de RLS. |
| Identidade (`PD-028`) | Tabelas de autenticação em §4.0 (`usuarios`, `email_verification_codes`, `refresh_tokens`, `usuarios_logins_externos`), com nomes de auditoria `created_at`/`updated_at` conforme `CONTRATOS-API-AUTH.md` §2; senhas, OTP e refresh tokens são persistidos somente como hash. |
| Percentuais | `numeric(9,6)` para valores calculados (0 a 1); `numeric(6,4)` para snapshot do Raio X (2 casas originais); exibição formata em `%` (pt-BR). |
| Durações | `*_segundos integer` (nunca `time` para durações somáveis). 1h = 3.600 s; 6h = 21.600 s; 42h = 151.200 s; 67h = 241.200 s; 10h = 36.000 s. |
| Horários da grade | `time` (hora do relógio), com suporte a `24:00:00` para o fim da última faixa. |
| Datas | `date` para datas civis; `timestamptz` para instantes de sistema. |
| Texto original × canônico | Toda tabela de importação mantém o texto original (`*_texto`) e, quando houver correspondência aprovada, a FK canônica (`disciplina_id`, `topico_id`). Catálogo canônico por usuário: 10 disciplinas + aliases explícitos (`LP`, `NDA`, `NDC`, `NDP`, `NDPP`, `LE`, `EST`, `RLM`, `INF`, `CG`); normalização (caixa/acento/espaço) apenas para comparação. Sem correspondência, a FK fica `NULL`, um alerta é gerado e a grafia entra na fila de revisão (`aliases_pendentes`) — `PD-027`, decidida em 21/12/2026 (opção A). |
| Origem de importação | Raízes de aggregates importados possuem `origem_importacao_id uuid null references importacoes_excel(id) on delete set null` para rastreabilidade. |
| Valores derivados | Rendimento, níveis, totais, percentuais e KPIs são calculados pelo domínio e persistidos apenas quando indicado como “derivado” (recalculados na mesma transação, nunca editados diretamente). |

**Schema:** `public` (um único schema; bounded contexts separados por módulos de código e prefixos de tabela, conforme `MODELAGEM-DDD.md`). Todas as tabelas de domínio (§4.1 a §4.6) incluem `usuario_id` (ver §4, nota de multi-tenancy).

---

## 2. Visão geral (ERD)

```mermaid
erDiagram
    usuarios ||--o{ disciplinas : "tenant (possui)"
    usuarios ||--o{ planos_estudo_semanal : "tenant (possui)"
    usuarios ||--o{ registros_horas_semanal : "tenant (possui)"
    usuarios ||--o{ registros_aula : "tenant (possui)"
    usuarios ||--o{ simulados : "tenant (possui)"
    usuarios ||--o{ progressos_leitura_pdf : "tenant (possui)"
    usuarios ||--o{ importacoes_excel : "tenant (possui)"
    usuarios ||--o{ aliases_pendentes : "revisa"
    usuarios ||--o{ email_verification_codes : "gera"
    usuarios ||--o{ refresh_tokens : "possui"
    usuarios ||--o{ usuarios_logins_externos : "vincula"

    disciplinas ||--o{ disciplinas_alias : "possui"
    disciplinas ||--o{ aliases_pendentes : "sugere/confirma (nullable)"
    disciplinas ||--o{ topicos_programaticos : "possui"
    disciplinas ||--o{ itens_raio_x : "referencia (nullable)"
    disciplinas ||--o{ desempenhos_topico : "referencia"
    disciplinas ||--o{ simulados_resultados : "referencia (nullable)"
    disciplinas ||--o{ checklist_revisao_itens : "referencia (nullable)"
    disciplinas ||--o{ materiais_estudo : "referencia (nullable)"
    disciplinas ||--o{ progressos_leitura_pdf_itens : "referencia (nullable)"
    disciplinas ||--o{ analises_materia : "referencia (nullable)"

    topicos_programaticos ||--o| desempenhos_topico : "tem"
    topicos_programaticos ||--o{ topicos_revisoes : "tem"
    topicos_programaticos ||--o{ itens_raio_x : "referencia (nullable)"
    topicos_programaticos ||--o{ checklist_revisao_itens : "referencia (nullable)"

    snapshots_raio_x ||--|{ itens_raio_x : "contém"

    planos_estudo_semanal ||--|{ planos_metas_dia : "define"
    planos_estudo_semanal ||--o{ planos_blocos_horario : "contém"
    planos_estudo_semanal ||--o{ planos_blocos_foco : "contém"
    planos_blocos_horario }o--o| disciplinas : "disciplina (nullable)"
    planos_blocos_foco }o--o| disciplinas : "disciplina (nullable)"

    estrategias_questoes ||--o{ estrategias_grupos : "agrupa"
    estrategias_questoes ||--o{ estrategias_itens : "contém"
    estrategias_grupos ||--o{ estrategias_itens : "classifica (nullable)"
    estrategias_itens }o--o| disciplinas : "referencia (nullable)"

    registros_horas_semanal ||--|{ registros_horas_dia : "detalha"

    desempenhos_topico ||--o{ topicos_revisoes : "marcas 1..5"

    simulados ||--|{ simulados_resultados : "contém"

    checklists_revisao_simulado ||--|{ checklist_revisao_itens : "contém"

    progressos_leitura_pdf ||--|{ progressos_leitura_pdf_itens : "contém"

    importacoes_excel ||--o{ importacoes_alertas : "gera"
    importacoes_excel ||--o{ importacoes_staging : "armazena"
```

**Agregados ↔ tabelas:**

| Aggregate root (DDD) | Tabela raiz | Tabelas filhas |
|---|---|---|
| `Usuario` (`IdentidadeAcesso`) | `usuarios` | `email_verification_codes`, `refresh_tokens`, `usuarios_logins_externos` |
| `Disciplina` | `disciplinas` | `disciplinas_alias`; fila de revisão em `aliases_pendentes` |
| `TopicoProgramatico` | `topicos_programaticos` | — |
| `SnapshotRaioX` | `snapshots_raio_x` | `itens_raio_x` |
| `PlanoEstudoSemanal` | `planos_estudo_semanal` | `planos_metas_dia`, `planos_blocos_horario`, `planos_blocos_foco` |
| `EstrategiaQuestoes` | `estrategias_questoes` | `estrategias_grupos`, `estrategias_itens` |
| `RegistroHorasSemanal` | `registros_horas_semanal` | `registros_horas_dia` |
| `DesempenhoTopico` | `desempenhos_topico` | `topicos_revisoes` |
| `RegistroAula` | `registros_aula` | — |
| `Simulado` | `simulados` | `simulados_resultados` |
| `ChecklistRevisaoSimulado` | `checklists_revisao_simulado` | `checklist_revisao_itens` |
| `MaterialEstudo` | `materiais_estudo` | — |
| `ProgressoLeituraPDF` | `progressos_leitura_pdf` | `progressos_leitura_pdf_itens` |
| `AnaliseMateria` | `analises_materia` | — |
| `ImportacaoExcel` | `importacoes_excel` | `importacoes_alertas`, `importacoes_staging` |

**Multi-tenancy (`PD-028`):** todas as tabelas dos contextos de domínio (§4.1 a §4.6) — incluindo `aliases_pendentes` — possuem `usuario_id uuid not null references usuarios(id) on delete cascade` e índices que iniciam por `usuario_id` (ex.: `ix_<tabela>_usuario` ou compostos `(usuario_id, ...)`). As tabelas filhas (§4) herdam o tenant do aggregate pai; a coerência é garantida no domínio e por RLS. `usuarios`, `email_verification_codes`, `refresh_tokens` e `usuarios_logins_externos` (§4.0) formam o contexto `IdentidadeAcesso`: `usuarios` é a raiz do tenant e as demais já têm `usuario_id`. Nenhuma tabela de domínio aceita `usuario_id` vindo do cliente; o valor é obtido da claim `sub` do JWT.

---

## 3. Domínios de valores (CHECKs)

| Domínio | Valores | Usado em |
|---|---|---|
| `dia_semana` | `1` (segunda) … `7` (domingo) — ISO | `planos_metas_dia`, `planos_blocos_horario`, `registros_horas_dia` |
| `tipo_atividade` | `REVISAO`, `DISCIPLINA`, `ALMOCO`, `SIMULADO`, `CORRECAO`, `REDACAO`, `OUTRO` | `planos_blocos_horario` |
| `origem_bloco_foco` | `POSICAO`, `DISCIPLINA_PRIORIZADA` | `planos_blocos_foco` |
| `dificuldade` | `I`, `II`, `III` | `estrategias_itens` |
| `nivel_desempenho` | `1`, `2`, `3` | `simulados_resultados`, `simulados` |
| `status_importacao` | `PROCESSANDO`, `AGUARDANDO_CONFIRMACAO`, `CONCLUIDA`, `FALHOU`, `CANCELADA` | `importacoes_excel` |
| `tipo_alerta_importacao` | `DEFEITO`, `DIVERGENCIA`, `PENDENCIA`, `RESIDUO`, `VALIDACAO` | `importacoes_alertas` |
| `severidade_alerta_importacao` | `INFO`, `ATENCAO`, `BLOQUEANTE` | `importacoes_alertas` |
| `origem_alias` | texto livre (ex.: `AFERICAO`, `PLANO_ESTUDO`, `GERENCIAMENTO`, `RAIO_X_PF`, `REVISAO_SIMULADOS`, `IMPORTACAO`, `MANUAL`) | `disciplinas_alias` |
| `status_usuario` | `ATIVO`, `PENDENTE`, `BLOQUEADO` | `usuarios` (`PD-028`) |
| `provedor_login_externo` | `GOOGLE`, `APPLE` | `usuarios_logins_externos` (`PD-028`) |
| `status_alias_pendente` | `PENDENTE`, `CONFIRMADO`, `IGNORADO` | `aliases_pendentes` (`PD-027`) |

Status de tópico (`desempenhos_topico.status_texto`) e status do checklist (`checklist_revisao_itens.status_texto`) são **texto livre validado (até 60 caracteres)**, com sugestões na UI — `PD-012` (opção A evoluível) e `PD-025` (opções A + C) decididas em 21/12/2026; não há enum fechado no MVP. Na importação do checklist, as 13 grafias originais são preservadas exatamente.

---

## 4. Dicionário de dados

> **Nota de multi-tenancy (`PD-028`):** todas as tabelas dos contextos de domínio (§4.1 a §4.6) e `aliases_pendentes` possuem `usuario_id uuid not null` (FK → `usuarios(id)` on delete cascade; índice com `usuario_id` como primeira coluna). Neste dicionário, a coluna é omitida nas tabelas de domínio para não repetir a mesma linha; nos índices únicos de negócio das raízes (ex.: disciplinas, planos, estratégias, semanas, aulas, simulados, importações, snapshots), `usuario_id` é a primeira coluna. Tabelas filhas têm unicidade por `(pai_id, chave natural)`.

### 4.0 Contexto `IdentidadeAcesso` (`PD-028` — decidida: opções B + C)

Tabelas normativas também em `CONTRATOS-API-AUTH.md` §2. Nenhuma delas pertence a um tenant: `usuarios` é o próprio tenant; as demais referenciam `usuarios.id`.

#### `usuarios`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK; é o `usuario_id` (tenant) de todas as tabelas de domínio |
| `nome` | `varchar(120)` | não | — | Nome de exibição (`CHECK (length(trim(nome)) > 0)`) |
| `user_name` | `varchar(60)` | não | — | Login local; único case-insensitive (`ux_usuarios_user_name` em `(lower(user_name))`); `CHECK (user_name ~ '^[A-Za-z0-9._-]{3,60}$')` |
| `email` | `varchar(180)` | não | — | E-mail principal; único case-insensitive (`ux_usuarios_email` em `(lower(email))`) |
| `email_confirmed` | `boolean` | não | `false` | `true` após OTP (login local) ou no primeiro login social |
| `password_hash` | `text` | sim | — | Hash PBKDF2 (ASP.NET Core Identity `PasswordHasher`) ou Argon2id; `NULL` em contas exclusivamente sociais |
| `status` | `varchar(20)` | não | `'PENDENTE'` | `CHECK (status IN ('ATIVO','PENDENTE','BLOQUEADO'))`; cadastro local cria `PENDENTE`; confirmação de OTP promove a `ATIVO`; login social cria `ATIVO`; `BLOQUEADO` bloqueia login e refresh |
| `consentimento_lgpd_em` | `timestamptz` | sim | — | Data/hora do aceite da política de privacidade no cadastro (LGPD) |
| `created_at` / `updated_at` | `timestamptz` | não | `now()` | Auditoria (UTC); nomes conforme `CONTRATOS-API-AUTH.md` §2 |

**Índices/constraints:** `ux_usuarios_user_name` único em `(lower(user_name))`; `ux_usuarios_email` único em `(lower(email))`; `ix_usuarios_status` em `(status)`.
**Transições:** `PENDENTE → ATIVO` (OTP validado); `ATIVO ↔ BLOQUEADO` (ação administrativa/segurança); contas sociais nascem `ATIVO` com `email_confirmed = true`.

#### `email_verification_codes`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `usuario_id` | `uuid` | não | — | FK → `usuarios(id)` on delete cascade |
| `codigo_hash` | `varchar(128)` | não | — | Hash do OTP de 6 dígitos (nunca armazenado em texto puro) |
| `expira_em` | `timestamptz` | não | — | Emissão + 15 min (`CHECK (expira_em > criado_em)`) |
| `tentativas` | `integer` | não | `0` | `CHECK (tentativas BETWEEN 0 AND 5)`; máximo de 5 tentativas por código |
| `usado_em` | `timestamptz` | sim | — | Preenchido quando validado com sucesso (uso único) |
| `criado_em` | `timestamptz` | não | `now()` | Emissão do código (UTC) |

**Índices:** `ix_email_verification_codes_usuario` em `(usuario_id, criado_em DESC)`.
**Regras:** OTP de 6 dígitos numéricos (RNG criptográfico); validade de 15 min; máximo de 5 tentativas; uso único; cooldown de 60 s entre reenvios por e-mail (`429 RATE_LIMIT_EXCEEDED`); novo reenvio invalida códigos anteriores não usados do mesmo usuário; o código nunca é retornado pela API (somente e-mail transacional).

#### `refresh_tokens`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `usuario_id` | `uuid` | não | — | FK → `usuarios(id)` on delete cascade |
| `token_hash` | `varchar(128)` | não | — | Hash SHA-256 do refresh token opaco (≥ 256 bits); único |
| `expira_em` | `timestamptz` | não | — | Validade proposta de 30 dias |
| `revogado_em` | `timestamptz` | sim | — | Preenchido no logout, na rotação ou no bloqueio da conta |
| `substituido_por_id` | `uuid` | sim | — | FK → `refresh_tokens(id)` on delete set null; encadeia a rotação |
| `criado_em` | `timestamptz` | não | `now()` | Emissão (UTC) |

**Índices/constraints:** `ux_refresh_tokens_token_hash` único em `(token_hash)`; `ix_refresh_tokens_usuario` em `(usuario_id, revogado_em)`; `ix_refresh_tokens_substituido_por` em `(substituido_por_id)`.
**Regras:** refresh token é de uso único com rotação a cada `POST /api/v1/auth/refresh`; a reutilização de um token já rotacionado (`substituido_por_id` preenchido ou `revogado_em` preenchido) revoga toda a família de tokens do usuário e retorna `401 NAO_AUTENTICADO`; logout revoga o token informado ou todos os ativos do usuário.

#### `usuarios_logins_externos`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `usuario_id` | `uuid` | não | — | FK → `usuarios(id)` on delete cascade |
| `provedor` | `varchar(20)` | não | — | `CHECK (provedor IN ('GOOGLE','APPLE'))` |
| `provedor_user_id` | `varchar(255)` | não | — | `sub` do provedor (Google ou Apple) |
| `email_provedor` | `varchar(180)` | sim | — | E-mail retornado pelo provedor (pode ser *private relay* da Apple) |
| `criado_em` | `timestamptz` | não | `now()` | Data do vínculo |

**Índices/constraints:** `ux_usuarios_logins_externos_provedor_id` único em `(provedor, provedor_user_id)`; `ux_usuarios_logins_externos_usuario_provedor` único em `(usuario_id, provedor)` (no máximo um vínculo por provedor por usuário).
**Vínculo de conta:** se existir usuário com o mesmo e-mail confirmado e sem vínculo com o provedor, o login social vincula o provedor à conta existente; se não existir, cria `usuarios` com `status = ATIVO`, `email_confirmed = true`, `password_hash = NULL`. Tokens Google (`idToken`) e Apple (`identityToken`) são validados via OIDC/JWKS.

### 4.1 Contexto `ConteudoProgramatico`

#### `disciplinas`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `nome` | `varchar(200)` | não | — | Nome canônico, ex.: `Língua Portuguesa` |
| `nome_normalizado` | `varchar(200)` | não | — | minúsculas, sem acento, espaços colapsados; usado em busca/unicidade |
| `sigla` | `varchar(10)` | sim | — | Ex.: `LP`, `NDA`, `NDC`, `NDP`, `NDPP`, `LE`, `EST`, `RLM`, `INF`, `CG` (`Q3:S13`) |
| `ordem_estrategia` | `smallint` | sim | — | Ordem do catálogo em `PLANO DE ESTUDO!Q3:S13` (1..10). **Não confundir** com `estrategias_itens.ordem_global` (ordem da estratégia `image2`) |
| `ativo` | `boolean` | não | `true` | Soft delete |
| `origem_importacao_id` | `uuid` | sim | — | FK → `importacoes_excel(id)` on delete set null |
| `criado_em` / `atualizado_em` | `timestamptz` | não | `now()` | — |

**Índices/constraints (por usuário):** `ux_disciplinas_nome_normalizado_ativo` único parcial em `(usuario_id, nome_normalizado) WHERE ativo`; `ux_disciplinas_sigla` único parcial em `(usuario_id, sigla) WHERE sigla IS NOT NULL`; `ux_disciplinas_ordem_estrategia` único parcial em `(usuario_id, ordem_estrategia) WHERE ordem_estrategia IS NOT NULL AND ativo`.

> **Decisão `PD-027` (opção A — 21/12/2026):** catálogo canônico de **10 disciplinas** com siglas/aliases explícitos (`LP`, `NDA`, `NDC`, `NDP`, `NDPP`, `LE`, `EST`, `RLM`, `INF`, `CG`), criado/atualizado por usuário na **mesma transação** de confirmação da importação. A disciplina `Redação Oficial` (presente no Raio X e no checklist, ausente no Gerenciamento e na lista canônica) não é criada automaticamente: a grafia permanece em texto original e vai para a **fila de revisão de aliases** (`aliases_pendentes`); se o usuário confirmar, ela é cadastrada como disciplina canônica adicional do seu catálogo (ou alias, conforme o caso).

#### `disciplinas_alias`
| Coluna | Tipo | Nulo | Restrições / observações |
|---|---|---|---|
| `id` | `uuid` | não | PK |
| `usuario_id` | `uuid` | não | FK → `usuarios(id)` on delete cascade; sempre igual ao `usuario_id` da disciplina |
| `disciplina_id` | `uuid` | não | FK → `disciplinas(id)` on delete cascade |
| `alias` | `varchar(250)` | não | Texto original do alias (ex.: `Lingua portuguesa`, `Raciocínio Logico `) |
| `alias_normalizado` | `varchar(250)` | não | Normalização do alias para correspondência |
| `origem` | `varchar(50)` | não | Onde o alias foi observado |
| `criado_em` | `timestamptz` | não | — |

**Índices/constraints:** `ux_disciplinas_alias_normalizado` único em `(usuario_id, alias_normalizado)`; `ix_disciplinas_alias_disciplina` em `(usuario_id, disciplina_id)`.
**Carga inicial:** cada usuário recebe os aliases explícitos das siglas (`LP`, `NDA`, `NDC`, `NDP`, `NDPP`, `LE`, `EST`, `RLM`, `INF`, `CG`) e dos nomes alternativos reconhecidos (`PD-027`); grafias não reconhecidas não entram aqui — vão para `aliases_pendentes`.

#### `aliases_pendentes` (fila de revisão — `PD-027`)
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `usuario_id` | `uuid` | não | — | FK → `usuarios(id)` on delete cascade |
| `importacao_id` | `uuid` | sim | — | FK → `importacoes_excel(id)` on delete set null; job de origem |
| `aba_origem` | `varchar(100)` | não | — | Ex.: `REVISÃO PDF PROJETO MISSÃO`, `RAIO X PF`, `Revisão Simulados` |
| `celula_origem` | `varchar(50)` | sim | — | Célula/intervalo de origem (ex.: `B5`, `E61`) |
| `texto_original` | `varchar(250)` | não | — | Grafia fiel do arquivo (espaços/acentos preservados) |
| `texto_normalizado` | `varchar(250)` | não | — | Normalização apenas para comparação/casamento (`PD-027`) |
| `disciplina_sugerida_id` | `uuid` | sim | — | FK → `disciplinas(id)` on delete set null; sugestão quando há correspondência parcial |
| `status` | `varchar(15)` | não | `'PENDENTE'` | `CHECK (status IN ('PENDENTE','CONFIRMADO','IGNORADO'))` |
| `disciplina_confirmada_id` | `uuid` | sim | — | FK → `disciplinas(id)` on delete set null; preenchido quando o usuário confirma o vínculo |
| `resolvido_em` | `timestamptz` | sim | — | Data da confirmação/ignoração |
| `criado_em` / `atualizado_em` | `timestamptz` | não | `now()` | — |

**Índices/constraints:** `ix_aliases_pendentes_usuario_status` em `(usuario_id, status)`; `ix_aliases_pendentes_importacao` em `(importacao_id)`; `CHECK (status IN ('PENDENTE','CONFIRMADO','IGNORADO'))`.
**Uso:** recebe divergências de disciplina/tópico não reconhecidas pelo catálogo canônico + aliases durante a importação; não bloqueia o job; confirmar um item cria o registro correspondente em `disciplinas_alias` (e, se aplicável, a disciplina canônica) na mesma transação.

#### `topicos_programaticos`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `disciplina_id` | `uuid` | não | — | FK → `disciplinas(id)` on delete restrict |
| `nome` | `varchar(300)` | não | — | Texto do tópico (preserva `\n` interno quando existir) |
| `nome_normalizado` | `varchar(300)` | não | — | Busca/unicidade |
| `ordem` | `smallint` | não | — | Ordem no bloco de origem (≥ 1) |
| `ativo` | `boolean` | não | `true` | — |
| `origem_importacao_id` | `uuid` | sim | — | — |
| `criado_em` / `atualizado_em` | `timestamptz` | não | `now()` | — |

**Índices/constraints:** `CHECK (ordem > 0)`; `ux_topicos_disciplina_nome_ativo` único parcial em `(disciplina_id, nome_normalizado) WHERE ativo`; `ix_topicos_disciplina_ordem` em `(disciplina_id, ordem)`. Tabela filha de `disciplinas`: herda o tenant (`usuario_id` sempre igual ao da disciplina, validado no domínio).
**Carga inicial:** 77 tópicos dos blocos 1–10 do `GERENCIAMENTO`. Tópicos do Raio X e do checklist não são automaticamente promovidos a canônicos: ficam como texto + FK opcional (`PD-027`, decidida) e as grafias divergentes vão para `aliases_pendentes`.

#### `snapshots_raio_x`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `nome` | `varchar(200)` | não | — | Ex.: `RAIO X PF (planilha 2023)` |
| `descricao` | `text` | sim | — | — |
| `origem` | `varchar(100)` | sim | — | Ex.: `PLANILHA_2023` |
| `data_referencia` | `date` | sim | — | Não existe no Excel; campo opcional proposto |
| `origem_importacao_id` | `uuid` | sim | — | — |
| `criado_em` / `atualizado_em` | `timestamptz` | não | `now()` | — |

**Índices/constraints:** `ux_snapshots_raio_x_nome` único em `(usuario_id, nome)`.

#### `itens_raio_x`
| Coluna | Tipo | Nulo | Restrições / observações |
|---|---|---|---|
| `id` | `uuid` | não | PK |
| `snapshot_id` | `uuid` | não | FK → `snapshots_raio_x(id)` on delete cascade |
| `disciplina_id` | `uuid` | sim | FK → `disciplinas(id)` on delete set null; nulo se sem correspondência (`PD-027`) |
| `disciplina_texto` | `varchar(200)` | não | Texto original (ex.: `' Língua Portuguesa '`) |
| `ordem` | `smallint` | não | Ordem do tópico dentro da disciplina (≥ 1) |
| `topico_id` | `uuid` | sim | FK → `topicos_programaticos(id)` on delete set null |
| `topico_texto` | `varchar(400)` | não | Texto original do tópico |
| `quantidade` | `integer` | sim | `CHECK (quantidade >= 0)`; nulo permitido (ex.: LP linha 74) |
| `percentual` | `numeric(6,4)` | sim | `CHECK (0 <= percentual <= 1)`; snapshot com 2 casas (ex.: `0.1300`) |
| `percentual_acumulado` | `numeric(6,4)` | sim | `CHECK (0 <= percentual_acumulado <= 1)`; nulo quando não há quantidade |
| `revisao_texto` | `varchar(200)` | sim | Ex.: `Data mining 30/05` |
| `revisao_data` | `date` | sim | Datas originais 2024–2025 |
| `criado_em` / `atualizado_em` | `timestamptz` | não | — |

**Índices/constraints:** `CHECK (ordem > 0)`; `ux_itens_raio_x_snapshot_disc_ordem` único em `(snapshot_id, disciplina_texto, ordem)`; `ix_itens_raio_x_snapshot_disciplina` em `(snapshot_id, disciplina_id)` (tabela filha de `snapshots_raio_x`, herda o tenant).
**Carga inicial:** 1 snapshot, 174 itens (173 com quantidade; LP linha 74 com `quantidade = NULL`, `percentual = 0.13`, `percentual_acumulado = NULL`). Totais por disciplina: 187, 261, 855, 1.970, 183, 333, 793, 544, 806, 418 (soma 6.350). O snapshot é imutável por padrão (`PD-022` define se novos snapshots são a única forma de alteração).

---

### 4.2 Contexto `Planejamento`

#### `planos_estudo_semanal`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `nome` | `varchar(200)` | não | — | Ex.: `Plano de Estudo PF (importado)` |
| `descricao` | `text` | sim | — | Observações `image1` (revisão semanal/alternância) |
| `vigencia_inicio` / `vigencia_fim` | `date` | sim | — | Não existem no Excel; propostos |
| `meta_semanal_snapshot_segundos` | `integer` | sim | — | `CHECK (meta_semanal_snapshot_segundos IS NULL OR meta_semanal_snapshot_segundos >= 0)`; **somente planos históricos**: 151.200 s (42h, `N25`/`I2`) preservados como snapshot (`PD-006`/`PD-007`); `NULL` em novos planos (meta = Σ das metas diárias) |
| `metas_diarias_informadas` | `jsonb` | sim | — | **Somente planos históricos**: snapshot fiel das metas diárias divergentes da linha `B2:I2` (soma 180.000 s = 50h), usado apenas para auditoria e alerta de divergência frente a `I2` (42h); `NULL` em novos planos (`PD-007`) |
| `ativo` | `boolean` | não | `false` | Plano publicado/vigente (no máximo um por usuário) |
| `origem_importacao_id` | `uuid` | sim | — | — |
| `criado_em` / `atualizado_em` | `timestamptz` | não | `now()` | — |

**Índices/constraints:** `ux_planos_estudo_semanal_ativo` único parcial em `(usuario_id, ativo) WHERE ativo` (no máximo um plano vigente por usuário); `CHECK (vigencia_fim IS NULL OR vigencia_inicio IS NULL OR vigencia_fim >= vigencia_inicio)`.
**Decisões `PD-006` (opção C) e `PD-007` (opções A + B):** em **novos planos**, `metaSemanal` é sempre `Σ planos_metas_dia.meta_segundos` (consistência estrutural) e o plano não usa snapshot; em **planos históricos importados**, `meta_semanal_snapshot_segundos = 151.200` (42h) e `metas_diarias_informadas` (50h) são preservados sem recálculo, com **alertas informativos** frente à carga da grade (241.200 s = 67h) e a `I2` (42h).

#### `planos_metas_dia`
| Coluna | Tipo | Nulo | Restrições / observações |
|---|---|---|---|
| `id` | `uuid` | não | PK |
| `plano_id` | `uuid` | não | FK → `planos_estudo_semanal(id)` on delete cascade |
| `dia_semana` | `smallint` | não | `CHECK (dia_semana BETWEEN 1 AND 7)` |
| `meta_segundos` | `integer` | não | `CHECK (meta_segundos >= 0)`; 06:00 = 21.600 |

**Índices/constraints:** `ux_planos_metas_dia` único em `(plano_id, dia_semana)`.
**Carga inicial:** 7 linhas × 21.600 s (6h/dia); `metaSemanal` = 151.200 s (42h) — `RN-PE-02`. Em novos planos, a soma das diárias é a meta semanal (consistência `PD-007`); a divergência frente à carga da grade (67h) gera alerta informativo (`PD-006`), não erro.

#### `planos_blocos_horario`
| Coluna | Tipo | Nulo | Restrições / observações |
|---|---|---|---|
| `id` | `uuid` | não | PK |
| `plano_id` | `uuid` | não | FK → `planos_estudo_semanal(id)` on delete cascade |
| `dia_semana` | `smallint` | não | `CHECK (dia_semana BETWEEN 1 AND 7)` |
| `hora_inicio` | `time` | não | Ex.: `05:00:00` |
| `hora_fim` | `time` | não | Ex.: `06:00:00`; aceita `24:00:00` (PostgreSQL) |
| `tipo_atividade` | `varchar(20)` | não | `CHECK (tipo_atividade IN ('REVISAO','DISCIPLINA','ALMOCO','SIMULADO','CORRECAO','REDACAO','OUTRO'))` |
| `disciplina_id` | `uuid` | sim | FK → `disciplinas(id)` on delete set null |
| `descricao` | `varchar(300)` | sim | Texto original da célula (ex.: `Português `, `Almoço`, `Simulado`) |
| `ordem` | `smallint` | não | Ordem no dia |

**Índices/constraints:** `CHECK (hora_fim > hora_inicio)`; `ix_planos_blocos_plano_dia` em `(plano_id, dia_semana, hora_inicio)`; sobreposição no mesmo dia é validada no domínio/aplicação (proposta).
**Carga inicial:** 44 blocos (células contíguas com a mesma atividade agrupadas em um único bloco), sendo 37 de estudo e 7 de almoço. Carga de estudo = 241.200 s (67h) — divergente da meta de 42h (alerta informativo, `PD-006` decidida; não bloqueia). Rotação da tarde e domingo conforme `ANALISE-COMPLETA-EXCEL.md` §4.2.

#### `planos_blocos_foco`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `plano_id` | `uuid` | não | — | FK → `planos_estudo_semanal(id)` on delete cascade |
| `origem` | `varchar(25)` | não | — | `CHECK (origem IN ('POSICAO','DISCIPLINA_PRIORIZADA'))` |
| `ordem` | `smallint` | não | — | `CHECK (ordem > 0)`; 1..3 em `H26:N28`, 1..4 em `H30:J33` |
| `disciplina_id` | `uuid` | sim | — | FK → `disciplinas(id)` on delete set null |
| `disciplina_texto` | `varchar(200)` | sim | — | Preenchido apenas em `DISCIPLINA_PRIORIZADA` (ex.: `Contabilidade`); `NULL` em `POSICAO` |
| `carga_segundos` | `integer` | sim | — | `CHECK (carga_segundos IS NULL OR carga_segundos > 0)`; ex.: 2h30 = 9.000 s |
| `quantidade_blocos` | `smallint` | sim | — | `CHECK (quantidade_blocos IS NULL OR quantidade_blocos > 0)`; 3 nas posições de `H26:N28` |
| `duracao_bloco_segundos` | `integer` | sim | — | `CHECK (duracao_bloco_segundos IS NULL OR duracao_bloco_segundos > 0)`; 50/40/30 min = 3.000/2.400/1.800 s usados apenas em `POSICAO` |

**Índices/constraints:** `ux_planos_blocos_foco` único em `(plano_id, origem, ordem)`.
**Decisão `PD-009` (opção C):** os blocos de foco são **N itens independentes** (`disciplina_texto`, `carga_segundos`, `quantidade_blocos`, `duracao_bloco_segundos`, `ordem`), sem vínculo obrigatório com `planos_blocos_horario` nem entre `POSICAO` e `DISCIPLINA_PRIORIZADA`; `disciplina_id` permanece opcional.
**Carga inicial:** 7 registros — 3 `POSICAO` (2h30/3×50min; 2h/3×40min; 1h30/3×30min) e 4 `DISCIPLINA_PRIORIZADA` (Contabilidade 2h30, Português 2h, Informática 1h30, RLM 1h30).

#### `estrategias_questoes`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `nome` | `varchar(200)` | não | — | Ex.: `Estratégia PF – imagem 2` / `Estratégia PF – imagem 3` |
| `descricao` | `text` | sim | — | — |
| `versao` | `varchar(50)` | não | — | Rótulo/versão da estratégia (ex.: `image2`, `image3`); único por usuário (`ux_estrategias_questoes_versao`) |
| `origem` | `varchar(100)` | sim | — | Ex.: `PLANO_ESTUDO_IMAGE2`, `PLANO_ESTUDO_IMAGE3` |
| `ativa` | `boolean` | não | `false` | Apenas **uma** ativa por usuário (`PD-008`, opção C); a ativação é ação explícita e transacional |
| `observacao` | `text` | sim | — | Ex.: `Estatística 12 Questões`, `RLM 12 Questões`, `REVISÃO SEMANAL**` |
| `origem_importacao_id` | `uuid` | sim | — | — |
| `criado_em` / `atualizado_em` | `timestamptz` | não | `now()` | — |

**Índices/constraints:** `ux_estrategias_questoes_ativa` único parcial em `(usuario_id, ativa) WHERE ativa`; `ux_estrategias_questoes_nome` único em `(usuario_id, nome)`; `ux_estrategias_questoes_versao` único em `(usuario_id, versao)`.
**Carga inicial (`PD-008`, opção C):** 2 versões rotuladas importadas separadamente e **sem mesclagem** — “Estratégia PF — imagem 2” (120 questões, 10 disciplinas, 3 grupos) e “Estratégia por dificuldade — imagem 3” (108 questões, 5 disciplinas, ciclo); na importação, ambas ficam com `ativa = false` até que o usuário escolha explicitamente a versão ativa (`POST /api/v1/estrategias-questoes/{id}/ativar`). Indicadores/dashboard consomem somente a versão ativa; a troca desativa a anterior na mesma transação (conflito de concorrência → `409 ESTRATEGIA_ATIVA_CONFLITO`).

#### `estrategias_grupos`
| Coluna | Tipo | Nulo | Restrições / observações |
|---|---|---|---|
| `id` | `uuid` | não | PK |
| `estrategia_id` | `uuid` | não | FK → `estrategias_questoes(id)` on delete cascade |
| `numero` | `smallint` | não | `CHECK (numero > 0)`; 1, 2, 3 em `image2` |
| `nome` | `varchar(200)` | sim | Ex.: `Grupo 1` |

**Índices/constraints:** `ux_estrategias_grupos` único em `(estrategia_id, numero)`.

#### `estrategias_itens`
| Coluna | Tipo | Nulo | Restrições / observações |
|---|---|---|---|
| `id` | `uuid` | não | PK |
| `estrategia_id` | `uuid` | não | FK → `estrategias_questoes(id)` on delete cascade |
| `grupo_id` | `uuid` | sim | FK → `estrategias_grupos(id)` on delete set null; nulo em `image3` |
| `disciplina_id` | `uuid` | sim | FK → `disciplinas(id)` on delete set null |
| `disciplina_texto` | `varchar(200)` | não | Ex.: `RAC. LÓGICO`, `Constitucional` |
| `ordem_global` | `smallint` | sim | 1..10 em `image2`; nulo em `image3` |
| `quantidade_questoes` | `integer` | não | `CHECK (quantidade_questoes >= 0)` |
| `dificuldade` | `varchar(3)` | sim | `CHECK (dificuldade IN ('I','II','III'))`; usado em `image3` |
| `no_ciclo` | `boolean` | não | `default false`; `true` para as 5 disciplinas de `image3` |
| `ordem_ciclo` | `smallint` | sim | 1..5 em `image3`: Contabilidade, Estatística, Português, Informática, RLM |
| `observacao` | `varchar(300)` | sim | — |

**Índices/constraints:** `CHECK (ordem_global IS NULL OR ordem_global > 0)`; `CHECK (ordem_ciclo IS NULL OR ordem_ciclo > 0)`; `ux_estrategias_itens_ordem` único parcial em `(estrategia_id, ordem_global) WHERE ordem_global IS NOT NULL`.
**Carga inicial:** estratégia `image2` — 10 itens em 3 grupos, total 120 questões; estratégia `image3` — 5 itens com dificuldade e ciclo, total 108 questões. Nenhum cálculo de total é persistido; os totais são derivados em consulta/domínio.

> `planos_blocos_horario` e `estrategias_*` não possuem relacionamento entre si (não há vínculo na planilha — `PD-009`, decidida: itens de foco independentes).

---

### 4.3 Contexto `Acompanhamento`

#### `registros_horas_semanal`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `ano` | `smallint` | não | — | `CHECK (ano BETWEEN 2000 AND 2100)`; 2023/2024/2025 no histórico |
| `rotulo_periodo` | `varchar(50)` | não | — | Texto original, ex.: `11/09 - 17/09`, sem ano |
| `data_inicio` / `data_fim` | `date` | sim | — | Derivados do rótulo + ano quando o rótulo é válido; nulos/alertados quando inválido (`PD-016`) |
| `meta_segundos` | `integer` | não | — | Snapshot da meta semanal; `CHECK (meta_segundos >= 0)`; 151.200 (42h) no histórico (`PD-006`/`PD-007`); em novas semanas, meta do plano vigente do usuário |
| `horas_cumpridas_segundos` | `integer` | não | `0` | **Derivado**: `Σ registros_horas_dia.duracao_segundos`; `CHECK (>= 0)` |
| `percentual` | `numeric(9,6)` | sim | — | **Derivado**: `horas_cumpridas_segundos / meta_segundos`; nulo se meta = 0 |
| `alerta_meta` | `boolean` | não | `false` | **Derivado**: `percentual < 0.90` quando percentual não nulo |
| `origem_importacao_id` | `uuid` | sim | — | — |
| `criado_em` / `atualizado_em` | `timestamptz` | não | `now()` | — |

**Índices/constraints:** `ux_registros_horas_semanal_ano_rotulo` único em `(usuario_id, ano, rotulo_periodo)`; `ix_registros_horas_semanal_ano` em `(usuario_id, ano)`.
**Carga inicial:** 67 semanas (2023 = 16; 2024 = 25; 2025 = 26), total 1.633,45h (5.880.420 s). Alertas: lacuna de ~31 semanas (linha 45 → 46), rótulos inválidos (linhas 27, 32, 46), `H71='PROVA FINAL'` ignorado como duração, linhas 73–200 não importadas.

#### `registros_horas_dia`
| Coluna | Tipo | Nulo | Restrições / observações |
|---|---|---|---|
| `id` | `uuid` | não | PK |
| `registro_semanal_id` | `uuid` | não | FK → `registros_horas_semanal(id)` on delete cascade |
| `dia_semana` | `smallint` | não | `CHECK (dia_semana BETWEEN 1 AND 7)` |
| `duracao_segundos` | `integer` | não | `CHECK (duracao_segundos >= 0)`; célula vazia → 0 |

**Índices/constraints:** `ux_registros_horas_dia` único em `(registro_semanal_id, dia_semana)`.
**Carga inicial:** 67 × 7 = 469 registros. Os valores de `time` do Excel (fração do dia) são convertidos para segundos: `horas × 3600` (ex.: `3:00:00` = 10.800 s; `2 days, 3:40:00` = 186.000 s para a semana da linha 65 — 51h40min).

#### `desempenhos_topico`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `topico_id` | `uuid` | não | — | FK → `topicos_programaticos(id)` on delete restrict; `UNIQUE` |
| `disciplina_id` | `uuid` | não | — | FK → `disciplinas(id)` on delete restrict; redundante para consulta, consistente com o tópico (validado no domínio) |
| `status_texto` | `varchar(60)` | sim | — | Texto livre validado (até 60 caracteres), com sugestões na UI — `PD-012` decidida (opção A evoluível); preserva o valor digitado |
| `total_questoes` | `integer` | não | `0` | `CHECK (total_questoes >= 0)` |
| `certas` | `integer` | não | `0` | `CHECK (certas >= 0)` |
| `erradas` | `integer` | não | `0` | `CHECK (erradas >= 0)` |
| `brancas` | `integer` | não | `0` | `CHECK (brancas >= 0)`; **entrada independente** (não derivada de `total − certas − erradas`, ao contrário de “Em branco” em simulados) |
| `rendimento` | `numeric(9,6)` | sim | — | **Derivado**: `certas / total_questoes`; nulo se `total_questoes = 0` |
| `origem_importacao_id` | `uuid` | sim | — | — |
| `criado_em` / `atualizado_em` | `timestamptz` | não | `now()` | — |

**Índices/constraints:** `ux_desempenhos_topico_topico` único em `(topico_id)`; `ix_desempenhos_topico_disciplina` em `(disciplina_id)`; `CHECK (total_questoes = 0 AND certas = 0 AND erradas = 0 AND brancas = 0 OR total_questoes > 0)` (opcional); `CHECK (certas + erradas + brancas <= total_questoes)` — **validação proposta**, não evidenciada no Excel (`RN-CT-04`; confirmar antes de aplicar como constraint física).
**Carga inicial:** 77 registros (um por tópico dos blocos 1–10), todos com contadores zero e `rendimento = NULL` (no Excel, `#DIV/0!`).

#### `topicos_revisoes`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `desempenho_topico_id` | `uuid` | não | — | FK → `desempenhos_topico(id)` on delete cascade |
| `numero` | `smallint` | não | — | `CHECK (numero BETWEEN 1 AND 5)` |
| `concluida` | `boolean` | não | `false` | Marca da revisão (`PD-014`) |
| `data` | `date` | sim | — | Data opcional (`PD-014`) |

**Índices/constraints:** `ux_topicos_revisoes` único em `(desempenho_topico_id, numero)`.
**Carga inicial:** 5 posições por tópico (77 × 5 = 385 registros), todas `concluida = false`; nenhum dado de data no Excel.

#### `registros_aula`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `data` | `date` | não | — | Única por usuário (`ux_registros_aula_data` em `(usuario_id, data)`); chave temporal real (04/02/2024 a 27/04/2024 no histórico) |
| `dia_original` | `smallint` | sim | — | Número da coluna `C` (1..85, com salto do 55); rótulo importado, não é chave |
| `videoaula_segundos` | `integer` | não | — | `CHECK (videoaula_segundos >= 0)`; `A` era numérico em horas (0..24; soma 355) |
| `total_aula_segundos` | `integer` | não | `36000` | `CHECK (total_aula_segundos > 0)`; 10h em 84/84 |
| `concluido` | `boolean` | não | `false` | **Derivado**: `videoaula_segundos >= total_aula_segundos` (inferido 84/84); `B = sim/não` |
| `questoes` | `integer` | sim | — | `CHECK (questoes >= 0)`; preenchido nas linhas 5–38 (soma 418) |
| `pontos_liquidos` | `numeric(10,2)` | sim | — | **Decisão `PD-023` (opção A):** campo **manual opcional** quando `questoes > 0` (aceita positivo, zero ou negativo; 18 pares históricos com `F > 0` preservados, ex.: `14`, `-4`, `-6`); automático `G = 0` **apenas** quando `questoes = 0`; sem fórmula automática |
| `repo_aula_segundos` | `integer` | sim | — | **Derivado**: `videoaula_segundos − total_aula_segundos`; pode ser negativo; na importação, gravado somente nas linhas 5–52 (48 registros, soma −245h) e nulo nas linhas 53–88 para fidelidade (`PD-024`); em novos registros, sempre calculado |
| `horas_liquidas_segundos` | `integer` | sim | — | Sem regra/carga no Excel (`PD-024`); `CHECK (>= 0)` proposto |
| `horas_estudadas_segundos` | `integer` | sim | — | Sem regra/carga no Excel (`PD-024`); `CHECK (>= 0)` proposto |
| `origem_importacao_id` | `uuid` | sim | — | — |
| `criado_em` / `atualizado_em` | `timestamptz` | não | `now()` | — |

**Índices/constraints:** `ux_registros_aula_data` único em `(usuario_id, data)`; `ix_registros_aula_origem` em `(usuario_id, origem_importacao_id)`.
**Carga inicial:** 84 registros; 12 `sim`, 72 `não`; dias 1..54 e 56..85; `pontos_liquidos` preenchido nas linhas 5–38 (soma 99).

> **Nota de fidelidade:** o Excel informa `B = 'sim'/'não'` (texto) e `H = A−D` (48 linhas) sem fórmulas. O sistema armazena a forma derivada (`concluido`, `repo_aula_segundos`) e registra em `importacoes_alertas` qualquer divergência entre o valor importado e o derivado. Como 84/84 e 48/48 são consistentes, não há divergência no arquivo original.

---

### 4.4 Contexto `Avaliação`

#### `simulados`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `titulo` | `varchar(250)` | não | — | Título original (ex.: `SIMULADO INICIAL`, `2° Simulado Missão Papa Fox (v14)`) |
| `ordem` | `integer` | não | — | Ordem sequencial (posição do bloco: 1..17 no histórico) |
| `numero_original` | `integer` | sim | — | Valor original da coluna `A` (com deslocamentos; auditoria — `PD-005`) |
| `bloco_origem` | `smallint` | sim | — | Número do bloco no Excel (1..17), para rastreabilidade |
| `data_realizacao` | `date` | sim | — | Não existe no Excel; opcional proposto |
| `observacao` | `text` | sim | — | — |
| `total_questoes` | `integer` | não | `0` | **Derivado**: `Σ resultados.total_questoes`; `CHECK (>= 0)` |
| `total_certas` | `integer` | não | `0` | **Derivado**; `CHECK (>= 0)` |
| `total_erradas` | `integer` | não | `0` | **Derivado**; `CHECK (>= 0)` |
| `total_em_branco` | `integer` | não | `0` | **Derivado**: `total_questoes − total_certas − total_erradas` (não é `SUM` das linhas); `CHECK (>= 0)` proposto |
| `rendimento_total` | `numeric(9,6)` | sim | — | **Derivado**: `total_certas / total_questoes` (ponderado); nulo se total = 0 |
| `nivel_total` | `varchar(1)` | sim | — | **Derivado**: `CHECK (nivel_total IN ('1','2','3'))`; nulo se rendimento nulo |
| `origem_importacao_id` | `uuid` | sim | — | — |
| `criado_em` / `atualizado_em` | `timestamptz` | não | `now()` | — |

**Índices/constraints:** `ux_simulados_ordem` único em `(usuario_id, ordem)`; `ix_simulados_titulo` em `(usuario_id, lower(titulo))`.
**Carga inicial:** 17 simulados preenchidos; blocos 18–27 (modelos) não são importados (`RN-AF-06`). Totais em cache conferem com a tabela de `ANALISE-COMPLETA-EXCEL.md` §3.3.

#### `simulados_resultados`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `simulado_id` | `uuid` | não | — | FK → `simulados(id)` on delete cascade |
| `ordem` | `smallint` | não | — | Ordem da linha no bloco (1..20) |
| `disciplina_id` | `uuid` | sim | — | FK → `disciplinas(id)` on delete set null |
| `disciplina_texto` | `varchar(250)` | não | — | Texto original (preserva `Lingua portuguesa`, `Estatítisca`, `Raciocínio Logico ` etc.) |
| `total_questoes` | `integer` | não | `0` | `CHECK (total_questoes >= 0)` |
| `certas` | `integer` | não | `0` | `CHECK (certas >= 0)` |
| `erradas` | `integer` | não | `0` | `CHECK (erradas >= 0)` |
| `em_branco` | `integer` | não | `0` | **Derivado**: `total_questoes − certas − erradas`; `CHECK (em_branco >= 0)` proposto |
| `rendimento` | `numeric(9,6)` | sim | — | **Derivado**: `certas / total_questoes`; `CHECK (0 <= rendimento <= 1)` proposto; nulo se total = 0 |
| `nivel` | `varchar(1)` | sim | — | **Derivado**: `CHECK (nivel IN ('1','2','3'))` |
| `limite_inferior_nivel` | `numeric(5,4)` | sim | — | Exceção histórica: `0.51` no resultado do bloco 1, linha 11 (Raciocínio Lógico, célula `H11`); `NULL` = regra padrão `0.50` (`PD-002`) |

**Índices/constraints:** `ux_simulados_resultados_ordem` único em `(simulado_id, ordem)`; `ix_simulados_resultados_disciplina` em `(disciplina_id)`; `CHECK (certas + erradas <= total_questoes)` — validação proposta (confirmar com `RN-CT-04`; nos 220 resultados do arquivo não há violação).
**Carga inicial:** 220 resultados (blocos 1–7 e 9–14: 12 a 15 linhas; bloco 8: 16 linhas; blocos 15–17: 9 linhas; total 220). `nivel` é `'2'` para `G=50,00%` (ex.: SIMULADO 10) e `'3'` para `G=80,00%` (SIMULADO 4).

#### `checklists_revisao_simulado`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `nome` | `varchar(200)` | não | — | Ex.: `Revisão Simulados` |
| `observacao` | `varchar(500)` | sim | — | Ex.: `OBS: 20 Questões de cada assunto` (`PD-026`) |
| `origem_importacao_id` | `uuid` | sim | — | — |
| `criado_em` / `atualizado_em` | `timestamptz` | não | `now()` | — |

#### `checklist_revisao_itens`
| Coluna | Tipo | Nulo | Restrições / observações |
|---|---|---|---|
| `id` | `uuid` | não | PK |
| `checklist_id` | `uuid` | não | FK → `checklists_revisao_simulado(id)` on delete cascade |
| `disciplina_id` | `uuid` | sim | FK → `disciplinas(id)` on delete set null |
| `disciplina_texto` | `varchar(250)` | não | Texto original do bloco (preserva `Noções de Direto Constitucional` [sic]) |
| `ordem` | `smallint` | não | Ordem do tópico no bloco (≥ 1; reinicia por bloco) |
| `topico_id` | `uuid` | sim | FK → `topicos_programaticos(id)` on delete set null |
| `topico_texto` | `varchar(400)` | não | Texto original do tópico (preserva `\n`) |
| `status_texto` | `varchar(60)` | sim | **Decisão `PD-025` (opções A + C):** na importação preserva as 13 grafias originais (até 60 caracteres); novos registros aceitam texto livre validado com sugestões (datalist); `CPC 16` preservado como texto importado e sinalizado para revisão |
| `observacao` | `varchar(300)` | sim | — |

**Índices/constraints:** `CHECK (ordem > 0)`; `ux_checklist_itens_bloco_ordem` único em `(checklist_id, disciplina_texto, ordem)`; `ix_checklist_itens_disciplina` em `(checklist_id, disciplina_id)`.
**Carga inicial:** 1 checklist; 107 itens em 10 blocos; 43 com `status_texto` preenchido (13 grafias distintas preservadas literalmente: `Ok` 15, `Revisar` 6, `ESTUDAR**` 5, `OK` 4, `ok` 2, `Estudar` 2, `Terminar` 2, `Revisar > 100` 2, `Revisar > 50` 1, `Estudar**` 1, `estudar hj` 1, `Estudar 10x mais` 1, `CPC 16` 1 — sem normalização). A observação `20 Questões de cada assunto` fica em `checklists_revisao_simulado.observacao` (`PD-026`, aberta), não em item.

---

### 4.5 Contexto `MateriaisLeitura`

#### `materiais_estudo`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `disciplina_id` | `uuid` | sim | — | FK → `disciplinas(id)` on delete set null |
| `disciplina_texto` | `varchar(400)` | sim | — | Texto original (ex.: `"Português\nVariados: Domínio Da Estrutura Diafórica"`) |
| `tipo` | `varchar(50)` | não | — | Ex.: `PDF` (texto livre; sem lista fechada na planilha) |
| `titulo` | `varchar(400)` | não | — | Ex.: `Aula 1 – Compreensão e Interpretação de Textos Gêneros` |
| `autor_professor` | `varchar(250)` | sim | — | — |
| `editora` | `varchar(200)` | sim | — | — |
| `ano` | `smallint` | sim | — | `CHECK (ano IS NULL OR ano BETWEEN 1900 AND 2100)` proposto |
| `ativo` | `boolean` | não | `true` | Soft delete |
| `origem_importacao_id` | `uuid` | sim | — | — |
| `criado_em` / `atualizado_em` | `timestamptz` | não | `now()` | — |

**Índices:** `ix_materiais_estudo_disciplina` em `(disciplina_id)`; `ix_materiais_estudo_titulo_lower` em `(lower(titulo))`; opcional `pg_trgm` para busca textual.
**Carga inicial:** 1 registro.

#### `progressos_leitura_pdf`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `nome` | `varchar(200)` | não | — | Ex.: `Revisão PDF Projeto Missão` |
| `origem_importacao_id` | `uuid` | sim | — | — |
| `criado_em` / `atualizado_em` | `timestamptz` | não | `now()` | — |

#### `progressos_leitura_pdf_itens`
| Coluna | Tipo | Nulo | Restrições / observações |
|---|---|---|---|
| `id` | `uuid` | não | PK |
| `progresso_id` | `uuid` | não | FK → `progressos_leitura_pdf(id)` on delete cascade |
| `ordem` | `smallint` | não | Ordem da linha (1..12; ≥ 1) |
| `disciplina_id` | `uuid` | sim | FK → `disciplinas(id)` on delete set null |
| `disciplina_texto` | `varchar(200)` | não | Texto original (ex.: `Direito Proc Penal`, `Leis especiais`, `Português`) |
| `total_pdfs` | `integer` | não | `CHECK (total_pdfs >= 0)`; `B` |
| `lidos` | `integer` | não | `CHECK (lidos >= 0)`; `C`; `CHECK (lidos <= total_pdfs)` proposto |
| `ultima_leitura` | `date` | sim | `E` (15/07/2025 a 23/07/2025 em 8 linhas; vazia em 4) |
| `pendentes_importado` | `integer` | sim | **Somente importação (`PD-018`, decidida — opção C):** valor da coluna `D` preservado quando divergir de `total_pdfs − lidos` (ex.: `0` em Arquivologia); `NULL` quando consistente. A divergência gera alerta (`DIVERGENCIA`) e o valor calculado continua sendo usado no indicador principal |

**Índices/constraints:** `CHECK (ordem > 0)`; `ux_progressos_pdf_itens_ordem` único em `(progresso_id, ordem)`; `ix_progressos_pdf_itens_disciplina` em `(progresso_id, disciplina_id)`.
**Valores derivados (calculados, não persistidos):** `pendentes = total_pdfs − lidos` (na leitura; Arquivologia = `11`); `progresso = lidos / total_pdfs` (nulo se total = 0); totais do painel `Σ total_pdfs = 147`, `Σ lidos = 45`, **Pendentes reais** `Σ(B−C) = 102` (`102/147 = 69,39%`) — indicador principal/ponderado — e **KPI legado** `1 − média(progresso) = 56,94%`, mantido e rotulado (`RN-RP-03`, `PD-017`, decidida — opção A + métrica complementar); soma de `pendentes_importado` (quando presente) ou da coluna `D` original = 91, preservada para auditoria (`PD-018`). `D13 = 0` não é “corrigido” na importação.

#### `analises_materia`
| Coluna | Tipo | Nulo | Restrições / observações |
|---|---|---|---|
| `id` | `uuid` | não | PK |
| `tema_pdf` | `varchar(400)` | não | Conteúdo da coluna `A` (`PDF`) — tema analisado; nos 3 registros, temas de Contabilidade |
| `disciplina_id` | `uuid` | sim | FK → `disciplinas(id)` on delete set null |
| `disciplina_texto` | `varchar(200)` | sim | Conteúdo da coluna `B` (`Tema/Disciplina`) — ex.: `'Contabilidade '` (espaço final preservado) |
| `data_inicio` | `date` | sim | `C` |
| `data_termino` | `date` | sim | `D` |
| `status_texto` | `varchar(100)` | sim | `E` — texto livre; ex.: `concluido` (sem acento) |
| `ultima_revisao` | `date` | sim | `F` |
| `observacoes` | `text` | sim | `G` |
| `origem_importacao_id` | `uuid` | sim | — |
| `criado_em` / `atualizado_em` | `timestamptz` | não | — |

**Índices/constraints:** `ix_analises_materia_disciplina` em `(disciplina_id)`; `ix_analises_materia_status` em `(status_texto)`; `CHECK (data_termino IS NULL OR data_inicio IS NULL OR data_termino >= data_inicio)` — proposto.
**Carga inicial:** 3 registros (A2:A4 = temas; `B = 'Contabilidade '`; `E = 'concluido'`; demais colunas vazias).

---

### 4.6 Contexto `Importacao`

#### `importacoes_excel`
| Coluna | Tipo | Nulo | Default | Restrições / observações |
|---|---|---|---|---|
| `id` | `uuid` | não | app | PK |
| `usuario_id` | `uuid` | não | — | FK → `usuarios(id)` on delete cascade; tenant dono do job |
| `nome_arquivo` | `varchar(260)` | não | — | Nome enviado (não usar como caminho) |
| `hash_sha256` | `char(64)` | não | — | `CHECK (hash_sha256 ~ '^[0-9A-Fa-f]{64}$')`; hash do arquivo recebido |
| `tamanho_bytes` | `bigint` | não | — | `CHECK (tamanho_bytes > 0)` |
| `status` | `varchar(30)` | não | `PROCESSANDO` | `CHECK (status IN ('PROCESSANDO','AGUARDANDO_CONFIRMACAO','CONCLUIDA','FALHOU','CANCELADA'))` |
| `iniciada_em` | `timestamptz` | não | `now()` | — |
| `finalizada_em` | `timestamptz` | sim | — | — |
| `resumo` | `jsonb` | sim | — | Contagens e metadados por aba/recurso (ex.: fórmulas, linhas, alertas) |
| `mensagem_erro` | `text` | sim | — | — |

**Índices/constraints:** `ux_importacoes_hash` único em `(usuario_id, hash_sha256)` — **decidido (`PD-030`, opção A)**: o hash é único **por usuário**; reenvio do mesmo arquivo pelo mesmo usuário retorna o job existente (`200 OK`) sem criar job nem duplicar dados, enquanto outro usuário pode importar o mesmo arquivo com job próprio; `ix_importacoes_excel_status` em `(usuario_id, status)`. Não há reimportação forçada no MVP.

#### `importacoes_alertas`
| Coluna | Tipo | Nulo | Restrições / observações |
|---|---|---|---|
| `id` | `uuid` | não | PK |
| `importacao_id` | `uuid` | não | FK → `importacoes_excel(id)` on delete cascade |
| `aba` | `varchar(100)` | não | Nome da aba (ex.: `CONTROLE DE HORAS`) |
| `celula` | `varchar(50)` | sim | Célula/intervalo (ex.: `D13`, `H11`, `K5:K200`, `drawing1`) |
| `codigo` | `varchar(60)` | não | Código estável (ex.: `PD-018_D13_CONSTANTE`, `CF_INVALIDA`, `GRAFICO_REF`) |
| `tipo` | `varchar(20)` | não | `CHECK (tipo IN ('DEFEITO','DIVERGENCIA','PENDENCIA','RESIDUO','VALIDACAO'))` |
| `severidade` | `varchar(12)` | não | `CHECK (severidade IN ('INFO','ATENCAO','BLOQUEANTE'))`; `BLOQUEANTE` reservado a falhas estruturais que impedem a promoção (arquivo inválido/corrompido, violação de integridade); divergências conhecidas da Fase 0 (`D13`, metas 42h/50h, estratégias) usam `DIVERGENCIA` com `INFO`/`ATENCAO` |
| `mensagem` | `text` | não | Descrição legível |
| `regra_relacionada` | `varchar(20)` | sim | Ex.: `RN-RP-01` |
| `pendencia_relacionada` | `varchar(20)` | sim | Ex.: `PD-018` (código histórico do alerta) ou `PD-xxx` de pendência ainda aberta |

**Índices/constraints:** `ix_importacoes_alertas_importacao` em `(importacao_id)`; `ix_importacoes_alertas_codigo` em `(importacao_id, codigo)`; `ix_importacoes_alertas_severidade` em `(importacao_id, severidade)`.

#### `importacoes_staging`
| Coluna | Tipo | Nulo | Restrições / observações |
|---|---|---|---|
| `id` | `bigserial` | não | PK (volume alto; descartável) |
| `importacao_id` | `uuid` | não | FK → `importacoes_excel(id)` on delete cascade |
| `aba` | `varchar(100)` | não | — |
| `linha` | `integer` | não | 1-based |
| `coluna` | `varchar(10)` | não | Ex.: `A`, `AB` |
| `valor` | `jsonb` | sim | Valor da célula em cache (número/texto/data serializada) |
| `formula` | `text` | sim | Fórmula original (quando existir), sem execução |

**Índices:** `ix_importacoes_staging_importacao_aba_linha` em `(importacao_id, aba, linha)`.  
**Uso:** staging para pré-visualização e mapeamento; pode ser limpo após a conclusão (`CONCLUIDA`) conforme política de retenção. Não é schema de domínio.

---

## 5. Mapeamento planilha → tabelas (carga inicial)

| Aba | Origem | Destino | Volume | Alertas/observações de importação |
|---|---|---|---:|---|
| 1 `AFERIÇÃO DE RENDIMENTO` | blocos 1–17 preenchidos | `simulados` + `simulados_resultados` | 17 + 220 | Blocos 18–27 ignorados (`RN-AF-06`, `PD-004`); `H11 = 0,51` (`PD-002`); `F3:F17` constantes (`PD-003`); numeração/títulos (`PD-005`); 27 gráficos (`PD-004`) — `PD-002`..`PD-005` abertas (Fase 4) |
| 2 `PLANO DE ESTUDO` | grade `B5:N16`, `B24:N24`, `N25`, `Q3:S13`, `H26:J33`, `S33:S35`, imagens | `planos_estudo_semanal` (1), `planos_metas_dia` (7), `planos_blocos_horario` (44), `planos_blocos_foco` (7), `estrategias_questoes` (2) + grupos (3) + itens (15) | 1 + 7 + 44 + 7 + 2 + 3 + 15 = 79 | Meta 42h snapshot × grade 67h com alerta (`PD-006` decidida); snapshot 50h (`PD-007`); blocos de foco como itens independentes (`PD-009`); estratégias versionadas `image2`/`image3`, uma ativa por vez (`PD-008`); CF quebrada (`PD-011` aberta); imagem 1 em `descricao` |
| 3 `GERENCIAMENTO` | blocos 1–10 | `disciplinas` (10) + `topicos_programaticos` (77) + `desempenhos_topico` (77) + `topicos_revisoes` (385 posições) | 10 + 77 + 77 + 385 | Catálogo canônico por usuário (10 disciplinas + aliases, `PD-027`); `status_texto` livre validado (`PD-012` decidida); blocos 11–21 ignorados (`PD-015` aberta); CF inválida (`PD-013` aberta); revisões sem semântica (`PD-014` aberta); `#DIV/0!` → `rendimento = NULL` |
| 4 `CONTROLE DE HORAS` | linhas 5–71 | `registros_horas_semanal` (67) + `registros_horas_dia` (469) | 67 + 469 | Meta 42h snapshot (`I2`); snapshot de metas diárias 6/8 = 50h (`B2:I2`) com alerta de divergência (`PD-007` decidida); lacuna/rótulos/resíduos (`PD-016` aberta); `PROVA FINAL` ignorado; linhas 72–200 não importadas |
| 5 `REVISÃO PDF PROJETO MISSÃO` | `A2:G13` | `progressos_leitura_pdf` (1) + `progressos_leitura_pdf_itens` (12) | 1 + 12 | `D13 = 0` preservado em `pendentes_importado` e `pendentes = 11` calculado, com alerta (`PD-018` decidida); KPI legado 56,94% + Pendentes reais 102/147 = 69,39% (`PD-017` decidida); DV ignorada (`PD-019` aberta) |
| 6 `MATERIAL DE ESTUDO` | `A2:C2` | `materiais_estudo` | 1 | Disciplina composta com `\n` preservada (`PD-020`) |
| 7 `ANÁLISE DE MATÉRIAS` | `A2:A4` | `analises_materia` | 3 | Status `concluido` livre; campos vazios (`PD-020`) |
| 8 `PLANEJAMENTO DAS MATERIAS` | somente imagens | nenhuma tabela de dados | 0 | Imagens referenciadas em `docs`/`ANALISE` (`PD-010` aberta) |
| 9 `RAIO X PF` | 10 blocos | `snapshots_raio_x` (1) + `itens_raio_x` (174) | 1 + 174 | LP linha 74 (`PD-021` aberta); `E61` texto; snapshot estático (`PD-022` aberta); nomes normalizados via catálogo canônico/aliases (`PD-027` decidida), divergências em `aliases_pendentes` |
| 10 `FINAL` | linhas 5–88 | `registros_aula` (84) | 84 | Dia 55 ausente; `F/G` até 38; `H` até 52; `I/J` vazios (`PD-024` aberta); `G` manual opcional quando `F > 0`, `0` automático só se `F = 0` (`PD-023` decidida); 18 pares históricos preservados |
| 11 `Revisão Simulados` | 10 blocos, 3 faixas | `checklists_revisao_simulado` (1) + `checklist_revisao_itens` (107) | 1 + 107 | 43 status em 13 grafias originais preservadas (`PD-025` decidida); `CPC 16` sinalizado; `G23` em `observacao` (`PD-026` aberta) |
| Transversal | arquivo `.xlsx` | `importacoes_excel`, `importacoes_alertas`, `importacoes_staging`, `usuarios` (§4.0) | 1 job + alertas | SHA-256 deve ser `9B04EFADB6C4049B21CAD2C91B28BAAF13430CE34B1D14127500B6D83598FDCD` para o arquivo original; hash único **por usuário** (`(usuario_id, hash_sha256)` — `PD-030` decidida); cache como baseline + recálculo validado + alerta de divergência; fila `aliases_pendentes` (`PD-027`) |

**Volume total após a carga inicial:** **1.785 registros de domínio** por usuário importador (fora `importacoes_excel`, staging e alertas, e sem contar `disciplinas_alias`, `aliases_pendentes`, as tabelas de `IdentidadeAcesso` — `usuarios`, `email_verification_codes`, `refresh_tokens`, `usuarios_logins_externos` — e possíveis snapshots adicionais). Conferência: 237 (simulados + resultados) + 79 (plano, metas, blocos, blocos de foco, estratégias, grupos e itens) + 549 (disciplinas, tópicos, desempenhos, revisões) + 536 (semanas + dias) + 13 (PDFs) + 1 (material) + 3 (análises) + 175 (Raio X) + 84 (aulas) + 108 (checklist + itens) = **1.785**. Incluindo o job de importação (`importacoes_excel`), o total é **1.786 registros**.

---

## 6. Consultas e read models

Não há necessidade de banco separado de leitura no MVP. As consultas agregadas podem ser feitas por projeções EF Core/LINQ ou views SQL (a definir na implementação), sempre filtradas por `usuario_id` (tenant) e sem agregar dados de usuários distintos. Views sugeridas (opcionais):

| View / consulta | Conteúdo | Regras |
|---|---|---|
| `vw_controle_horas_totais` | Por ano: soma de `horas_cumpridas_segundos`, nº de semanas; total geral (1.633,45h) | `RN-CH-03` |
| `vw_pdf_resumo` | `Σ total_pdfs` (147), `Σ lidos` (45), **Pendentes reais** `Σ(total_pdfs − lidos)` (102 = 69,39%), **KPI legado** `1 − avg(lidos/total)` (56,94%), soma `pendentes_importado` (91) e divergências (`D13 = 0` × `pendentes = 11`) | `RN-RP-01..03`, `PD-017`, `PD-018` |
| `vw_simulados_resumo` | `simulados` com totais derivados; último por `ordem`; rendimento total | `RN-AF-05` |
| `vw_raio_x_totais` | Por snapshot e disciplina: soma de quantidade, nº de tópicos, soma de percentual | `RN-RX-02`, `RN-RX-03` |
| `vw_gerenciamento_totais` | Por disciplina: somas de `total_questoes/certas/erradas/brancas` e rendimento ponderado | `RN-GE-03` |

**Recomendação de índices adicionais para consultas:** `simulados (ordem)`, `registros_horas_semanal (ano)`, `itens_raio_x (snapshot_id, disciplina_texto)`, `registros_aula (data)`, `checklist_revisao_itens (checklist_id, status_texto)`.

---

## 7. Regras de integridade e transações

1. **Agregados:** alterações em raiz + filhas ocorrem na mesma transação (ex.: simulado + resultados + totais derivados; semana + dias + totais; plano + blocos + metas).
2. **Totais derivados:** sempre recalculados a partir das filhas antes do commit; nunca aceitos do cliente.
3. **Exclusão:** `disciplinas`/`topicos_programaticos` com histórico são apenas inativados; `ON DELETE RESTRICT` nas FKs de desempenho e simulado/checklist quando houver vínculo canônico. Em itens de snapshot/checklist/resultados, a FK canônica é `SET NULL` (o texto original permanece).
4. **Importação (`PD-027`, `PD-030`):** a promoção é uma única transação: cria/atualiza o catálogo canônico do usuário (`disciplinas` + `disciplinas_alias`), tópicos, aggregates, alertas e itens de `aliases_pendentes`; em falha, rollback completo (tabelas de domínio em 0) e job `FALHOU`. O staging não é visível às consultas de domínio.
5. **Idempotência (`PD-030`, decidida — opção A):** `ux_importacoes_hash` único em `(usuario_id, hash_sha256)`; novo upload do mesmo arquivo pelo mesmo usuário retorna o job existente (`200 OK` com `id`, `status`, `hashSha256`) sem criar job nem duplicar dados; outro usuário pode registrar o mesmo arquivo em seu próprio escopo. Não há reimportação forçada no MVP.
6. **Concorrência:** edições concorrentes no mesmo aggregate geram `409 Conflict` via `xmin`.
7. **Auditoria de importação:** cada alerta referencia aba/célula e, quando aplicável, `RN-xxx` e `PD-xxx` (código de origem); `tipo` (`DEFEITO`/`DIVERGENCIA`/`PENDENCIA`/`RESIDUO`/`VALIDACAO`) e `severidade` (`INFO`/`ATENCAO`/`BLOQUEANTE`) são obrigatórios; o cache da planilha é baseline histórico e o recálculo divergente gera `DIVERGENCIA`.
8. **Multi-tenancy (`PD-028`):** `usuario_id` obrigatório em todas as tabelas de domínio e em `importacoes_excel`; Global Query Filter + RLS; nenhum registro de outro usuário é visível ou alterável (tratado como `404`); `usuario_id` vem exclusivamente do token (`sub`).
9. **Identidade (`PD-028`):** `usuarios` é a raiz do tenant; `email_verification_codes` mantém OTP hasheado, 15 min, 5 tentativas e uso único; `refresh_tokens` é rotativo (hash SHA-256, `substituido_por_id`), com revogação em logout/rotação/bloqueio; reutilização de token rotacionado revoga a família; `usuarios_logins_externos` garante no máximo um vínculo por provedor por usuário e unicidade de `(provedor, provedor_user_id)`. Exclusão/anonimização de conta (LGPD) remove os dados do tenant por cascata a partir de `usuarios`.
10. **Estratégias (`PD-008`):** `ux_estrategias_questoes_ativa` garante no máximo uma estratégia ativa por usuário; a ativação desativa a anterior na mesma transação.
11. **Catálogo canônico (`PD-027`):** cada usuário possui seu próprio catálogo de 10 disciplinas + aliases, criado na confirmação da importação; `disciplinas_alias` e `disciplinas` são escopados por `usuario_id`.

---

## 8. Decisões da Fase 0 aplicadas ao modelo e pendências abertas

### 8.1 Decisões aplicadas (21/12/2026)

| Pendência | Alteração aplicada no schema/regras |
|---|---|
| PD-006 / PD-007 | `planos_estudo_semanal.meta_semanal_snapshot_segundos` (42h) e `metas_diarias_informadas` (50h) para planos históricos; novos planos sem snapshot e com `metaSemanal = Σ metas diárias`; alertas informativos frente à grade (67h) e a `I2` (42h); `registros_horas_semanal.meta_segundos` mantém snapshot de 42h. |
| PD-008 | `estrategias_questoes.versao` obrigatória e única por usuário; `ux_estrategias_questoes_ativa` único parcial em `(usuario_id, ativa) WHERE ativa`; duas versões (`image2`, `image3`) importadas e rotuladas sem mesclagem; ativação explícita. |
| PD-009 | `planos_blocos_foco` mantido como N itens independentes (3 `POSICAO` + 4 `DISCIPLINA_PRIORIZADA`), sem vínculo obrigatório com a grade nem com `disciplinas`. |
| PD-012 / PD-025 | `desempenhos_topico.status_texto` e `checklist_revisao_itens.status_texto` como `varchar(60)` livre validado, com sugestões na UI; importação preserva literalmente as 13 grafias do checklist; sem enum fechado no MVP. |
| PD-017 / PD-018 | Sem tabela nova: `pendentes_importado` preservado (`D13 = 0`), `pendentes = total_pdfs − lidos` calculado na leitura; o domínio/DTO expõem `IndicadorTotalQueFaltamLegado` (56,94%) e `IndicadorPendentesReais` (102/147 = 69,39%). |
| PD-023 | `registros_aula.pontos_liquidos` manual opcional quando `questoes > 0`; `0` automático apenas quando `questoes = 0`; 18 pares históricos preservados. |
| PD-027 | `disciplinas` + `disciplinas_alias` por usuário (10 disciplinas canônicas + aliases explícitos) e nova tabela `aliases_pendentes` (fila de revisão); promoção do catálogo na transação de confirmação. |
| PD-028 | Nova seção §4.0 (`usuarios`, `email_verification_codes`, `refresh_tokens`, `usuarios_logins_externos`); `usuario_id` em todas as tabelas de domínio e em `importacoes_excel`; unicidades por usuário; Global Query Filter + RLS. |
| PD-029 | Sem impacto no schema (PWA instalável, sem escrita offline; nenhuma tabela de outbox/fila local). |
| PD-030 | `ux_importacoes_hash` único em `(usuario_id, hash_sha256)` para idempotência por usuário; cache como baseline + alertas de divergência; sem reimportação forçada. |

### 8.2 Pendências abertas que ainda podem alterar o modelo

| Pendência | Alteração potencial no schema |
|---|---|
| PD-001..PD-005 | Sem impacto estrutural previsto (legenda de níveis, exceção `H11` já modelada em `limite_inferior_nivel`, `F3:F17`, gráficos e numeração de simulados são regras/exibição). |
| PD-010 / PD-011 | Planejamento visual (imagens) e formatação condicional quebrada: sem impacto previsto; `planos_estudo_semanal.descricao` cobre observações da imagem 1. |
| PD-013 / PD-014 / PD-015 | `PD-014`: se a revisão for booleana, remover `topicos_revisoes.data`; se contador, substituir por `revisoes_realizadas`; `PD-013`/`PD-015` (CF e blocos 11–21) sem impacto estrutural. |
| PD-016 | Lacuna/rótulos de semanas: pode exigir coluna de observação/ajuste em `registros_horas_semanal` (`data_inicio`/`data_fim` já opcionais). |
| PD-019 / PD-020 | Validação da aba 5 e escopo de materiais/análise: `PD-020` pode reduzir colunas/entidades não usadas (`materiais_estudo`, `analises_materia`). |
| PD-021 / PD-022 | Raio X: `PD-022` define se novos snapshots são a única forma de alteração; sem impacto estrutural previsto. |
| PD-024 | Campos `horas_liquidas_segundos`/`horas_estudadas_segundos` e tratamento do dia 55: possível definição de cálculo ou criação de coluna de dia original (`dia_original` já existe). |
| PD-026 | Observação `20 Questões de cada assunto`: hoje em `checklists_revisao_simulado.observacao`; se virar regra de cálculo, pode gerar campo/entidade adicional. |

---

## 9. Resumo de constraints propostas (não evidenciadas no Excel)

Estas validações **não existem na planilha** (`RN-CT-04`) e devem ser confirmadas antes de virarem `CHECK`/regras de API:

- `simulados_resultados`: `certas + erradas <= total_questoes`;
- `desempenhos_topico`: `certas + erradas + brancas <= total_questoes`;
- `progressos_leitura_pdf_itens`: `lidos <= total_pdfs`;
- `planos_blocos_horario`: sem sobreposição de horários no mesmo dia (regra de aplicação);
- `registros_aula`: `videoaula_segundos <= 86400`; `total_aula_segundos > 0`; data única;
- `materiais_estudo`: `ano` entre 1900 e 2100; título/tipo obrigatórios;
- `analises_materia`: `data_termino >= data_inicio` quando ambas presentes;
- `simulados`: título não vazio; até 20 resultados por simulado;
- `itens_raio_x`: percentual/acumulado entre 0 e 1; quantidade ≥ 0;
- `registros_horas_dia`: `duracao_segundos` entre 0 e 86.400 (24h);
- `usuarios`: `user_name` e `email` únicos case-insensitive (`lower(...)`); `status` válido; `consentimento_lgpd_em` obrigatório no cadastro local (regra de aplicação);
- `email_verification_codes`: `tentativas` entre 0 e 5; `expira_em > criado_em`;
- `refresh_tokens`: `token_hash` único; `expira_em > criado_em`;
- `aliases_pendentes`: `status` válido (`PENDENTE`/`CONFIRMADO`/`IGNORADO`);
- `planos_estudo_semanal`: `meta_semanal_snapshot_segundos >= 0`;
- `registros_aula`: `pontos_liquidos = 0` quando `questoes = 0` (regra de domínio).

Qualquer constraint proposta que rejeite um dado histórico importado deve ser relaxada ou tratada como alerta de importação — nunca descartar o dado original.
