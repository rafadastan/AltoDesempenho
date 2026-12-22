# Contratos de API

**Sistema:** Alto Desempenho Concursos (`StudySystem`)  
**Backend:** ASP.NET Core / .NET 10 LTS  
**Base URL:** `/api/v1`  
**Fonte:** `docs/PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx`  
**Documentos relacionados:** `ESPECIFICACAO-FUNCIONAL.md`, `CASOS-DE-USO.md`, `MODELAGEM-DDD.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API-AUTH.md` (contrato canônico de autenticação SaaS), `PENDENCIAS-E-DUVIDAS.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md`  
**Status:** contrato-alvo documentado; nenhum endpoint foi implementado nesta etapa. **Fase 0 concluída em 21/12/2026:** o contrato incorpora as 13 decisões — autenticação SaaS/multi-tenant (`PD-028`), idempotência por hash por usuário (`PD-030`), catálogo canônico e fila de revisão (`PD-027`), estratégias versionadas (`PD-008`), dois indicadores de PDFs (`PD-017`/`PD-018`), pontos líquidos manuais (`PD-023`) e status livres validados (`PD-012`/`PD-025`). A especificação OpenAPI 3.1 será gerada a partir da implementação e mantida compatível com este documento.

---

## 1. Escopo e princípios

1. **Recurso, não entidade:** os endpoints expõem DTOs (`*Dto`), nunca aggregates/entidades de domínio do EF Core.
2. **Contrato primeiro:** DTOs, códigos de erro e validações são definidos antes do frontend; o backend é a autoridade das regras de cálculo e validações.
3. **Fidelidade ao legado:** campos derivados de regras confirmadas são calculados pelo servidor; valores históricos especiais (`D13 = 0`, exceção `H11`, preenchimento parcial de `F/G/H` da aba `FINAL`, snapshot do Raio X) são preservados e sinalizados, nunca “corrigidos” silenciosamente.
4. **Pendências explícitas e divergências rotuladas:** respostas devolvem `avisos[]` (i) com `tipo = "PENDENCIA"` e código `PD-xxx` somente quando o dado/indicador ainda depende de uma das **17 pendências abertas** (`PD-001`..`PD-005`, `PD-010`, `PD-011`, `PD-013`..`PD-016`, `PD-019`..`PD-022`, `PD-024`, `PD-026`), e (ii) com `tipo = "DIVERGENCIA"` (informativo) para divergências históricas conhecidas e já decididas (ex.: meta 42h × grade 67h, `D13 = 0`, dois indicadores de PDFs). A API não escolhe interpretação alternativa por conta própria.
5. **Idioma:** recursos e campos JSON em português, `camelCase`; mensagens de erro em pt-BR; códigos de erro estáveis em `UPPER_SNAKE_CASE`.
6. **Sem estado de sessão no servidor:** cada requisição é autenticada/autorizada por `Authorization: Bearer <accessToken>` (JWT curto); não há cookie de sessão. A renovação usa refresh token opaco, rotativo e persistido apenas como hash (`CONTRATOS-API-AUTH.md`).
7. **Nada de código ou persistência nesta etapa:** este documento descreve rotas, payloads, respostas e erros previstos; tabelas citadas remetem a `MODELO-DE-DADOS.md`.

### 1.1 Tipos e formatos

| Tipo | Formato | Exemplo | Observação |
|---|---|---|---|
| IDs | UUID em string | `"3f1c0a8e-6c2b-4d9a-9d0e-2f7b1a4c8e11"` | Gerado pela aplicação |
| Datas civis | `YYYY-MM-DD` (`date`) | `"2026-12-21"` | Sem fuso horário |
| Horas do dia | `HH:mm` | `"06:00"` | Apenas em `horaInicio`/`horaFim` de blocos |
| Instantes | ISO 8601 UTC | `"2026-12-21T18:30:00Z"` | `criadoEm`, `atualizadoEm`, `iniciadaEm`, `finalizadaEm` |
| Durações | inteiro em **segundos** | `21600` (6h), `151200` (42h), `241200` (67h) | Campos com sufixo `Segundos`; nunca `time` para somas > 24h (`RN-CT-03`) |
| Percentuais / rendimentos | número decimal (fração) | `0.525` = 52,5% | `numeric(9,6)`; Raio X usa 4 casas (`numeric(6,4)`, ex.: `0.1300`) |
| Níveis | string `"1"`, `"2"`, `"3"` | `"2"` | Texto, conforme `RN-AF-04`; legenda pendente `PD-001` |
| Status de importação | `PROCESSANDO`, `AGUARDANDO_CONFIRMACAO`, `CONCLUIDA`, `FALHOU`, `CANCELADA` | `"AGUARDANDO_CONFIRMACAO"` | `MODELO-DE-DADOS.md` §3 |
| Tipo de alerta | `DEFEITO`, `DIVERGENCIA`, `PENDENCIA`, `RESIDUO`, `VALIDACAO` | `"DIVERGENCIA"` | Idem |
| Tipo de aviso (`avisos[]`) | `PENDENCIA`, `DIVERGENCIA` | `"PENDENCIA"` | `PENDENCIA` = decisão aberta; `DIVERGENCIA` = comportamento decidido na Fase 0 apenas informado (§1.7) |
| Status de alias pendente | `PENDENTE`, `CONFIRMADO`, `IGNORADO` | `"PENDENTE"` | Fila `aliases_pendentes` (`PD-027`) |
| Texto livre legado | string sem normalização | `"Contabilidade "`, `"concluido"`, `"CPC 16"` | Preservado exatamente como importado; `statusTexto` de tópico/checklist validado em até 60 caracteres |
| `null` | `null` | `"rendimento": null` | Ausência de dado/divisão por zero; nunca `NaN`, `Infinity` ou `"#DIV/0!"` |

**Regra de arredondamento:** cálculos internos usam precisão total; a serialização de percentuais usa até 6 casas decimais (`numeric(9,6)`), exceto o snapshot do Raio X, que preserva 2 casas half-up (`numeric(6,4)`), conforme `RN-RX-02`/`RN-RX-03`. O frontend formata para exibição (`52,5%`, `52,50%`, `6h`, `06:00`).

### 1.2 Base URL, versionamento e formatos de mídia

- **Base:** `https://{host}/api/v1`
- **Versionamento:** o número da versão fica no caminho (`v1`). Mudanças incompatíveis geram `/api/v2`; campos novos opcionais e novos valores de aviso são compatíveis com `v1`.
- **Requisição:** `Content-Type: application/json; charset=utf-8` (exceto upload, que usa `multipart/form-data`).
- **Resposta:** `Content-Type: application/json; charset=utf-8`; erros usam `application/problem+json`.
- **Métodos:** `GET`, `POST`, `PUT`, `DELETE`; atualizações parciais de recursos filhos usam `PUT` no sub-recurso quando o payload substitui o conjunto (`metas-diarias`, `resultados`). `PATCH` não é usado no MVP.
- **Nomes:** rotas em `kebab-case`, plural, em português; campos e parâmetros de consulta em `camelCase`.

### 1.3 Autenticação e autorização (SaaS multiusuário — `PD-028` decidida)

- **Decisão (`PD-028`, opção B+C — 21/12/2026):** o sistema é um SaaS multiusuário; não existe modo single-user nem dados compartilhados. O contrato completo de cadastro, OTP, login local, login social (Google/Apple), refresh, logout e erros está em **`CONTRATOS-API-AUTH.md`** (canônico).
- **Endpoints públicos:** `/health/live`, `/health/ready` e os endpoints públicos de `/api/v1/auth/*` (`register`, `verify-email`, `resend-verification-code`, `login`, `external/google`, `external/apple`, `refresh`); `logout` exige access token. Todos os demais endpoints de `/api/v1/*` exigem `Authorization: Bearer <accessToken>` válido.
- **Respostas de autenticação:** `401 NAO_AUTENTICADO` (token ausente/expirado/inválido), `401 CREDENCIAIS_INVALIDAS`, `401 TOKEN_EXTERNO_INVALIDO`, `403 EMAIL_NOT_CONFIRMED`, `403 CONTA_BLOQUEADA`, `403 ACESSO_NEGADO`.
- **Isolamento multi-tenant:** o `usuario_id` vem exclusivamente da claim `sub` do access token — nunca do corpo, query ou rota. Global Query Filter no EF Core + Row-Level Security no PostgreSQL (`SET LOCAL app.usuario_id`); registro de outro usuário é tratado como inexistente (`404 RECURSO_NAO_ENCONTRADO`, nunca `403`). Todas as unicidades de negócio são por usuário (`(usuario_id, ...)`).
- **Papéis:** `Estudante` (todos os módulos de estudo/importação do próprio tenant); não há papel administrativo no MVP. A política de autorização é declarada por endpoint na matriz §4.
- **CORS:** origens do frontend configuradas por ambiente; credenciais (cookies) não são usadas; o refresh token trafega no corpo JSON.
- **Cabeçalhos:** `Authorization: Bearer <accessToken>` em requisições autenticadas; `Retry-After` em `429 RATE_LIMIT_EXCEEDED` (ex.: reenvio de OTP durante o cooldown de 60 s).

### 1.4 Correlação, idempotência e cabeçalhos

| Cabeçalho | Direção | Descrição |
|---|---|---|
| `Authorization` | requisição | `Bearer <accessToken>` obrigatório em todos os endpoints de negócio e em `POST /api/v1/auth/logout`. |
| `X-Correlation-Id` | requisição/resposta | Opcional na entrada (UUID ou string ≤ 64 chars); o servidor ecoa o valor ou gera um novo. Também é gravado nos logs estruturados. |
| `traceId` | corpo do erro | Identificador de rastreamento do `ProblemDetails`; corresponde ao `Activity.Current.Id` ou `HttpContext.TraceIdentifier`. |
| `Idempotency-Key` | requisição | Opcional em `POST /importacoes/excel` e `POST /importacoes/{id}/confirmar`; repetição com a mesma chave e mesmo usuário devolve a resposta original (mesmo status/corpo) por 24h (proposto; reforça `CA-M01-04`, `PD-030`). |
| `ETag` / `If-Match` | resposta/requisição | Concorrência otimista em recursos editáveis: `ETag: "<xmin>"` com base no `xmin` do PostgreSQL; valor divergente → `409 CONFLITO_CONCORRENCIA` (ausência de `If-Match` segue §1.9). |
| `Retry-After` | resposta | Presente em `429 RATE_LIMIT_EXCEEDED` (cooldown de OTP, rate limit de login/upload). |

**Idempotência por hash (importação — `PD-030`, decidida):** `POST /importacoes/excel` calcula o SHA-256 do arquivo e verifica a unicidade **por usuário** (`ux_importacoes_hash` em `(usuario_id, hash_sha256)`):
- **Mesmo usuário, mesmo hash:** a API retorna `200 OK` com o **job existente** (`ImportacaoDto` com `id`, `status` e `hashSha256` atuais) — não cria novo job, não duplica dados e não altera o job original;
- **Outro usuário, mesmo arquivo:** pode importar normalmente (`202 Accepted` + novo job próprio), pois o hash é único apenas dentro do tenant;
- **Sem reimportação forçada no MVP:** não existe `?permitirDuplicidade=true` nem `409 IMPORTACAO_HASH_DUPLICADO` para esse caso; o código `IMPORTACAO_HASH_DUPLICADO` não é emitido;
- O cache de valores da planilha é usado como **baseline histórico**; o domínio recalcula os derivados e divergências geram alertas `tipo = "DIVERGENCIA"`.

### 1.5 Paginação, ordenação e filtros

- **Paginação (padrão para listagens):** `pagina` (inteiro ≥ 1, padrão `1`) e `tamanhoPagina` (inteiro 1..100, padrão `20`; `100` para exportações/listas pequenas quando indicado). Página inválida → `400 VALIDACAO_INVALIDA`.
- **Resposta paginada:**

```json
{
  "itens": [],
  "pagina": 1,
  "tamanhoPagina": 20,
  "totalItens": 0,
  "totalPaginas": 0
}
```

- **Ordenação:** `ordenarPor` (campo permitido por recurso) e `direcao` (`asc` padrão, `desc`). Campo não suportado → `400 PARAMETRO_INVALIDO`.
- **Filtros:** parâmetros de consulta explícitos por recurso (documentados em cada endpoint). Texto de busca `q` é normalizado (sem acentos, minúsculas, espaços colapsados) apenas para comparação; o valor armazenado não é alterado (`PD-027`).
- **Datas em filtro:** intervalo `de`/`ate` inclusivo em `YYYY-MM-DD`.
- **Listas pequenas:** recursos com volume naturalmente limitado (metas diárias, blocos de um plano, resultados de um simulado, itens de um checklist) retornam arrays diretos sem paginação, indicado em cada contrato.

### 1.6 ProblemDetails (RFC 7807)

Todos os erros usam o formato abaixo. `type` aponta para a documentação do código; `detail` é seguro para exibição; `errors` é um dicionário campo → lista de mensagens quando houver validação de entrada.

```json
{
  "type": "https://studysystem.local/problems/validacao",
  "title": "Erro de validação",
  "status": 422,
  "detail": "Um ou mais campos estão inválidos.",
  "instance": "/api/v1/simulados/3f1c0a8e-6c2b-4d9a-9d0e-2f7b1a4c8e11/resultados",
  "code": "VALIDACAO_INVALIDA",
  "errors": {
    "totalQuestoes": ["Deve ser um inteiro maior ou igual a zero."]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
}
```

**Catálogo de códigos de erro previstos:**

| HTTP | `code` | Quando |
|---:|---|---|
| 400 | `REQUISICAO_INVALIDA` | JSON malformado, multipart inválido, tipo incorreto |
| 400 | `PARAMETRO_INVALIDO` | Query string inválida (`pagina`, `ordenarPor`, filtro desconhecido) |
| 400 | `VALIDACAO_INVALIDA` | Regra de entrada proposta violada (ex.: campos obrigatórios, formato) |
| 401 | `NAO_AUTENTICADO` | Token ausente/expirado/inválido ou refresh token inválido/expirado/revogado (todos os endpoints de negócio; ver `CONTRATOS-API-AUTH.md`) |
| 401 | `CREDENCIAIS_INVALIDAS` | Login local com usuário/e-mail ou senha incorretos (mensagem genérica; auth) |
| 401 | `TOKEN_EXTERNO_INVALIDO` | `idToken`/`identityToken` inválido, expirado ou com audiência incorreta (auth) |
| 403 | `EMAIL_NOT_CONFIRMED` | Login local com e-mail não confirmado; a UI redireciona ao fluxo de OTP (auth) |
| 403 | `CONTA_BLOQUEADA` | Usuário com `status = BLOQUEADO` (login/refresh) |
| 403 | `ACESSO_NEGADO` | Usuário autenticado sem permissão para a ação (não usar para isolamento de tenant: outro tenant → `404`) |
| 404 | `RECURSO_NAO_ENCONTRADO` | ID inexistente ou fora do escopo do usuário |
| 405 | `METODO_NAO_PERMITIDO` | Método HTTP não suportado no recurso |
| 409 | `CONFLITO_UNICIDADE` | Nome/sigla/alias/versão/data/ano+rótulo duplicado **no escopo do usuário** conforme unicidade definida |
| 409 | `CONFLITO_CONCORRENCIA` | `If-Match` divergente ou edição concorrente |
| 409 | `TRANSICAO_STATUS_INVALIDA` | Ex.: confirmar importação que não está `AGUARDANDO_CONFIRMACAO` |
| 409 | `ESTRATEGIA_ATIVA_CONFLITO` | Ativação concorrente de estratégia (regra de estratégia única ativa por usuário — `PD-008`) |
| 409 | `EMAIL_JA_CADASTRADO` | E-mail já utilizado no cadastro local (auth) |
| 409 | `USERNAME_JA_UTILIZADO` | `userName` já utilizado no cadastro local (auth) |
| 409 | `CODIGO_OTP_INVALIDO` | Código OTP incorreto/expirado/usado conforme `CONTRATOS-API-AUTH.md` §3.1 (auth) |
| 409 | `CODIGO_OTP_EXPIRADO` | OTP com `expira_em` no passado (auth) |
| 409 | `CODIGO_OTP_TENTATIVAS_EXCEDIDAS` | OTP com 5 tentativas excedidas; exige reenvio (auth) |
| 413 | `ARQUIVO_MUITO_GRANDE` | Upload acima do limite configurado (10 MB proposto) |
| 415 | `TIPO_DE_MIDIA_NAO_SUPORTADO` | Upload que não é `.xlsx`/multipart |
| 429 | `RATE_LIMIT_EXCEEDED` | Limite de requisições excedido (especialmente upload); inclui `Retry-After` |
| 422 | `REGRA_NEGOCIO_VIOLADA` | Invariante de domínio (ex.: `certas + erradas > total`, `horaFim <= horaInicio`) |
| 422 | `VALIDACAO_INVALIDA` | Validação semântica (ex.: `certas + erradas + brancas > total`, `lidos > totalPdfs`) |
| 422 | `ARQUIVO_COM_MACRO` | `.xlsx` com `xl/vbaProject.bin` |
| 422 | `ARQUIVO_CORROMPIDO` | ZIP/assinatura `.xlsx` inválido |
| 422 | `LIMITE_RESULTADOS_EXCEDIDO` | Mais de 20 resultados em um simulado |
| 422 | `DISCIPLINA_DUPLICADA` | Disciplina repetida no mesmo simulado/plano conforme regra proposta |
| 422 | `REVISAO_FORA_DO_INTERVALO` | Número de revisão fora de 1..5 |
| 422 | `BLOCO_HORARIO_INVALIDO` | Sobreposição ou intervalo invertido no plano |
| 422 | `OPERACAO_NAO_SUPORTADA_PENDENTE` | Ação cujo comportamento depende de uma pendência ainda aberta (`PD-014` no campo `data` de revisões; `PD-022` na escrita de itens do Raio X) |
| 500 | `ERRO_INTERNO` | Falha inesperada; sem stack trace; log com `traceId` |
| 503 | `SERVICO_INDISPONIVEL` | Health check de prontidão falhando (banco/migrações) |
| 503 | `ENVIO_EMAIL_INDISPONIVEL` | Falha no provedor de e-mail transacional no cadastro/reenvio (auth) |

**Regra de status:** validações de formato/tipo → `400`; violações semânticas de entrada ou de domínio → `422`; conflitos de estado/unicidade/concorrência → `409`; recursos ausentes → `404`. Quando um campo obrigatório está ausente, `errors` nomeia o campo em `camelCase`.

**Legado de contrato:** `409 IMPORTACAO_HASH_DUPLICADO` **não é emitido no MVP** — com `PD-030` decidida, o mesmo hash do mesmo usuário retorna `200 OK` com o job existente (§1.4), e outro usuário pode importar o mesmo arquivo. Os códigos do namespace `/api/v1/auth/*` seguem `CONTRATOS-API-AUTH.md` §3.1 (referência canônica).

### 1.7 Avisos (`avisos[]`): pendências abertas × divergências conhecidas

Recursos cujo resultado depende de pendência ainda aberta ou carrega divergência histórica conhecida incluem um array opcional `avisos` (omitido quando vazio). Cada aviso tem:

```json
{
  "codigo": "PD-016",
  "tipo": "PENDENCIA",
  "mensagem": "Histórico contém lacuna de ~31 semanas e rótulos inválidos preservados como importados.",
  "severidade": "ATENCAO"
}
```

- `codigo`: código `PD-xxx` que identifica a pendência (aberta) ou o código histórico da divergência decidida (ex.: `PD-006`, `PD-018`).
- `tipo`: `PENDENCIA` (decisão ainda aberta) ou `DIVERGENCIA` (comportamento já decidido na Fase 0 e apenas informado ao cliente).
- `severidade`: `INFO`, `ATENCAO` ou `BLOQUEANTE`. `BLOQUEANTE` fica reservado a falhas estruturais/operações bloqueadas; divergências conhecidas de `PD-006`, `PD-007`, `PD-008`, `PD-017`, `PD-018` e `PD-023` usam `INFO`/`ATENCAO`.
- **17 pendências abertas (únicas que podem gerar `tipo = "PENDENCIA"`):** `PD-001`..`PD-005`, `PD-010`, `PD-011`, `PD-013`..`PD-016`, `PD-019`..`PD-022`, `PD-024`, `PD-026`.
- **13 decisões da Fase 0 (21/12/2026):** `PD-006`, `PD-007`, `PD-008`, `PD-009`, `PD-012`, `PD-017`, `PD-018`, `PD-023`, `PD-025`, `PD-027`, `PD-028`, `PD-029`, `PD-030` — quando aparecem em `avisos[]` é apenas como `DIVERGENCIA` informativa, nunca como pendência bloqueante.
- Avisos não alteram o status HTTP em operações de leitura; em comandos, quando a pendência aberta impede a operação, retorna-se `422 OPERACAO_NAO_SUPORTADA_PENDENTE` com `avisos`/`errors` explicando o `PD` (casos atuais: `PD-014` no campo `data` de revisões e `PD-022` na escrita de itens do Raio X).

### 1.8 Envelopes e convenções de resposta

- **Recurso único:** DTO direto no corpo.
- **Lista paginada:** envelope `PaginacaoDto<T>` (§1.5).
- **Lista pequena fixa:** array JSON direto.
- **Criação:** `201 Created`, cabeçalho `Location: /api/v1/{recurso}/{id}` e DTO criado no corpo.
- **Atualização:** `200 OK` com DTO atualizado; `204 No Content` apenas para exclusões/remoções sem corpo.
- **Exclusão:** `204 No Content`; quando a regra exige preservação histórica, `DELETE` implementa inativação lógica (`ativo = false`) e é indicado no endpoint.
- **Representações de tempo:** `dataInicio`/`dataFim` da semana podem ser `null` quando o rótulo importado é inválido (`PD-016`); `rotuloPeriodo` preserva o texto original.

### 1.9 Concorrência e auditoria

- Recursos editáveis retornam `ETag` forte (valor do `xmin` em hexadecimal) e `atualizadoEm`; o cliente envia `If-Match` nas alterações. Sem `If-Match`, o contrato recomenda `428 Precondition Required`? **Decisão de contrato:** no MVP o `If-Match` é opcional; se ausente, aplica-se “última escrita vence” com log de auditoria; se presente e divergente, `409 CONFLITO_CONCORRENCIA`. (Validação proposta, não evidenciada na planilha.)
- A auditoria de importações e erros segue `ARQUITETURA-TECNICA.md` §7; dados pessoais não são registrados em logs.

---

## 2. Visão geral dos recursos

| # | Recurso base | Módulo | UC | Tabelas principais | Autenticação / ação |
|---:|---|---|---|---|---|
| 1 | `/health/live`, `/health/ready` | Transversal | — | — | Anônimo (infraestrutura) |
| 2 | `/api/v1/auth/*` (`register`, `verify-email`, `resend-verification-code`, `login`, `external/google`, `external/apple`, `refresh`, `logout`) | M00 | UC-17 | `usuarios`, `email_verification_codes`, `refresh_tokens`, `usuarios_logins_externos` | Anônimo (exceto `logout`, que exige Bearer); contrato canônico em `CONTRATOS-API-AUTH.md` |
| 3 | `/api/v1/importacoes/excel` (+ `/{id}`, `/confirmar`, `/cancelar`, `/alertas`, `/pre-visualizacao`) | M01 | UC-01 | `importacoes_excel`, `importacoes_alertas`, `importacoes_staging` | `Estudante` (tenant do token) |
| 4 | `/api/v1/disciplinas` (+ aliases e `/aliases-pendentes`) | M02 | UC-02 | `disciplinas`, `disciplinas_alias`, `aliases_pendentes` | `Estudante` |
| 5 | `/api/v1/topicos` (+ `/desempenho`, `/revisoes`) | M02 | UC-02..UC-04 | `topicos_programaticos`, `desempenhos_topico`, `topicos_revisoes` | `Estudante` |
| 6 | `/api/v1/planos-estudo` (+ `/metas-diarias`, `/blocos`, `/blocos-foco`, `/publicar`) | M03 | UC-05 | `planos_estudo_semanal`, `planos_metas_dia`, `planos_blocos_horario`, `planos_blocos_foco` | `Estudante` |
| 7 | `/api/v1/estrategias-questoes` (+ grupos, itens, `/ativar`) | M03 | UC-16 | `estrategias_questoes`, `estrategias_grupos`, `estrategias_itens` | `Estudante` |
| 8 | `/api/v1/controle-horas/semanas` (+ `/api/v1/controle-horas/resumo`) | M04 | UC-06, UC-15 | `registros_horas_semanal`, `registros_horas_dia` | `Estudante` |
| 9 | `/api/v1/simulados` (+ `/resultados`, `/grafico`) | M05 | UC-07, UC-08 | `simulados`, `simulados_resultados` | `Estudante` |
| 10 | `/api/v1/materiais-estudo` | M08 | UC-09 | `materiais_estudo` | `Estudante` |
| 11 | `/api/v1/progresso-pdfs` (+ `/resumo`, `/itens/{itemId}`) | M08 | UC-10 | `progressos_leitura_pdf`, `progressos_leitura_pdf_itens` | `Estudante` |
| 12 | `/api/v1/analises-materias` | M08 | UC-11 | `analises_materia` | `Estudante` |
| 13 | `/api/v1/raio-x-pf/snapshots` (+ itens, `/resumo`) | M07 | UC-12 | `snapshots_raio_x`, `itens_raio_x` | `Estudante` |
| 14 | `/api/v1/registros-aula` | M09 | UC-13 | `registros_aula` | `Estudante` |
| 15 | `/api/v1/checklists-revisao-simulado` (+ `/itens/{id}`, `/resumo`) | M06 | UC-14 | `checklists_revisao_simulado`, `checklist_revisao_itens` | `Estudante` |
| 16 | `/api/v1/dashboard/resumo` | M10 | UC-15 | Read model das tabelas de origem | `Estudante` |

**Transversal a todos os recursos de negócio (`PD-028`, decidida):** autenticação obrigatória via `Authorization: Bearer <accessToken>`; `usuario_id` extraído da claim `sub`; Global Query Filter + RLS; registro de outro usuário → `404 RECURSO_NAO_ENCONTRADO`; unicidades sempre por usuário. O catálogo canônico de disciplinas/aliases e a fila `aliases_pendentes` são criados por usuário na confirmação da importação (`PD-027`).

**Endpoints já referenciados em `CASOS-DE-USO.md` §4 e preservados integralmente:** `POST /api/v1/importacoes/excel`, `GET /api/v1/importacoes/{id}`, `POST /api/v1/importacoes/{id}/confirmar`, `/api/v1/disciplinas`, `/api/v1/topicos`, `PUT /api/v1/topicos/{id}/desempenho`, `PUT /api/v1/topicos/{id}/revisoes`, `/api/v1/planos-estudo`, `/blocos`, `/metas-diarias`, `/api/v1/controle-horas/semanas`, `/api/v1/simulados`, `/resultados`, `/api/v1/materiais-estudo`, `/api/v1/progresso-pdfs`, `/resumo`, `/api/v1/analises-materias`, `/api/v1/raio-x-pf/snapshots`, `/api/v1/registros-aula`, `/api/v1/checklists-revisao-simulado`, `/itens/{id}`, `/api/v1/dashboard/resumo` e `/api/v1/estrategias-questoes`. Extensões da Fase 0 compatíveis: `/api/v1/auth/*` (registrado em `CONTRATOS-API-AUTH.md`), `POST /api/v1/estrategias-questoes/{id}/ativar` e `/api/v1/disciplinas/aliases-pendentes` (+ `/{id}/confirmar`, `/{id}/ignorar`).

---
## 3. Contratos por recurso

Os exemplos abaixo são **contratos previstos** (payloads ilustrativos). Campos marcados como derivados são calculados pelo servidor e ignorados se enviados em comandos. Todo recurso editável retorna `ETag`.

### 3.1 Saúde e prontidão (infraestrutura, fora de `/api/v1`)

| Método | Rota | Descrição | Respostas |
|---|---|---|---|
| GET | `/health/live` | Processo vivo (liveness) | `200` `{ "status": "Healthy", "verificadoEm": "..." }` |
| GET | `/health/ready` | Banco acessível e migrações aplicadas | `200` ou `503` `{ "status": "Healthy"\|"Unhealthy", "verificacoes": { "banco": "...", "migracoes": "..." }, "verificadoEm": "..." }` |

### 3.2 Importação Excel — M01 / UC-01

**Regras:** `RN-CT-01..04`. **Decisões aplicadas (21/12/2026):** `PD-006`, `PD-007`, `PD-008`, `PD-009`, `PD-017`, `PD-018`, `PD-023`, `PD-025`, `PD-027`, `PD-030`. **Pendências abertas:** `PD-001`..`PD-005`, `PD-010`..`PD-016`, `PD-019`..`PD-022`, `PD-024`, `PD-026`. **Testes:** `TE-22`..`TE-25`, `TE-37`.

#### `POST /api/v1/importacoes/excel`

- **Content-Type:** `multipart/form-data`
- **Partes:** `arquivo` (obrigatório, binário `.xlsx`, até 10 MB proposto). Nome do arquivo preservado em `nomeArquivo` (sem uso como caminho).
- **Cabeçalhos:** `Idempotency-Key` (opcional).
- **Comportamento:** valida extensão, assinatura ZIP, ausência de `xl/vbaProject.bin`, limite de tamanho e proteção a zip bomb; calcula SHA-256 e verifica `(usuario_id, hash_sha256)` (`PD-030`); cria `importacoes_excel` com status `PROCESSANDO`; lê as 11 abas sem executar fórmulas/macros, usando o cache da planilha como **baseline histórico**; grava staging e alertas; recalcula os derivados no domínio e registra divergências como `tipo = "DIVERGENCIA"`; atualiza status para `AGUARDANDO_CONFIRMACAO` (ou `FALHOU`). O arquivo original em `docs/` nunca é alterado.
- **Idempotência por hash:** se o mesmo usuário já possuir job com o mesmo `hash_sha256`, retorna `200 OK` com o job existente, sem criar novo job nem duplicar dados (§1.4). Outro usuário pode importar o mesmo arquivo (novo job no tenant dele).
- **Respostas:**
  - `202 Accepted` (job novo), `Location: /api/v1/importacoes/{id}`, corpo `ImportacaoDto` (status pode já vir `AGUARDANDO_CONFIRMACAO` se o processamento for síncrono).
  - `200 OK`, corpo `ImportacaoDto` do job existente (mesmo usuário + mesmo hash).
  - `400 REQUISICAO_INVALIDA`, `401 NAO_AUTENTICADO`, `413 ARQUIVO_MUITO_GRANDE`, `415 TIPO_DE_MIDIA_NAO_SUPORTADO`, `422 ARQUIVO_COM_MACRO`, `422 ARQUIVO_CORROMPIDO`, `429 RATE_LIMIT_EXCEEDED`.

```http
POST /api/v1/importacoes/excel HTTP/1.1
Content-Type: multipart/form-data; boundary=----limite
Idempotency-Key: 8f14e45f-ea4c-4f9b-9c1d-6a0f7b1c2d3e

------limite
Content-Disposition: form-data; name="arquivo"; filename="PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx"
Content-Type: application/vnd.openxmlformats-officedocument.spreadsheetml.sheet

<bytes do arquivo>
------limite--
```

**`ImportacaoDto`:**

```json
{
  "id": "6a1f2b3c-4d5e-4f60-8a7b-9c0d1e2f3a4b",
  "nomeArquivo": "PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx",
  "hashSha256": "9b04efadb6c4049b21cad2c91b28baaf13430ce34b1d14127500b6d83598fdcd",
  "tamanhoBytes": 467685,
  "status": "AGUARDANDO_CONFIRMACAO",
  "iniciadaEm": "2026-12-21T18:30:00Z",
  "finalizadaEm": null,
  "resumo": {
    "abasProcessadas": 11,
    "formulasLidas": 2862,
    "contagens": {
      "disciplinas": 10,
      "topicosGerenciamento": 77,
      "planosEstudo": 1,
      "planosBlocosHorario": 44,
      "planosBlocosFoco": 7,
      "estrategiasQuestoes": 2,
      "estrategiasItens": 15,
      "semanasHoras": 67,
      "registrosHorasDia": 469,
      "simulados": 17,
      "simuladosResultados": 220,
      "progressosPdfItens": 12,
      "snapshotsRaioX": 1,
      "itensRaioX": 174,
      "questoesRaioX": 6350,
      "registrosAula": 84,
      "checklistsRevisao": 1,
      "itensChecklistRevisao": 107,
      "materiaisEstudo": 1,
      "analisesMateria": 3
    },
    "alertas": { "total": 0, "porTipo": {} }
  },
  "avisos": [
    {
      "codigo": "PD-030",
      "tipo": "DIVERGENCIA",
      "mensagem": "Cache do Excel usado como baseline histórico; o recálculo do domínio foi comparado e divergências são registradas como alertas.",
      "severidade": "INFO"
    }
  ]
}
```

> Os números de `alertas` são preenchidos pelo job; os totais de `contagens` refletem a carga inicial documentada em `MODELO-DE-DADOS.md` §5. `hashSha256` é serializado em minúsculas. O hash é único **por usuário** (`ux_importacoes_hash` em `(usuario_id, hash_sha256)` — `PD-030`); o mesmo arquivo pode gerar jobs distintos para usuários distintos.

#### `GET /api/v1/importacoes`

- **Query:** `status` (enum), `pagina`, `tamanhoPagina`, `ordenarPor` (`iniciadaEm` padrão `desc`, `finalizadaEm`, `status`), `direcao`.
- **Resposta:** `200` `PaginacaoDto<ImportacaoDto>`.

#### `GET /api/v1/importacoes/{id}`

- **Resposta:** `200 ImportacaoDto`; `404 RECURSO_NAO_ENCONTRADO`.

#### `GET /api/v1/importacoes/{id}/alertas`

- **Query:** `aba`, `tipo`, `severidade`, `codigo`, `pendenciaRelacionada`, `pagina`, `tamanhoPagina`, `ordenarPor` (`aba` padrão, `celula`, `tipo`, `severidade`, `codigo`), `direcao`.
- **Resposta:** `200 PaginacaoDto<AlertaImportacaoDto>`.

```json
{
  "itens": [
    {
      "id": "b4e1c2d3-0001-4a5b-8c6d-7e8f9a0b1c2d",
      "importacaoId": "6a1f2b3c-4d5e-4f60-8a7b-9c0d1e2f3a4b",
      "aba": "REVISÃO PDF PROJETO MISSÃO",
      "celula": "D13",
      "codigo": "D13_CONSTANTE_ZERO",
      "tipo": "DIVERGENCIA",
      "severidade": "ATENCAO",
      "mensagem": "D13 = 0 preservado em pendentesImportado (snapshot); pendentes calculados = total − lidos = 11 (Arquivologia). Divergência registrada; ver PD-018.",
      "regraRelacionada": "RN-RP-01",
      "pendenciaRelacionada": "PD-018"
    }
  ],
  "pagina": 1,
  "tamanhoPagina": 20,
  "totalItens": 1,
  "totalPaginas": 1
}
```

- `codigo` é um identificador estável do alerta (ex.: `D13_CONSTANTE_ZERO`, `H11_LIMITE_51`, `GRAFICO_REFERENCIA_INVALIDA`, `LACUNA_SEMANAS`, `DIA_55_AUSENTE`, `STATUS_LIVRE_CHECKLIST`, `CF_INVALIDA`, `F3_F17_CONSTANTE`). A lista definitiva é gerada pelo mapeador de importação; cada alerta referencia `regraRelacionada` (`RN-xxx`) e `pendenciaRelacionada` (`PD-xxx`) quando existirem.
- `tipo` classifica a natureza do achado (`DEFEITO`, `DIVERGENCIA`, `PENDENCIA`, `RESIDUO`, `VALIDACAO`); `severidade` indica a urgência (`INFO`, `ATENCAO`, `BLOQUEANTE`). `BLOQUEANTE` é reservado a falhas estruturais que impedem a promoção (arquivo inválido/corrompido, violação de integridade); divergências conhecidas da Fase 0 (`PD-006`/metas 42h×67h, `PD-007`/50h×42h, `PD-008`/estratégias 120×108, `PD-017`/dois indicadores, `PD-018`/`D13 = 0`, `PD-023`/pontos líquidos, `PD-025`/13 grafias, `PD-027`/aliases) usam `INFO`/`ATENCAO`. `pendenciaRelacionada` é preenchido com o código histórico do alerta (`PD-xxx`) e só representa pendência aberta quando o `PD` correspondente continua aberto. Nenhum alerta bloqueia a importação por si só: a severidade orienta a revisão antes de confirmar.

#### `GET /api/v1/importacoes/{id}/pre-visualizacao`

- **Descrição:** retorna contagens e amostras do staging agrupadas por aba, para revisão antes da confirmação.
- **Resposta:** `200 PreVisualizacaoImportacaoDto`.

```json
{
  "importacaoId": "6a1f2b3c-4d5e-4f60-8a7b-9c0d1e2f3a4b",
  "abas": [
    {
      "nomeAba": "AFERIÇÃO DE RENDIMENTO",
      "indice": 0,
      "registrosIdentificados": 220,
      "alertas": 0,
      "amostra": [
        { "linha": 3, "coluna": "B", "valor": "Direito Constitucional" }
      ]
    }
  ],
  "totais": { "registrosIdentificados": 0, "alertas": 0 }
}
```

> `indice` é a posição 0-based da aba no arquivo (0..10); `amostra` é limitada (ex.: 5 linhas por aba) e tem caráter ilustrativo.

#### `POST /api/v1/importacoes/{id}/confirmar`

- **Descrição:** promove staging → tabelas de domínio em transação única: catálogo canônico do usuário (`disciplinas` + `disciplinas_alias`), tópicos, aggregates, alertas, itens de `aliases_pendentes` e snapshot dos valores em cache; recalcula os derivados e marca `CONCLUIDA`; nunca altera o arquivo original. Em falha, rollback completo e status `FALHOU`.
- **Pré-condição:** status `AGUARDANDO_CONFIRMACAO`.
- **Corpo:** vazio ou `{}`.
- **Respostas:** `200 ImportacaoDto` (`CONCLUIDA`); `404`; `409 TRANSICAO_STATUS_INVALIDA`; `422` (`VALIDACAO_INVALIDA`/`REGRA_NEGOCIO_VIOLADA`); `500 ERRO_INTERNO` com rollback e status `FALHOU`.

#### `POST /api/v1/importacoes/{id}/cancelar`

- **Descrição:** cancela job em `AGUARDANDO_CONFIRMACAO` sem promover dados; staging é descartado.
- **Respostas:** `200 ImportacaoDto` (`CANCELADA`); `409 TRANSICAO_STATUS_INVALIDA`; `404`.

> **Sem `POST /api/v1/importacoes/{id}/reprocessar` no MVP (`PD-030`, decidida):** não há reimportação forçada nem novo job para o mesmo hash do mesmo usuário; o reenvio devolve o job existente (`200 OK`). Correções posteriores são feitas pelos endpoints de edição do domínio ou por cancelamento antes da confirmação.

### 3.3 Disciplinas e aliases — M02 / UC-02

**Regras:** `RN-GE-01`, `RN-PE-04`, `RN-CT-02`, `RN-CT-04`. **Decisões aplicadas:** `PD-027` (catálogo canônico + aliases + fila de revisão), `PD-012`. **Pendências abertas:** `PD-015`. **Testes:** `TE-08`, `TE-22`, `TE-23`, `TE-37`.

**`DisciplinaDto`:**

```json
{
  "id": "c0a1b2c3-d4e5-4f60-8a7b-9c0d1e2f3a4b",
  "nome": "Língua Portuguesa",
  "sigla": "LP",
  "ordemEstrategia": 1,
  "ativo": true,
  "criadoEm": "2026-12-21T18:30:00Z",
  "atualizadoEm": "2026-12-21T18:30:00Z"
}
```

**`AliasDisciplinaDto`:** `{ "id", "disciplinaId", "alias", "origem", "criadoEm" }` (ex.: `alias: "Lingua portuguesa"`, `origem: "AFERICAO"`).

**`AliasPendenteDto`:** `{ id, textoOriginal, textoNormalizado, abaOrigem, celulaOrigem, disciplinaSugeridaId, status, disciplinaConfirmadaId, resolvidoEm, criadoEm }` — `status`: `PENDENTE`, `CONFIRMADO` ou `IGNORADO` (`aliases_pendentes`, `PD-027`).

| Método | Rota | Corpo / Query | Resposta | Erros relevantes |
|---|---|---|---|---|
| GET | `/api/v1/disciplinas` | `q`, `ativo`, `pagina`, `tamanhoPagina`, `ordenarPor` (`ordemEstrategia` padrão, `nome`), `direcao` | `200 PaginacaoDto<DisciplinaDto>` | `400 PARAMETRO_INVALIDO` |
| POST | `/api/v1/disciplinas` | `{ nome, sigla?, ordemEstrategia? }` | `201 DisciplinaDto` + `Location` | `400`, `422 VALIDACAO_INVALIDA`, `409 CONFLITO_UNICIDADE` |
| GET | `/api/v1/disciplinas/{id}` | — | `200 DisciplinaDto` | `404` |
| PUT | `/api/v1/disciplinas/{id}` | `{ nome, sigla?, ordemEstrategia?, ativo }` | `200 DisciplinaDto` | `400`, `404`, `409 CONFLITO_UNICIDADE`, `409 CONFLITO_CONCORRENCIA` |
| DELETE | `/api/v1/disciplinas/{id}` | — | `204` (inativação lógica: `ativo=false`) | `404` |
| GET | `/api/v1/disciplinas/{id}/aliases` | — | `200 AliasDisciplinaDto[]` | `404` |
| POST | `/api/v1/disciplinas/{id}/aliases` | `{ alias, origem }` | `201 AliasDisciplinaDto` | `400`, `404`, `409 CONFLITO_UNICIDADE` |
| DELETE | `/api/v1/disciplinas/{id}/aliases/{aliasId}` | — | `204` | `404` |
| GET | `/api/v1/disciplinas/aliases-pendentes` | `status` (padrão `PENDENTE`), `pagina`, `tamanhoPagina` | `200 PaginacaoDto<AliasPendenteDto>` | `400 PARAMETRO_INVALIDO` |
| POST | `/api/v1/disciplinas/aliases-pendentes/{id}/confirmar` | `{ disciplinaId?, novaDisciplina?: { nome, sigla?, ordemEstrategia? }, alias? }` | `200 AliasPendenteDto` (`CONFIRMADO`) | `400`, `404`, `409 CONFLITO_UNICIDADE`, `422 VALIDACAO_INVALIDA` |
| POST | `/api/v1/disciplinas/aliases-pendentes/{id}/ignorar` | vazio | `200 AliasPendenteDto` (`IGNORADO`) | `404`, `409 TRANSICAO_STATUS_INVALIDA` |

- **Validações propostas:** `nome` obrigatório, 1..200; `sigla` 1..10 quando informada; `ordemEstrategia` 1..10 (`Q3:S13`) ou `null`; unicidade **por usuário** de `nomeNormalizado` e `sigla` (case-insensitive) → `409 CONFLITO_UNICIDADE`. `origem` do alias é texto livre (ex.: `AFERICAO`, `PLANO_ESTUDO`, `GERENCIAMENTO`, `RAIO_X_PF`, `REVISAO_SIMULADOS`, `IMPORTACAO`, `MANUAL`).
- **Catálogo canônico e fila de revisão (`PD-027`, opção A — decidida):** cada usuário possui seu catálogo de 10 disciplinas canônicas (`LP`, `NDA`, `NDC`, `NDP`, `NDPP`, `LE`, `EST`, `RLM`, `INF`, `CG`) + aliases explícitos; a normalização (caixa/acento/espaço) serve apenas à comparação. Grafias não reconhecidas (ex.: `Redação Oficial`) não são criadas automaticamente: viram itens `PENDENTE` em `aliases_pendentes` e alertas `PENDENCIA`/`DIVERGENCIA`; não bloqueiam a importação. Confirmar o item cria o alias (e, quando indicado, a disciplina canônica adicional) na mesma transação; ignorar apenas encerra a revisão. Esses endpoints operam apenas no tenant do usuário autenticado.
- **Soft delete:** disciplinas com tópicos/histórico nunca são removidas fisicamente; `DELETE` apenas inativa. Listagens padrão excluem inativas salvo `ativo=false` explícito? **Contrato:** `GET /disciplinas` sem `ativo` retorna todas; `ativo=true` filtra ativas; `ativo=false` filtra inativas.

### 3.4 Tópicos, desempenho e revisões — M02 / UC-02..UC-04

**Regras:** `RN-GE-01`..`RN-GE-05`. **Decisões aplicadas:** `PD-012` (status livre ≤ 60 + datalist), `PD-027`. **Pendências abertas:** `PD-013`, `PD-014`, `PD-015`. **Testes:** `TE-08`..`TE-10`, `TE-37`.

**`TopicoDto`:**

```json
{
  "id": "d1e2f3a4-b5c6-4d7e-8f90-1a2b3c4d5e6f",
  "disciplinaId": "c0a1b2c3-d4e5-4f60-8a7b-9c0d1e2f3a4b",
  "disciplinaTexto": "Português",
  "nome": "Interpretação de textos",
  "ordem": 1,
  "ativo": true,
  "desempenho": {
    "id": "e2f3a4b5-c6d7-4e8f-9a0b-1c2d3e4f5a6b",
    "statusTexto": null,
    "totalQuestoes": 10,
    "certas": 7,
    "erradas": 2,
    "brancas": 1,
    "rendimento": 0.7,
    "revisoes": [
      { "numero": 1, "concluida": false, "data": null },
      { "numero": 2, "concluida": false, "data": null },
      { "numero": 3, "concluida": false, "data": null },
      { "numero": 4, "concluida": false, "data": null },
      { "numero": 5, "concluida": false, "data": null }
    ]
  },
  "avisos": []
}
```

> `brancas` é entrada independente em `GERENCIAMENTO` (`F` e `G` não são calculados); **não** derive `brancas` de `total − certas − erradas` (`RN-GE-01`, `ESPECIFICACAO-FUNCIONAL.md` §5.3). `rendimento = certas / totalQuestoes`, `null` quando `totalQuestoes = 0`.

**`ResumoDesempenhoDto`:** `{ "totalQuestoes", "certas", "erradas", "brancas", "rendimento" }` — total do bloco: `Σ` dos contadores; `rendimento = Σ certas / Σ totalQuestoes` (ponderado, não média).

**`BlocoTopicosDto`** (retorno de `GET /api/v1/disciplinas/{disciplinaId}/topicos`):

```json
{
  "disciplinaId": "c0a1b2c3-d4e5-4f60-8a7b-9c0d1e2f3a4b",
  "disciplinaTexto": "Português",
  "totais": { "totalQuestoes": 30, "certas": 19, "erradas": 8, "brancas": 3, "rendimento": 0.633333 },
  "itens": [],
  "avisos": []
}
```

| Método | Rota | Corpo / Query | Resposta | Erros relevantes |
|---|---|---|---|---|
| GET | `/api/v1/topicos` | `disciplinaId`, `ativo`, `q`, `comDesempenho` (bool), `pagina`, `tamanhoPagina`, `ordenarPor` (`ordem` padrão, `nome`), `direcao` | `200 PaginacaoDto<TopicoDto>` | `400` |
| POST | `/api/v1/topicos` | `{ disciplinaId, nome, ordem }` | `201 TopicoDto` | `400`, `404`, `409 CONFLITO_UNICIDADE`, `422` |
| GET | `/api/v1/disciplinas/{disciplinaId}/topicos` | — | `200 BlocoTopicosDto` (lista pequena, sem paginação) | `404` |
| GET | `/api/v1/topicos/{id}` | — | `200 TopicoDto` | `404` |
| PUT | `/api/v1/topicos/{id}` | `{ nome, ordem, ativo }` | `200 TopicoDto` | `400`, `404`, `409` |
| DELETE | `/api/v1/topicos/{id}` | — | `204` (inativação lógica; histórico preservado) | `404` |
| PUT | `/api/v1/topicos/{id}/desempenho` | `{ statusTexto?, totalQuestoes, certas, erradas, brancas }` | `200 DesempenhoTopicoDto` | `400`, `404`, `422 VALIDACAO_INVALIDA` |
| PUT | `/api/v1/topicos/{id}/revisoes` | `[ { "numero": 1, "concluida": true, "data": "2026-12-21" }, ... ]` | `200 DesempenhoTopicoDto` | `400`, `404`, `422 REVISAO_FORA_DO_INTERVALO` |

**`PUT /api/v1/topicos/{id}/desempenho` — regras de cálculo e validação:**

- `totalQuestoes`, `certas`, `erradas`, `brancas`: inteiros ≥ 0 → senão `400 VALIDACAO_INVALIDA` com `errors` por campo.
- Validação proposta: `certas + erradas + brancas ≤ totalQuestoes` → senão `422 VALIDACAO_INVALIDA`. (Não evidenciada no Excel; `RN-CT-04`.)
- `rendimento = certas / totalQuestoes` (servidor); `totalQuestoes = 0` → `rendimento = null`, HTTP `200` (sem erro).
- `statusTexto` é texto livre validado, com **1..60 caracteres**, e a UI oferece sugestões (datalist) com os valores conhecidos do usuário — `PD-012` (opção A evoluível, decidida em 21/12/2026); não há enum fechado no MVP (evolução futura para enum configurável por usuário). O valor persistido é exatamente o texto enviado; a resposta não inclui aviso `PD-012`.
- Alerta de rendimento `< 0,50` permanece sem cálculo enquanto `PD-013` estiver aberta; a resposta não afirma aprovação/reprovação nem aplica cor.
- **`DesempenhoTopicoDto`:** `{ id, statusTexto, statusSugestoes[], totalQuestoes, certas, erradas, brancas, rendimento, revisoes[], avisos[] }`; `statusSugestoes` são valores já usados pelo usuário (para o datalist) e não limitam o valor aceito.

**`PUT /api/v1/topicos/{id}/revisoes` — regras:**

- Substitui o conjunto de até 5 revisões do tópico. Cada item exige `numero` entre 1 e 5; número duplicado ou fora do intervalo → `422 REVISAO_FORA_DO_INTERVALO`. `data` é opcional; preenchê-la só é permitido após `PD-014`? **Contrato:** o campo é aceito e persistido como sugestão apenas se `PD-014` permitir; até a decisão, a API aceita `data = null` e rejeita data preenchida com `422 OPERACAO_NAO_SUPORTADA_PENDENTE` (código `PD-014`). `concluida` booleano é persistido.
- O total do bloco **não** soma revisões (`RN-GE-04`).

---
### 3.5 Planos de estudo semanais — M03 / UC-05

**Regras:** `RN-PE-01`..`RN-PE-05`, `RN-PE-08`, `RN-PE-09`. **Decisões aplicadas:** `PD-006` (C), `PD-007` (A+B), `PD-009` (C). **Pendências abertas:** `PD-010`, `PD-011`. **Testes:** `TE-06`, `TE-07`, `TE-37`.

**`PlanoEstudoDto`:**

```json
{
  "id": "f3a4b5c6-d7e8-4f90-8a1b-2c3d4e5f6a7b",
  "nome": "Plano de Estudo PF (importado)",
  "descricao": "Sábado reservado para revisão semanal; alternância de disciplinas.",
  "vigenciaInicio": null,
  "vigenciaFim": null,
  "ativo": true,
  "metasDiarias": [
    { "diaSemana": 1, "metaSegundos": 21600 },
    { "diaSemana": 2, "metaSegundos": 21600 },
    { "diaSemana": 3, "metaSegundos": 21600 },
    { "diaSemana": 4, "metaSegundos": 21600 },
    { "diaSemana": 5, "metaSegundos": 21600 },
    { "diaSemana": 6, "metaSegundos": 21600 },
    { "diaSemana": 7, "metaSegundos": 21600 }
  ],
  "metaSemanalSegundos": 151200,
  "cargaGradeSegundos": 241200,
  "divergenciaMetaCarga": true,
  "blocos": [
    {
      "id": "a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d",
      "diaSemana": 1,
      "horaInicio": "06:00",
      "horaFim": "08:00",
      "tipoAtividade": "DISCIPLINA",
      "disciplinaId": null,
      "descricao": "Contabilidade",
      "ordem": 2,
      "duracaoSegundos": 7200
    }
  ],
  "blocosFoco": [
    {
      "id": "b2c3d4e5-f6a7-4b8c-9d0e-1f2a3b4c5d6e",
      "origem": "POSICAO",
      "ordem": 1,
      "disciplinaId": null,
      "disciplinaTexto": null,
      "cargaSegundos": 9000,
      "quantidadeBlocos": 3,
      "duracaoBlocoSegundos": 3000
    },
    {
      "id": "c3d4e5f6-a7b8-4c9d-8e0f-2a3b4c5d6e7f",
      "origem": "DISCIPLINA_PRIORIZADA",
      "ordem": 1,
      "disciplinaId": null,
      "disciplinaTexto": "Contabilidade",
      "cargaSegundos": 9000,
      "quantidadeBlocos": null,
      "duracaoBlocoSegundos": null
    }
  ],
  "avisos": [
    { "codigo": "PD-006", "tipo": "DIVERGENCIA", "mensagem": "Meta semanal histórica (42h) difere da carga da grade (67h); valores preservados e sinalizados.", "severidade": "INFO" },
    { "codigo": "PD-007", "tipo": "DIVERGENCIA", "mensagem": "Metas diárias do Controle de Horas (snapshot de 50h) divergem da meta de 42h (I2); snapshot preservado para auditoria.", "severidade": "INFO" }
  ],
  "criadoEm": "2026-12-21T18:30:00Z",
  "atualizadoEm": "2026-12-21T18:30:00Z"
}
```

> `metaSemanalSegundos` em **planos novos** é sempre `Σ metasDiarias` (`RN-PE-02`; `PD-007`, opção A+B) e os campos de snapshot ficam `null`; em **planos históricos importados**, `metaSemanalSegundos = 151200` (42h = Σ das 7 diárias de 6h), `metaSemanalSnapshotSegundos = 151200` e `metasDiariasInformadas` preserva o snapshot divergente de `B2:I2` (50h = 180000 s, apenas auditoria/alerta) — `PD-006` (opção C) e `PD-007` (opções A+B). `cargaGradeSegundos = Σ (horaFim − horaInicio)` dos blocos com `tipoAtividade != ALMOCO` (`RN-PE-03`); `divergenciaMetaCarga = (metaSemanalSegundos != cargaGradeSegundos)` gera alerta **informativo** (`DIVERGENCIA`/`INFO`), não erro. No plano importado: `151200` (42h) × `241200` (67h). Os blocos de foco são **N itens independentes** (`PD-009`, opção C), sem vínculo obrigatório com a grade nem entre `POSICAO` e `DISCIPLINA_PRIORIZADA`; `disciplinaId` continua opcional. `blocos` e `blocosFoco` são retornados completos em `GET /planos-estudo/{id}`; a listagem retorna `PlanoEstudoResumoDto` (sem blocos). Um plano recém-criado pode ter `metasDiarias` vazio e `metaSemanalSegundos = 0` até o `PUT /metas-diarias`.

| Método | Rota | Corpo / Query | Resposta | Erros relevantes |
|---|---|---|---|---|
| GET | `/api/v1/planos-estudo` | `ativo`, `pagina`, `tamanhoPagina`, `ordenarPor` (`nome` padrão, `criadoEm`), `direcao` | `200 PaginacaoDto<PlanoEstudoResumoDto>` | `400` |
| POST | `/api/v1/planos-estudo` | `{ nome, descricao?, vigenciaInicio?, vigenciaFim? }` | `201 PlanoEstudoDto` (inativo, sem blocos, metas zero, sem snapshot) | `400`, `422 VALIDACAO_INVALIDA` |
| GET | `/api/v1/planos-estudo/{id}` | — | `200 PlanoEstudoDto` | `404` |
| PUT | `/api/v1/planos-estudo/{id}` | `{ nome, descricao?, vigenciaInicio?, vigenciaFim? }` | `200 PlanoEstudoDto` | `400`, `404`, `422`, `409` |
| DELETE | `/api/v1/planos-estudo/{id}` | — | `204` (desativa: `ativo=false`; histórico preservado) | `404` |
| PUT | `/api/v1/planos-estudo/{id}/metas-diarias` | `{ "metasDiarias": [ { "diaSemana": 1..7, "metaSegundos": 21600 }, ... ] }` | `200 PlanoEstudoDto` | `400`, `404`, `422 VALIDACAO_INVALIDA` |
| POST | `/api/v1/planos-estudo/{id}/blocos` | `BlocoHorarioInput` | `201 BlocoHorarioDto` | `400`, `404`, `422 BLOCO_HORARIO_INVALIDO`, `422 VALIDACAO_INVALIDA` |
| PUT | `/api/v1/planos-estudo/{id}/blocos/{blocoId}` | `BlocoHorarioInput` | `200 BlocoHorarioDto` | `400`, `404`, `422` |
| DELETE | `/api/v1/planos-estudo/{id}/blocos/{blocoId}` | — | `204` | `404` |
| PUT | `/api/v1/planos-estudo/{id}/blocos-foco` | `{ "blocosFoco": [ BlocoFocoInput, ... ] }` | `200 PlanoEstudoDto` | `400`, `404`, `422 VALIDACAO_INVALIDA` |
| POST | `/api/v1/planos-estudo/{id}/publicar` | vazio | `200 PlanoEstudoDto` (`ativo=true`; desativa o plano anterior do mesmo usuário) | `404`, `409 CONFLITO_CONCORRENCIA` |

- **`BlocoHorarioDto`:** `{ id, diaSemana, horaInicio, horaFim, tipoAtividade, disciplinaId, descricao, ordem, duracaoSegundos }`. `descricao` guarda o texto original da célula (ex.: `"Contabilidade"`, `"Almoço"`, `"Simulado"`); com `PD-027` decidida, o vínculo canônico é resolvido pelo catálogo + aliases do usuário, e grafias fora do catálogo permanecem como texto com `disciplinaId = null` e item na fila `aliases_pendentes`, sem perda do texto.
- **`BlocoHorarioInput`:** `{ diaSemana, horaInicio, horaFim, tipoAtividade, disciplinaId?, descricao?, ordem? }`. `diaSemana` 1..7 (ISO: 1 = segunda); `horaInicio`/`horaFim` em `HH:mm` (aceito `24:00` como fim do dia); `horaFim > horaInicio` → senão `422 BLOCO_HORARIO_INVALIDO`; sobreposição de faixas no mesmo dia → `422 BLOCO_HORARIO_INVALIDO` (proposto); `tipoAtividade = DISCIPLINA` exige `disciplinaId` resolvido em blocos novos/editados (texto livre não é aceito como substituto; usar catálogo/alias). Se `tipoAtividade` for `DISCIPLINA` e `disciplinaId` estiver ausente → `422 VALIDACAO_INVALIDA`. `ordem` é posição no dia (1..n); se omitida, calculada. `duracaoSegundos` é derivado no servidor.
- **`BlocoFocoInput` (itens independentes — `PD-009`, opção C):** `{ origem, ordem, disciplinaId?, disciplinaTexto?, cargaSegundos?, quantidadeBlocos?, duracaoBlocoSegundos? }`. Cada item é independente: não há vínculo obrigatório entre `POSICAO` e `DISCIPLINA_PRIORIZADA`, nem com `planos_blocos_horario` ou `disciplinas`. `origem=POSICAO`: exige `cargaSegundos > 0`, `quantidadeBlocos > 0`, `duracaoBlocoSegundos > 0` e `disciplinaTexto = null`. `origem=DISCIPLINA_PRIORIZADA`: exige `disciplinaTexto` não vazio (ou `disciplinaId`), com `cargaSegundos` opcional. No plano importado há 3 itens `POSICAO` e 4 `DISCIPLINA_PRIORIZADA` (limite de layout proposto; aceitar até 20 no MVP). O `PUT /blocos-foco` substitui o conjunto inteiro em transação.
- **Metas diárias e snapshot:** em planos novos, `PUT /metas-diarias` recalcula `metaSemanalSegundos = Σ metasDiarias` (`PD-007`); no plano histórico importado, o snapshot de 42h e o snapshot divergente de 50h (`metasDiariasInformadas`) são preservados e apenas sinalizados com `DIVERGENCIA`/`INFO`.
- **Publicação:** ativa o plano e desativa o plano anteriormente ativo **do mesmo usuário** na mesma transação (`ux_planos_estudo_semanal_ativo` em `(usuario_id, ativo) WHERE ativo`); não corrige divergência meta × grade, apenas a mantém sinalizada em `avisos` (`DIVERGENCIA`/`INFO`) e `divergenciaMetaCarga`.

### 3.6 Estratégias de questões — M03 / UC-16

**Regras:** `RN-PE-05`..`RN-PE-08`. **Decisões aplicadas:** `PD-008` (opção C — estratégias versionadas, apenas uma ativa por usuário), `PD-009`. **Pendências abertas:** nenhuma específica. **Testes:** `TE-07`, `TE-37`.

**`EstrategiaQuestoesDto`:**

```json
{
  "id": "d4e5f6a7-b8c9-4d0e-9f1a-3b4c5d6e7f8a",
  "nome": "Estratégia PF – imagem 2",
  "descricao": null,
  "versao": "image2",
  "origem": "PLANO_ESTUDO_IMAGE2",
  "ativa": false,
  "observacao": null,
  "totalQuestoes": 120,
  "grupos": [
    {
      "id": "e5f6a7b8-c9d0-4e1f-8a2b-4c5d6e7f8a9b",
      "numero": 1,
      "nome": null,
      "totalQuestoes": 94,
      "itens": [
        {
          "id": "f6a7b8c9-d0e1-4f2a-8b3c-5d6e7f8a9b0c",
          "grupoId": "e5f6a7b8-c9d0-4e1f-8a2b-4c5d6e7f8a9b",
          "disciplinaId": null,
          "disciplinaTexto": "Português",
          "ordemGlobal": 1,
          "quantidadeQuestoes": 24,
          "dificuldade": null,
          "noCiclo": false,
          "ordemCiclo": null,
          "observacao": null
        }
      ]
    }
  ],
  "ciclo": [],
  "avisos": [],
  "criadoEm": "2026-12-21T18:30:00Z",
  "atualizadoEm": "2026-12-21T18:30:00Z"
}
```

- `totalQuestoes = Σ itens.quantidadeQuestoes` (por grupo em `grupos[].totalQuestoes` e geral no topo). `ciclo` lista os itens com `noCiclo = true` ordenados por `ordemCiclo` (`{ ordem, disciplinaId, disciplinaTexto, quantidadeQuestoes }`), reproduzindo `Contabilidade → Estatística → Português → Informática → RLM` na versão `image3`.
- `EstrategiaResumoDto`: `{ id, nome, versao, origem, ativa, quantidadeGrupos, quantidadeItens, totalQuestoes, avisos[] }`.
- **Versionamento (`PD-008`, opção C — decidida):** `versao` é obrigatória (1..50, única por usuário) e identifica cada estratégia sem mesclagem: “Estratégia PF — imagem 2” (`image2`, 120 questões, 10 disciplinas, 3 grupos) e “Estratégia por dificuldade — imagem 3” (`image3`, 108 questões, 5 disciplinas, ciclo). Na importação, ambas ficam `ativa = false` até ativação explícita; não há escolha automática.

| Método | Rota | Corpo / Query | Resposta | Erros relevantes |
|---|---|---|---|---|
| GET | `/api/v1/estrategias-questoes` | `ativa`, `versao` | `200 EstrategiaResumoDto[]` (lista pequena) | `400` |
| POST | `/api/v1/estrategias-questoes` | `{ nome, versao, descricao?, origem?, observacao? }` | `201 EstrategiaQuestoesDto` (inativa, sem grupos) | `400`, `409 CONFLITO_UNICIDADE`, `422` |
| GET | `/api/v1/estrategias-questoes/{id}` | — | `200 EstrategiaQuestoesDto` | `404` |
| PUT | `/api/v1/estrategias-questoes/{id}` | `{ nome, versao, descricao?, origem?, observacao? }` | `200 EstrategiaQuestoesDto` | `400`, `404`, `409`, `422` |
| DELETE | `/api/v1/estrategias-questoes/{id}` | — | `204` (proposto: somente se `ativa=false` e sem `origemImportacaoId`) | `404`, `409 ESTRATEGIA_ATIVA_CONFLITO`, `422` |
| POST | `/api/v1/estrategias-questoes/{id}/grupos` | `{ numero, nome? }` | `201 GrupoEstrategiaDto` | `400`, `404`, `409 CONFLITO_UNICIDADE` |
| PUT | `/api/v1/estrategias-questoes/{id}/grupos/{grupoId}` | `{ numero, nome? }` | `200 GrupoEstrategiaDto` | `400`, `404`, `409` |
| DELETE | `/api/v1/estrategias-questoes/{id}/grupos/{grupoId}` | — | `204` (somente grupo sem itens; senão `409`) | `404`, `409` |
| POST | `/api/v1/estrategias-questoes/{id}/itens` | `{ grupoId?, disciplinaId?, disciplinaTexto, ordemGlobal?, quantidadeQuestoes, dificuldade?, noCiclo, ordemCiclo?, observacao? }` | `201 ItemEstrategiaDto` | `400`, `404`, `409`, `422` |
| PUT | `/api/v1/estrategias-questoes/{id}/itens/{itemId}` | mesmo corpo do `POST` | `200 ItemEstrategiaDto` | `400`, `404`, `409`, `422` |
| DELETE | `/api/v1/estrategias-questoes/{id}/itens/{itemId}` | — | `204` | `404` |
| POST | `/api/v1/estrategias-questoes/{id}/ativar` | vazio | `200 EstrategiaQuestoesDto` (`ativa=true`; a anterior do usuário é desativada) | `404`, `409 ESTRATEGIA_ATIVA_CONFLITO` |

- **Validações propostas:** `versao` obrigatória (1..50) e única por usuário (`ux_estrategias_questoes_versao`); `nome` único por usuário (`ux_estrategias_questoes_nome`); `quantidadeQuestoes` inteiro ≥ 0; `dificuldade` ∈ `{ I, II, III }` ou `null`; `ordemGlobal` inteiro ≥ 1, único por estratégia quando informado (`409 CONFLITO_UNICIDADE`); `ordemCiclo` inteiro ≥ 1, único entre itens com `noCiclo=true`; `grupoId` opcional (estratégia sem grupos, como `image3`); `disciplinaTexto` obrigatório (1..200) e `disciplinaId` opcional quando o catálogo canônico ainda não resolveu o nome (`PD-027`). `imagem 2` tem 3 grupos e 10 itens (120 questões); `imagem 3` tem 0 grupos e 5 itens (108 questões), com `dificuldade` e ciclo preenchidos. Ambas são mantidas como versões independentes; nunca mescladas (`PD-008`).
- **Ativação (`PD-008`, decidida):** `POST /estrategias-questoes/{id}/ativar` desativa a estratégia atualmente ativa do usuário e ativa a indicada na mesma transação; o índice único parcial `ux_estrategias_questoes_ativa` em `(usuario_id, ativa) WHERE ativa` garante no máximo uma ativa por usuário. Conflito de concorrência (outra ativação simultânea/If-Match divergente) → `409 ESTRATEGIA_ATIVA_CONFLITO`. O dashboard consome somente a versão `ativa`; sem estratégia ativa, a seção correspondente fica indisponível. A resposta não inclui aviso `PD-008` como pendência.

### 3.7 Controle de horas — M04 / UC-06 e UC-15

**Regras:** `RN-CH-01`..`RN-CH-05`, `RN-CT-01`. **Decisões aplicadas:** `PD-006`, `PD-007`. **Pendências abertas:** `PD-016`. **Testes:** `TE-11`..`TE-14`, `TE-37`.

**`SemanaHorasDto`** (exemplo sintético 6h/dia = 42h = 100%, compatível com `CA-M04-01`):

```json
{
  "id": "a7b8c9d0-e1f2-4a3b-8c4d-6e7f8a9b0c1d",
  "ano": 2026,
  "rotuloPeriodo": "07/12 - 13/12",
  "dataInicio": "2026-12-07",
  "dataFim": "2026-12-13",
  "metaSegundos": 151200,
  "horasCumpridasSegundos": 151200,
  "percentual": 1.0,
  "alertaMeta": false,
  "dias": [
    { "diaSemana": 1, "duracaoSegundos": 21600 },
    { "diaSemana": 2, "duracaoSegundos": 21600 },
    { "diaSemana": 3, "duracaoSegundos": 21600 },
    { "diaSemana": 4, "duracaoSegundos": 21600 },
    { "diaSemana": 5, "duracaoSegundos": 21600 },
    { "diaSemana": 6, "duracaoSegundos": 21600 },
    { "diaSemana": 7, "duracaoSegundos": 21600 }
  ],
  "avisos": [],
  "criadoEm": "2026-12-21T18:30:00Z",
  "atualizadoEm": "2026-12-21T18:30:00Z"
}
```

- `horasCumpridasSegundos = Σ dias[].duracaoSegundos` (`RN-CH-03`); `percentual = horasCumpridasSegundos / metaSegundos` (`null` se `metaSegundos = 0`); `alertaMeta = percentual < 0.90` quando não nulo (`RN-CH-04`). Exatamente `0,90` **não** alerta; `> 1,0` é permitido (ex.: 13 semanas > 100% no histórico, máximo `1.23015873` na linha 65).
- `metaSegundos` é **snapshot**: ao criar sem informar `metaSegundos`, o servidor copia `metaSemanalSegundos` do plano ativo; se não houver plano ativo → `422 VALIDACAO_INVALIDA`. Alterações posteriores no plano não reescrevem semanas existentes (`RN-CH-01`).
- `dataInicio`/`dataFim` podem ser `null` quando o rótulo importado é inválido (`PD-016`, aberta), mantendo `rotuloPeriodo` original.
- **Metas e snapshots (`PD-006`/`PD-007` decididas):** semanas históricas mantêm `metaSegundos = 151200` (42h, `I2`); o snapshot divergente de metas diárias do Controle de Horas (`B2:I2`, 50h = 180000 s) é preservado no plano histórico (`metasDiariasInformadas`) e sinalizado com aviso `PD-007` (`DIVERGENCIA`/`INFO`), sem correção silenciosa. Novas semanas copiam a meta do plano ativo do usuário.

**`POST/PUT` — `SemanaHorasInput`:**

```json
{
  "ano": 2026,
  "rotuloPeriodo": "07/12 - 13/12",
  "dataInicio": "2026-12-07",
  "dataFim": "2026-12-13",
  "metaSegundos": 151200,
  "dias": [
    { "diaSemana": 1, "duracaoSegundos": 21600 },
    { "diaSemana": 2, "duracaoSegundos": 21600 },
    { "diaSemana": 3, "duracaoSegundos": 21600 },
    { "diaSemana": 4, "duracaoSegundos": 21600 },
    { "diaSemana": 5, "duracaoSegundos": 21600 },
    { "diaSemana": 6, "duracaoSegundos": 21600 },
    { "diaSemana": 7, "duracaoSegundos": 21600 }
  ]
}
```

- `dias` deve conter exatamente os 7 dias (1..7), sem duplicatas → `422 VALIDACAO_INVALIDA`; `duracaoSegundos` inteiro entre 0 e 86400 (24h/dia, proposto); `ano` 2000..2100; `rotuloPeriodo` 1..50; `dataInicio ≤ dataFim` quando ambos informados; unicidade por usuário `(usuario_id, ano, rotuloPeriodo)` → `409 CONFLITO_UNICIDADE`.

| Método | Rota | Corpo / Query | Resposta | Erros relevantes |
|---|---|---|---|---|
| GET | `/api/v1/controle-horas/semanas` | `ano`, `pagina`, `tamanhoPagina`, `ordenarPor` (`ano` padrão, `rotuloPeriodo`, `criadoEm`), `direcao` | `200 PaginacaoDto<SemanaHorasDto>` | `400` |
| POST | `/api/v1/controle-horas/semanas` | `SemanaHorasInput` | `201 SemanaHorasDto` + `Location` | `400`, `409`, `422` |
| GET | `/api/v1/controle-horas/semanas/{id}` | — | `200 SemanaHorasDto` | `404` |
| PUT | `/api/v1/controle-horas/semanas/{id}` | `SemanaHorasInput` | `200 SemanaHorasDto` | `400`, `404`, `409`, `422` |
| DELETE | `/api/v1/controle-horas/semanas/{id}` | — | `204` (proposto: somente semanas sem `origemImportacaoId`; importadas → `409 REGRA_NEGOCIO_VIOLADA`) | `404`, `409` |
| GET | `/api/v1/controle-horas/resumo` | `ano` (opcional) | `200 ResumoControleHorasDto` | `400` |

**`ResumoControleHorasDto`** (valores do histórico importado, sem filtro de ano):

```json
{
  "filtroAno": null,
  "totalSemanas": 67,
  "totalGeralSegundos": 5880420,
  "mediaSemanalSegundos": 87767.46,
  "semanasAbaixo90": 52,
  "semanasAcima100": 13,
  "ultimaSemana": {
    "id": "b8c9d0e1-f2a3-4b4c-8d5e-7f8a9b0c1d2e",
    "ano": 2025,
    "rotuloPeriodo": "21/07 - 27/07",
    "percentual": 0.904762
  },
  "porAno": [
    { "ano": 2023, "totalSegundos": 1095840, "semanas": 16 },
    { "ano": 2024, "totalSegundos": 1286748, "semanas": 25 },
    { "ano": 2025, "totalSegundos": 3497832, "semanas": 26 }
  ],
  "avisos": [
    { "codigo": "PD-016", "mensagem": "Histórico contém lacuna de ~31 semanas e rótulos inválidos preservados como importados.", "severidade": "ATENCAO" }
  ]
}
```

> Totais conferidos: `2023 = 304,40h = 1.095.840 s` (16 semanas); `2024 = 357,43h = 1.286.748 s` (25); `2025 = 971,62h = 3.497.832 s` (26); total `1.633,45h = 5.880.420 s`; média `24,38h/semana ≈ 87.767,46 s`. `mediaSemanalSegundos = totalGeralSegundos / totalSemanas` com 2 casas (half-up). `semanasAbaixo90 = 52`, `semanasAcima100 = 13` (valores derivados da CF `K<90%` e do histórico). `ultimaSemana` é a semana de maior `ano` e, dentro dele, a última em ordem cronológica: linha 71, `21/07 - 27/07`, 2025, `38h/42h = 0,9047619048` (não alerta, pois `≥ 90%`); o `id` no exemplo é apenas ilustrativo.
- Com `ano=2025`, os totais refletem apenas aquele ano; `filtroAno` replica o parâmetro. Todos os totais são calculados somente sobre as semanas do usuário autenticado (`usuario_id` do token).

### 3.8 Simulados — M05 / UC-07 e UC-08

**Regras:** `RN-AF-01`..`RN-AF-07`. **Pendências abertas:** `PD-001`..`PD-005`. **Testes:** `TE-01`..`TE-05`, `TE-37`.

**`SimuladoDto`:**

```json
{
  "id": "c9d0e1f2-a3b4-4c5d-8e6f-8a9b0c1d2e3f",
  "titulo": "SIMULADO INICIAL",
  "ordem": 1,
  "numeroOriginal": 1,
  "blocoOrigem": 1,
  "dataRealizacao": null,
  "observacao": null,
  "totalQuestoes": 120,
  "totalCertas": 63,
  "totalErradas": 57,
  "totalEmBranco": 0,
  "rendimentoTotal": 0.525,
  "nivelTotal": "2",
  "resultados": [
    {
      "id": "d0e1f2a3-b4c5-4d6e-8f7a-9b0c1d2e3f4a",
      "ordem": 9,
      "disciplinaId": null,
      "disciplinaTexto": "Raciocínio Lógico",
      "totalQuestoes": 12,
      "certas": 5,
      "erradas": 7,
      "emBranco": 0,
      "rendimento": 0.416667,
      "nivel": "1",
      "limiteInferiorNivel": 0.51
    }
  ],
  "avisos": [
    { "codigo": "PD-002", "mensagem": "Resultado histórico com limite inferior de nível 51% (célula H11); regra padrão é 50%.", "severidade": "ATENCAO" }
  ],
  "criadoEm": "2026-12-21T18:30:00Z",
  "atualizadoEm": "2026-12-21T18:30:00Z"
}
```

> Exemplo com totais reais do bloco 1 (`SIMULADO INICIAL`: 120/63/57/0, 52,5%, nível 2). O resultado de `Raciocínio Lógico` ilustra a exceção histórica `H11` (`G11 = 5/12 = 0,4167`; `limiteInferiorNivel = 0.51`). `limiteInferiorNivel` é `null` para a regra padrão (`0.50`); o servidor só persiste `0.51` para o resultado importado do bloco 1/linha 11.

**Cálculos por resultado (`RN-AF-02`..`RN-AF-04`, `RN-AF-05`):**

- `emBranco = totalQuestoes − certas − erradas` (derivado; não é enviado no input).
- `rendimento = certas / totalQuestoes`; `null` se `totalQuestoes = 0`.
- `nivel`: `"3"` se `rendimento >= 0.80`; `"1"` se `rendimento < limiteInferior` (`0.50` padrão, ou `0.51` no resultado histórico `H11`); `"2"` caso contrário. Em `rendimento = null` → `nivel = null`.
- Totais do simulado: `totalQuestoes = Σ`; `totalCertas = Σ`; `totalErradas = Σ`; `totalEmBranco = totalQuestoes − totalCertas − totalErradas` (não é `SUM` das linhas, `RN-AF-05`); `rendimentoTotal = totalCertas / totalQuestoes` (ponderado); `nivelTotal` pela mesma regra (`0.50`/`0.80`).
- Exemplos de aceite: `(120, 63, 57)` → `emBranco 0`, `0.525`, `"2"`; `(120, 96, 22)` → `emBranco 2`, `0.80`, `"3"`; `(120, 60, 44)` → `emBranco 16`, `0.50`, `"2"` (limite inferior não é `< 50%`); `(120, 58, 47)` → `0.483333`, `"1"`.

**`ResultadoSimuladoInput`:** `{ ordem?, disciplinaId?, disciplinaTexto, totalQuestoes, certas, erradas }`.

| Método | Rota | Corpo / Query | Resposta | Erros relevantes |
|---|---|---|---|---|
| GET | `/api/v1/simulados` | `pagina`, `tamanhoPagina`, `ordenarPor` (`ordem` padrão, `criadoEm`, `dataRealizacao`), `direcao` | `200 PaginacaoDto<SimuladoResumoDto>` | `400` |
| POST | `/api/v1/simulados` | `{ titulo, ordem?, numeroOriginal?, blocoOrigem?, dataRealizacao?, observacao?, resultados?: [ResultadoSimuladoInput] }` | `201 SimuladoDto` + `Location` | `400`, `409 CONFLITO_UNICIDADE`, `422` |
| GET | `/api/v1/simulados/{id}` | — | `200 SimuladoDto` (com `resultados` ordenados por `ordem`) | `404` |
| PUT | `/api/v1/simulados/{id}` | `{ titulo, ordem, dataRealizacao?, observacao? }` | `200 SimuladoDto` | `400`, `404`, `409`, `422` |
| DELETE | `/api/v1/simulados/{id}` | — | `204` (proposto: somente sem `origemImportacaoId`; importados → `409 REGRA_NEGOCIO_VIOLADA`) | `404`, `409` |
| PUT | `/api/v1/simulados/{id}/resultados` | `{ "resultados": [ResultadoSimuladoInput, ...] }` (substitui todos) | `200 SimuladoDto` | `400`, `404`, `422 LIMITE_RESULTADOS_EXCEDIDO`, `422 DISCIPLINA_DUPLICADA`, `422 VALIDACAO_INVALIDA` |
| POST | `/api/v1/simulados/{id}/resultados` | `ResultadoSimuladoInput` (adiciona um) | `201 ResultadoSimuladoDto` + `Location` | `400`, `404`, `409` (ordem duplicada), `422` |
| DELETE | `/api/v1/simulados/{id}/resultados/{resultadoId}` | — | `204` (totais recalculados) | `404` |
| GET | `/api/v1/simulados/{id}/grafico` | — | `200 GraficoSimuladoDto` | `404` |

**`SimuladoResumoDto`:** `{ id, titulo, ordem, numeroOriginal, dataRealizacao, totalQuestoes, totalCertas, totalErradas, totalEmBranco, rendimentoTotal, nivelTotal, quantidadeResultados, avisos[] }`.

**`GraficoSimuladoDto`:**

```json
{
  "simuladoId": "c9d0e1f2-a3b4-4c5d-8e6f-8a9b0c1d2e3f",
  "titulo": "SIMULADO INICIAL",
  "itens": [
    { "ordem": 1, "disciplinaTexto": "Direito Constitucional", "rendimento": 0.6, "nivel": "2" }
  ],
  "avisos": []
}
```

- O gráfico usa **somente** as disciplinas daquele simulado (nunca a linha `TOTAL`), na ordem dos resultados; simulado sem resultados → `itens: []` e sem erro. Não reproduz as referências quebradas dos gráficos 3–7 e 17–27 (`RN-AF-07`, `PD-004`).
- **Validações propostas:** `titulo` 1..250; `ordem ≥ 1` e única por usuário (`ux_simulados_ordem` em `(usuario_id, ordem)`); máximo de 20 resultados (`422 LIMITE_RESULTADOS_EXCEDIDO`); `totalQuestoes`, `certas`, `erradas` inteiros ≥ 0; `certas + erradas ≤ totalQuestoes` → `422 VALIDACAO_INVALIDA`; `disciplinaTexto` 1..250; `certas + erradas ≤ totalQuestoes`; disciplina duplicada no mesmo simulado (mesma `disciplinaId` quando presente e mesmo `disciplinaTexto` normalizado) → `422 DISCIPLINA_DUPLICADA`; `ordem` do resultado 1..20 única no simulado → `409`/`422`.
- **`dataRealizacao` não existe na planilha**: campo opcional proposto; não é preenchido pela importação.
- Blocos-modelo 18–27 não são importados (`RN-AF-06`). O importador registra alertas `PD-002`/`PD-003`/`PD-005` conforme o caso, sem alterar os valores históricos.

---
### 3.9 Materiais de estudo — M08 / UC-09

**Regras:** `RN-ME-01`. **Decisões aplicadas:** `PD-027`. **Pendências abertas:** `PD-020`. **Testes:** `TE-26`, `TE-37`.

**`MaterialEstudoDto`** (exemplo com o único registro importado):

```json
{
  "id": "a1b2c3d4-1111-4a2b-8c3d-4e5f6a7b8c9d",
  "disciplinaId": null,
  "disciplinaTexto": "Português\nVariados: Domínio Da Estrutura Diafórica",
  "tipo": "PDF",
  "titulo": "Aula 1 – Compreensão e Interpretação de Textos Gêneros",
  "autorProfessor": null,
  "editora": null,
  "ano": null,
  "ativo": true,
  "avisos": [
    { "codigo": "PD-020", "mensagem": "Disciplina e assunto vêm no mesmo campo de texto; separação pendente de decisão.", "severidade": "INFO" }
  ],
  "criadoEm": "2026-12-21T18:30:00Z",
  "atualizadoEm": "2026-12-21T18:30:00Z"
}
```

**`MaterialEstudoInput`:** `{ disciplinaId?, disciplinaTexto?, tipo, titulo, autorProfessor?, editora?, ano? }`.

| Método | Rota | Corpo / Query | Resposta | Erros relevantes |
|---|---|---|---|---|
| GET | `/api/v1/materiais-estudo` | `q`, `disciplinaId`, `tipo`, `ativo`, `pagina`, `tamanhoPagina`, `ordenarPor` (`titulo` padrão, `criadoEm`), `direcao` | `200 PaginacaoDto<MaterialEstudoDto>` | `400` |
| POST | `/api/v1/materiais-estudo` | `MaterialEstudoInput` | `201 MaterialEstudoDto` + `Location` | `400`, `422 VALIDACAO_INVALIDA` |
| GET | `/api/v1/materiais-estudo/{id}` | — | `200 MaterialEstudoDto` | `404` |
| PUT | `/api/v1/materiais-estudo/{id}` | `MaterialEstudoInput` | `200 MaterialEstudoDto` | `400`, `404`, `422`, `409` |
| DELETE | `/api/v1/materiais-estudo/{id}` | — | `204` (inativação lógica: `ativo=false`) | `404` |

- **Validações propostas:** `tipo` e `titulo` obrigatórios (1..50 e 1..400); `disciplinaTexto` até 400 (preserva quebras de linha); `ano` entre 1900 e ano atual + 1; se `disciplinaId` vier preenchido, o servidor pode preencher/validar `disciplinaTexto`; texto composto permanece como importado até `PD-020` (aberta); o vínculo canônico (`disciplinaId`) é resolvido pelo catálogo + aliases do usuário (`PD-027`, decidida). Campo `tipo` é texto livre (ex.: `PDF`), sem lista fechada na planilha.

### 3.10 Progresso de leitura de PDFs — M08 / UC-10

**Regras:** `RN-RP-01`..`RN-RP-03`. **Decisões aplicadas:** `PD-017` (A + métrica complementar), `PD-018` (C). **Pendências abertas:** `PD-019`. **Testes:** `TE-15`..`TE-17`, `TE-37`.

**`ProgressoPdfDto`** (recorte do snapshot importado):

```json
{
  "id": "b2c3d4e5-2222-4b3c-8d4e-5f6a7b8c9d0e",
  "nome": "Revisão PDF Projeto Missão",
  "itens": [
    {
      "id": "c3d4e5f6-3333-4c4d-8e5f-6a7b8c9d0e1f",
      "ordem": 12,
      "disciplinaId": null,
      "disciplinaTexto": "Arquivologia",
      "totalPdfs": 11,
      "lidos": 0,
      "pendentes": 11,
      "pendentesImportado": 0,
      "progresso": 0.0,
      "ultimaLeitura": null,
      "avisos": [
        { "codigo": "PD-018", "tipo": "DIVERGENCIA", "mensagem": "Valor importado de pendentes (D13 = 0) preservado em pendentesImportado; pendentes calculados = total − lidos = 11.", "severidade": "ATENCAO" }
      ]
    }
  ],
  "totais": {
    "totalPdfs": 147,
    "lidos": 45,
    "pendentesImportados": 91,
    "pendentesReais": 102,
    "pendentesReaisPercentual": 0.693878,
    "totalQueFaltamLegado": 0.569395,
    "progressoMedio": 0.430605
  },
  "avisos": [
    { "codigo": "PD-017", "tipo": "DIVERGENCIA", "mensagem": "Pendentes reais (102/147 = 69,39%) é o indicador principal; o KPI legado totalQueFaltamLegado (1 − média dos progressos = 56,94%) é mantido e rotulado.", "severidade": "INFO" },
    { "codigo": "PD-018", "tipo": "DIVERGENCIA", "mensagem": "D13 = 0 em Arquivologia preservado em pendentesImportado; pendentes calculados = 11 e soma de pendentes = 102 (soma de D = 91).", "severidade": "ATENCAO" }
  ],
  "criadoEm": "2026-12-21T18:30:00Z",
  "atualizadoEm": "2026-12-21T18:30:00Z"
}
```

- **Campos derivados por item:** `pendentes = totalPdfs − lidos` (`RN-RP-01`); `progresso = lidos / totalPdfs` (`null` se `totalPdfs = 0`; `RN-RP-02`); `pendentesImportado` é somente leitura e preserva o valor da coluna `D` quando diverge de `pendentes` (em Arquivologia: `pendentesImportado = 0` e `pendentes = 11`; `PD-018`, opção C), sendo `null` quando consistente; nunca é sobrescrito por `pendentes`.
- **Totais (`PD-017`/`PD-018` decididas):** `totalPdfs = 147`, `lidos = 45`, `pendentesImportados = 91` (soma dos valores importados de `D`, incluindo o `0` de Arquivologia, preservada para auditoria), `pendentesReais = Σ(totalPdfs − lidos) = 102`. **Indicador principal/ponderado:** `pendentesReaisPercentual = 102/147 = 0,693878` (**69,39%**, “Pendentes reais”). **KPI legado rotulado:** `totalQueFaltamLegado = 1 − média aritmética simples dos progressos das 12 linhas = 0,569395` (**56,94%**, `RN-RP-03`), acompanhado de `progressoMedio = 1 − totalQueFaltamLegado = 0,430605` (43,06%). Nenhum dos dois substitui o outro: ambos são expostos com rótulo explícito.
- **Item sem dados:** `totalPdfs = 0` → `progresso = null`, sem erro (`CA-M08-03`); `lidos > totalPdfs` → `422 VALIDACAO_INVALIDA` (proposto).

**`ProgressoPdfResumoDto`:** `{ id, nome, quantidadeItens, totalPdfs, lidos, pendentesImportados, pendentesReais, pendentesReaisPercentual, totalQueFaltamLegado, progressoMedio, criadoEm, atualizadoEm }`.

**`ItemProgressoPdfInput`:** `{ ordem?, disciplinaId?, disciplinaTexto, totalPdfs, lidos, ultimaLeitura? }`.

| Método | Rota | Corpo / Query | Resposta | Erros relevantes |
|---|---|---|---|---|
| GET | `/api/v1/progresso-pdfs` | — | `200 ProgressoPdfResumoDto[]` (lista pequena) | — |
| POST | `/api/v1/progresso-pdfs` | `{ nome }` | `201 ProgressoPdfDto` (snapshot vazio) | `400`, `422` |
| GET | `/api/v1/progresso-pdfs/{id}` | — | `200 ProgressoPdfDto` | `404` |
| PUT | `/api/v1/progresso-pdfs/{id}` | `{ nome }` | `200 ProgressoPdfDto` | `400`, `404`, `422` |
| POST | `/api/v1/progresso-pdfs/{id}/itens` | `ItemProgressoPdfInput` | `201 ItemProgressoPdfDto` | `400`, `404`, `409`, `422` |
| PUT | `/api/v1/progresso-pdfs/{id}/itens/{itemId}` | `ItemProgressoPdfInput` | `200 ItemProgressoPdfDto` | `400`, `404`, `422` |
| DELETE | `/api/v1/progresso-pdfs/{id}/itens/{itemId}` | — | `204` (proposto: somente em snapshot sem `origemImportacaoId`; importado → `409 REGRA_NEGOCIO_VIOLADA`) | `404`, `409` |
| GET | `/api/v1/progresso-pdfs/{id}/resumo` | — | `200 ResumoProgressoPdfDto` | `404` |

**`ResumoProgressoPdfDto`** = `{ progressoId, quantidadeItens, totais: { totalPdfs, lidos, pendentesImportados, pendentesReais, pendentesReaisPercentual, totalQueFaltamLegado, progressoMedio }, avisos[] }`.

- `ultimaLeitura` aceita `YYYY-MM-DD`; data futura gera aviso, não bloqueio (proposto). `ordem` é única no snapshot (auto-incrementada quando omitida).
- `PUT` em item de snapshot importado é permitido (correção do usuário) e recalcula totais/indicadores; `pendentes = totalPdfs − lidos` é recalculado na leitura. O aviso `PD-018` do item permanece enquanto o valor importado (`pendentesImportado`) divergir do calculado; se o usuário limpar explicitamente o snapshot importado do item, o aviso deixa de aparecer só naquele item. Os dois indicadores — `pendentesReaisPercentual` (principal) e `totalQueFaltamLegado` (KPI legado rotulado) — são sempre recalculados e retornados juntos (`PD-017` decidida). `lidos > totalPdfs` → `422 VALIDACAO_INVALIDA`.

### 3.11 Análise de matérias — M08 / UC-11

**Regras:** `RN-AM-01`. **Pendências abertas:** `PD-020`. **Testes:** `TE-27`, `TE-37`.

**`AnaliseMateriaDto`** (primeiro dos 3 registros importados):

```json
{
  "id": "d4e5f6a7-4444-4d5e-8f6a-7b8c9d0e1f2a",
  "temaPdf": "00 Objeto, Objetivo e Finalidade da Contabilidade",
  "disciplinaId": null,
  "disciplinaTexto": "Contabilidade ",
  "dataInicio": null,
  "dataTermino": null,
  "statusTexto": "concluido",
  "ultimaRevisao": null,
  "observacoes": null,
  "avisos": [],
  "criadoEm": "2026-12-21T18:30:00Z",
  "atualizadoEm": "2026-12-21T18:30:00Z"
}
```

**`AnaliseMateriaInput`:** `{ temaPdf, disciplinaId?, disciplinaTexto?, dataInicio?, dataTermino?, statusTexto?, ultimaRevisao?, observacoes? }`.

| Método | Rota | Corpo / Query | Resposta | Erros relevantes |
|---|---|---|---|---|
| GET | `/api/v1/analises-materias` | `disciplinaId`, `status`, `q`, `pagina`, `tamanhoPagina`, `ordenarPor` (`temaPdf` padrão, `criadoEm`), `direcao` | `200 PaginacaoDto<AnaliseMateriaDto>` | `400` |
| POST | `/api/v1/analises-materias` | `AnaliseMateriaInput` | `201 AnaliseMateriaDto` + `Location` | `400`, `422 VALIDACAO_INVALIDA` |
| GET | `/api/v1/analises-materias/{id}` | — | `200 AnaliseMateriaDto` | `404` |
| PUT | `/api/v1/analises-materias/{id}` | `AnaliseMateriaInput` | `200 AnaliseMateriaDto` | `400`, `404`, `422` |

- **Sem `DELETE` no MVP:** a planilha não define exclusão nem coluna de soft delete para análise; uma eventual remoção será definida junto com `PD-020`.
- **Validações propostas:** `temaPdf` e `disciplinaTexto`/`disciplinaId` obrigatórios (1..400 / 1..200); `dataTermino ≥ dataInicio` quando ambas preenchidas → `422 VALIDACAO_INVALIDA`; `statusTexto` texto livre (1..100, preserva `concluido` sem acento); `q` busca em `temaPdf`, `disciplinaTexto`, `statusTexto` e `observacoes`. Não normalizar silenciosamente o espaço final de `"Contabilidade "` (`CA-M08-04`).

### 3.12 Raio X PF — M07 / UC-12

**Regras:** `RN-RX-01`..`RN-RX-04`. **Decisões aplicadas:** `PD-027`. **Pendências abertas:** `PD-021`, `PD-022`. **Testes:** `TE-18`..`TE-21`, `TE-37`.

**`RaioXSnapshotDto`** (recorte de `Língua Portuguesa`; os demais blocos seguem o mesmo formato):

```json
{
  "id": "e5f6a7b8-5555-4e6f-8a7b-8c9d0e1f2a3b",
  "nome": "Raio X PF",
  "descricao": null,
  "origem": "RAIO X PF",
  "dataReferencia": null,
  "totalQuestoes": 6350,
  "quantidadeItens": 174,
  "disciplinas": [
    {
      "disciplinaId": null,
      "disciplinaTexto": " Língua Portuguesa ",
      "totalQuestoes": 1970,
      "itens": [
        {
          "id": "f6a7b8c9-6666-4f7a-8b8c-9d0e1f2a3b4c",
          "ordem": 3,
          "topicoId": null,
          "topicoTexto": "Classes de palavras ",
          "quantidade": null,
          "percentual": 0.13,
          "percentualAcumulado": null,
          "revisaoTexto": null,
          "revisaoData": null,
          "avisos": [
            { "codigo": "PD-021", "mensagem": "Linha LP 74 tem percentual 0,13 sem quantidade (B) nem acumulado (D) no original; valor preservado.", "severidade": "ATENCAO" }
          ]
        }
      ]
    }
  ],
  "avisos": [
    { "codigo": "PD-022", "mensagem": "Snapshot estático: o uso como previsão de prova futura e o recálculo dinâmico dependem de decisão.", "severidade": "ATENCAO" }
  ],
  "criadoEm": "2026-12-21T18:30:00Z",
  "atualizadoEm": "2026-12-21T18:30:00Z"
}
```

- **Estrutura:** 1 snapshot, 10 disciplinas, 174 itens, 173 com quantidade; soma 6.350. `percentual` e `percentualAcumulado` são frações decimais com 2 casas (ex.: `0.13` = 13%; `0.56` = 56%), persistidas como `numeric(6,4)`. `percentualAcumulado` é calculado pela soma bruta das quantidades (não pela soma dos percentuais arredondados, `RN-RX-03`).
- **Exceção LP linha 74:** `quantidade = null`, `percentual = 0.13` (importado), `percentualAcumulado = null`; a disciplina continua com `totalQuestoes = 1970` (soma das quantidades existentes). Não inferir `187` nem outro total; os totais por disciplina são exatamente os do histórico.
- **Revisão:** `revisaoTexto` preserva `Data mining 30/05` (`E61`); `revisaoData` guarda datas originalmente preenchidas; nunca converter texto em data.
- **Catálogo canônico (`PD-027`, decidida):** cada `disciplinaTexto` do Raio X é confrontada com o catálogo do usuário + aliases; quando reconhecida, `disciplinaId` é preenchido e o texto original permanece. `Redação Oficial` (ausente do catálogo canônico de 10 disciplinas) permanece com `disciplinaId = null` e gera item `PENDENTE` em `aliases_pendentes` até confirmação do usuário.

**`RaioXSnapshotResumoDto`:** `{ id, nome, origem, dataReferencia, totalQuestoes, quantidadeItens, criadoEm, atualizadoEm }`.

**`ResumoRaioXDto`:**

```json
{
  "snapshotId": "e5f6a7b8-5555-4e6f-8a7b-8c9d0e1f2a3b",
  "totalQuestoes": 6350,
  "quantidadeItens": 174,
  "porDisciplina": [
    { "disciplinaId": null, "disciplinaTexto": "CONTABILIDADE GERAL", "totalQuestoes": 187 },
    { "disciplinaId": null, "disciplinaTexto": "ESTATÍSTICA", "totalQuestoes": 261 },
    { "disciplinaId": null, "disciplinaTexto": "INFORMÁTICA", "totalQuestoes": 855 },
    { "disciplinaId": null, "disciplinaTexto": " Língua Portuguesa ", "totalQuestoes": 1970 },
    { "disciplinaId": null, "disciplinaTexto": "Redação Oficial", "totalQuestoes": 183 },
    { "disciplinaId": null, "disciplinaTexto": "Raciocínio Lógico", "totalQuestoes": 333 },
    { "disciplinaId": null, "disciplinaTexto": "Noções de Direito Administrativo", "totalQuestoes": 793 },
    { "disciplinaId": null, "disciplinaTexto": "Noções de Direito Constitucional", "totalQuestoes": 544 },
    { "disciplinaId": null, "disciplinaTexto": "Noções de Direito Penal", "totalQuestoes": 806 },
    { "disciplinaId": null, "disciplinaTexto": "Noções de Direito Processual Penal", "totalQuestoes": 418 }
  ],
  "avisos": []
}
```

| Método | Rota | Corpo / Query | Resposta | Erros relevantes |
|---|---|---|---|---|
| GET | `/api/v1/raio-x-pf/snapshots` | — | `200 RaioXSnapshotResumoDto[]` | — |
| POST | `/api/v1/raio-x-pf/snapshots` | `{ nome, descricao?, origem?, dataReferencia? }` | `201 RaioXSnapshotDto` | `400`, `422` |
| GET | `/api/v1/raio-x-pf/snapshots/{id}` | `disciplinaId` (opcional) | `200 RaioXSnapshotDto` | `404` |
| PUT | `/api/v1/raio-x-pf/snapshots/{id}` | `{ nome, descricao?, origem?, dataReferencia? }` (metadados) | `200 RaioXSnapshotResumoDto` | `400`, `404`, `422` |
| GET | `/api/v1/raio-x-pf/snapshots/{id}/resumo` | — | `200 ResumoRaioXDto` | `404` |
| POST | `/api/v1/raio-x-pf/snapshots/{id}/itens` | `ItemRaioXInput` *(condicional a `PD-022`)* | `201 ItemRaioXDto` | `404`, `422 OPERACAO_NAO_SUPORTADA_PENDENTE` |
| PUT | `/api/v1/raio-x-pf/snapshots/{id}/itens/{itemId}` | `ItemRaioXInput` *(condicional a `PD-022`)* | `200 ItemRaioXDto` | `404`, `422 OPERACAO_NAO_SUPORTADA_PENDENTE` |
| DELETE | `/api/v1/raio-x-pf/snapshots/{id}/itens/{itemId}` | — *(condicional a `PD-022`)* | `204` | `404`, `422 OPERACAO_NAO_SUPORTADA_PENDENTE` |

- **`ItemRaioXInput`:** `{ disciplinaId?, disciplinaTexto, ordem, topicoId?, topicoTexto, quantidade, revisaoTexto?, revisaoData? }` (percentual e acumulado calculados pelo servidor quando `PD-022` permitir modo dinâmico; ver `CA-M07-02`, tolerância de 0,005 ponto percentual, arredondamento half-up).
- **Imutabilidade enquanto `PD-022` estiver aberto:** o snapshot importado é somente leitura; chamadas de escrita em itens retornam `422 OPERACAO_NAO_SUPORTADA_PENDENTE` com `errors`/`avisos` citando `PD-022` (o mesmo vale para snapshots cujo `origemImportacaoId` não é nulo). `POST /snapshots` e `PUT` de metadados são permitidos; a política de recomposição de percentuais/acumulados será definida com `PD-022`.

### 3.13 Registros de aula (diário) — M09 / UC-13

**Regras:** `RN-AA-01`..`RN-AA-06`. **Decisão aplicada:** `PD-023` (opção A — pontos líquidos manuais). **Pendências abertas:** `PD-024`. **Testes:** `TE-28`..`TE-30`, `TE-37`.

**`RegistroAulaDto`** (registro real da linha 8 — dia 4, `10h`, questões `20`, pontos líquidos `14`):

```json
{
  "id": "a7b8c9d0-7777-4a8b-8c9d-0e1f2a3b4c5d",
  "data": "2024-02-07",
  "diaOriginal": 4,
  "videoaulaSegundos": 36000,
  "totalAulaSegundos": 36000,
  "concluido": true,
  "questoes": 20,
  "pontosLiquidos": 14,
  "repoAulaSegundos": 0,
  "horasLiquidasSegundos": null,
  "horasEstudadasSegundos": null,
  "avisos": [
    { "codigo": "PD-024", "tipo": "PENDENCIA", "mensagem": "Horas líquidas e horas estudadas não têm cálculo definido; campos opcionais.", "severidade": "INFO" }
  ],
  "criadoEm": "2026-12-21T18:30:00Z",
  "atualizadoEm": "2026-12-21T18:30:00Z"
}
```

**`RegistroAulaInput`:** `{ data, diaOriginal?, videoaulaSegundos, totalAulaSegundos?, questoes?, pontosLiquidos?, horasLiquidasSegundos?, horasEstudadasSegundos? }`.

- **Cálculos no servidor (`PD-023` decidida, opção A):** `concluido = videoaulaSegundos >= totalAulaSegundos` (`RN-AA-02`, inferida); `repoAulaSegundos = videoaulaSegundos − totalAulaSegundos` (`RN-AA-03`, pode ser negativo) em novos registros e edições; **na importação**, `repoAulaSegundos` é preenchido somente nas linhas 5–52 (48 registros, `H = A−D`, de −14400 s a −25200 s) e permanece `null` nas linhas 53–88, onde `H` está vazio; `totalAulaSegundos` padrão `36000` (10h) quando omitido. `pontosLiquidos` é **manual opcional** quando `questoes > 0` (positivo, zero ou negativo; os 18 pares históricos com `F > 0` são preservados) e automático `0` **apenas** quando `questoes = 0` (contrato: o servidor impõe `0` nesse caso, ignorando valor diferente enviado). `questoes = null` é permitido para registros históricos incompletos (linhas 57+). `horasLiquidasSegundos` e `horasEstudadasSegundos` são opcionais, sem cálculo automático enquanto `PD-024` estiver aberta.
- **Validações propostas:** `data` obrigatória e única por usuário (`ux_registros_aula_data` em `(usuario_id, data)`; duplicidade → `409 CONFLITO_UNICIDADE`); `videoaulaSegundos` entre 0 e 86400 (24h); `totalAulaSegundos` > 0; `questoes` inteiro ≥ 0; `pontosLiquidos` numérico (pode ser negativo); `diaOriginal` inteiro ≥ 1 apenas informativo — **não** é chave temporal nem obriga a existência do dia 55 (`RN-AA-06`); a chave temporal é `data`.
- **Divergência histórica:** se `videoaulaSegundos >= totalAulaSegundos` e o cliente tentar forçar `concluido=false`, `422 VALIDACAO_INVALIDA` (proposto; na importação o valor original é preservado e um alerta é registrado). `PUT` em registro importado recalcula os derivados e passa a preencher `repoAulaSegundos` (a ausência histórica deixa de valer para aquele registro).

| Método | Rota | Corpo / Query | Resposta | Erros relevantes |
|---|---|---|---|---|
| GET | `/api/v1/registros-aula` | `de`, `ate`, `pagina`, `tamanhoPagina`, `ordenarPor` (`data` padrão, `diaOriginal`, `criadoEm`), `direcao` | `200 PaginacaoDto<RegistroAulaDto>` | `400` |
| POST | `/api/v1/registros-aula` | `RegistroAulaInput` | `201 RegistroAulaDto` + `Location` | `400`, `409 CONFLITO_UNICIDADE`, `422` |
| GET | `/api/v1/registros-aula/{id}` | — | `200 RegistroAulaDto` | `404` |
| PUT | `/api/v1/registros-aula/{id}` | `RegistroAulaInput` | `200 RegistroAulaDto` | `400`, `404`, `409`, `422` |
| DELETE | `/api/v1/registros-aula/{id}` | — | `204` (proposto: somente sem `origemImportacaoId`; importados → `409 REGRA_NEGOCIO_VIOLADA`) | `404`, `409` |

### 3.14 Checklists de revisão de simulados — M06 / UC-14

**Regras:** `RN-AS-01`..`RN-AS-03`. **Decisões aplicadas:** `PD-025` (opções A + C — preserva as 13 grafias; texto livre + datalist), `PD-027`. **Pendências abertas:** `PD-026`. **Testes:** `TE-31`, `TE-37`.

**`ChecklistRevisaoDto`** (checklist importado; `itens` reduzido a 1 exemplo):

```json
{
  "id": "b8c9d0e1-8888-4b9c-8d0e-1f2a3b4c5d6e",
  "nome": "Revisão Simulados",
  "observacao": "OBS: 20 Questões de cada assunto",
  "quantidadeItens": 107,
  "itensComStatus": 43,
  "contagemPorStatus": {
    "Ok": 15,
    "Revisar": 6,
    "ESTUDAR**": 5,
    "OK": 4,
    "ok": 2,
    "Estudar": 2,
    "Terminar": 2,
    "Revisar > 100": 2,
    "Revisar > 50": 1,
    "Estudar**": 1,
    "estudar hj": 1,
    "Estudar 10x mais": 1,
    "CPC 16": 1
  },
  "itens": [
    {
      "id": "c9d0e1f2-9999-4c0d-8e1f-2a3b4c5d6e7f",
      "disciplinaId": null,
      "disciplinaTexto": "Contabilidade",
      "ordem": 4,
      "topicoId": null,
      "topicoTexto": "Comitê de Pronunciamentos Contábeis (CPC 00 ok, 01, 04, 12, 16, 26 ok, 27, 46, 48)",
      "statusTexto": "CPC 16",
      "observacao": null
    }
  ],
  "avisos": [
    { "codigo": "PD-026", "tipo": "PENDENCIA", "mensagem": "Observação '20 Questões de cada assunto' é apenas exibida; abrangência não definida.", "severidade": "INFO" }
  ],
  "criadoEm": "2026-12-21T18:30:00Z",
  "atualizadoEm": "2026-12-21T18:30:00Z"
}
```

- `contagemPorStatus` é um mapa `statusTexto → quantidade` calculado no servidor, case-sensitive e sem normalização (`Ok`, `OK` e `ok` são chaves distintas; `PD-025`, opções A + C decididas). `itensComStatus = Σ contagemPorStatus = 43`; `quantidadeItens = 107` (10 blocos). `CPC 16` é preservado como `statusTexto` importado, sinalizado com aviso `DIVERGENCIA`/`INFO` para revisão e **não** é contado como concluído. `statusSugestoes` (datalist) lista as grafias conhecidas do usuário sem bloquear valores novos.
- `ChecklistRevisaoResumoDto`: `{ id, nome, observacao, quantidadeItens, itensComStatus, criadoEm, atualizadoEm }`.

| Método | Rota | Corpo / Query | Resposta | Erros relevantes |
|---|---|---|---|---|
| GET | `/api/v1/checklists-revisao-simulado` | — | `200 ChecklistRevisaoResumoDto[]` | — |
| POST | `/api/v1/checklists-revisao-simulado` | `{ nome, observacao? }` | `201 ChecklistRevisaoDto` | `400`, `422` |
| GET | `/api/v1/checklists-revisao-simulado/{id}` | `disciplinaTexto`, `status` (filtro exato; opcional) | `200 ChecklistRevisaoDto` | `404` |
| PUT | `/api/v1/checklists-revisao-simulado/{id}` | `{ nome, observacao? }` | `200 ChecklistRevisaoDto` | `400`, `404`, `422` |
| POST | `/api/v1/checklists-revisao-simulado/{id}/itens` | `{ disciplinaId?, disciplinaTexto, ordem, topicoId?, topicoTexto, statusTexto?, observacao? }` | `201 ItemChecklistRevisaoDto` | `400`, `404`, `409`, `422` |
| PUT | `/api/v1/checklists-revisao-simulado/itens/{id}` | `{ statusTexto?, observacao? }` | `200 ItemChecklistRevisaoDto` | `400`, `404`, `422` |
| DELETE | `/api/v1/checklists-revisao-simulado/itens/{id}` | — | `204` (proposto; registra alerta de auditoria se item importado) | `404` |

- **`ItemChecklistRevisaoDto`:** `{ id, checklistId, disciplinaId, disciplinaTexto, ordem, topicoId, topicoTexto, statusTexto, statusSugestoes[], observacao, avisos[] }`. `statusTexto` é editável e texto livre validado (até 60 caracteres; `PD-025` decidida), com sugestões via datalist (`statusSugestoes`); valores fora das sugestões são aceitos; `null` limpa o status. O `GET` com `status` compara o texto exatamente como armazenado (a UI pode oferecer filtro case-insensitive como apresentação, sem alterar o valor). `PUT /itens/{id}` retorna o item atualizado; a contagem `contagemPorStatus` é obtida no `GET` do checklist.

### 3.15 Dashboard — M10 / UC-15

**Regras:** regras dos módulos de origem; `RN-CT-01`..`RN-CT-04`. **Pendências:** `PD-006`, `PD-007`, `PD-016`, `PD-017`, `PD-018`, `PD-021`, `PD-023`, `PD-024`. **Testes:** `TE-32` e testes de agregação/API.

**`GET /api/v1/dashboard/resumo`** retorna todos os cartões em uma única chamada, cada um com `fonte` (aba/célula/regra) e `avisos[]` aplicáveis. Sem dados → cartões com valores nulos/listas vazias e `estado: "SEM_DADOS"`? **Contrato:** cada seção possui `disponivel: boolean`; quando `false`, os demais campos podem ser nulos/vazios e a UI exibe estado vazio orientativo. Exemplo com os dados históricos importados:

```json
{
  "geradoEm": "2026-12-21T18:30:00Z",
  "simulados": {
    "disponivel": true,
    "total": 17,
    "ultimo": { "id": "c9d0e1f2-a3b4-4c5d-8e6f-8a9b0c1d2e3f", "titulo": "17° Simulado Missão Papa Fox (v14)", "ordem": 17, "rendimentoTotal": 0.541667, "nivelTotal": "2" },
    "serie": [ { "id": "c9d0e1f2-a3b4-4c5d-8e6f-8a9b0c1d2e3f", "ordem": 1, "titulo": "SIMULADO INICIAL", "rendimentoTotal": 0.525, "nivelTotal": "2" } ],
    "dataReferencia": null,
    "fonte": "AFERIÇÃO DE RENDIMENTO (blocos 1–17)",
    "avisos": []
  },
  "plano": {
    "disponivel": true,
    "planoId": "f3a4b5c6-d7e8-4f90-8a1b-2c3d4e5f6a7b",
    "nome": "Plano de Estudo PF (importado)",
    "metaSemanalSegundos": 151200,
    "cargaGradeSegundos": 241200,
    "divergenciaMetaCarga": true,
    "dataReferencia": null,
    "fonte": "PLANO DE ESTUDO (B24:N24, N25, grade B5:N16)",
    "avisos": [
      { "codigo": "PD-006", "tipo": "DIVERGENCIA", "mensagem": "Meta semanal histórica (42h) difere da carga da grade (67h); valores preservados e sinalizados.", "severidade": "INFO" },
      { "codigo": "PD-007", "mensagem": "Metas diárias divergentes no Controle de Horas (50h vs 42h).", "severidade": "ATENCAO" }
    ]
  },
  "horas": {
    "disponivel": true,
    "totalGeralSegundos": 5880420,
    "totalSemanas": 67,
    "mediaSemanalSegundos": 87767.46,
    "semanasAbaixo90": 52,
    "semanasAcima100": 13,
    "percentualUltimaSemana": 0.904762,
    "ultimaSemanaId": "b8c9d0e1-f2a3-4b4c-8d5e-7f8a9b0c1d2e",
    "dataReferencia": "2025-07-27",
    "fonte": "CONTROLE DE HORAS (J, K, M5)",
    "avisos": [ { "codigo": "PD-016", "mensagem": "Histórico com lacuna de ~31 semanas e rótulos inválidos.", "severidade": "ATENCAO" } ]
  },
  "gerenciamento": {
    "disponivel": true,
    "totalDisciplinas": 10,
    "totalTopicos": 77,
    "topicosComDesempenho": 0,
    "porDisciplina": [
      { "disciplinaId": "c0a1b2c3-d4e5-4f60-8a7b-9c0d1e2f3a4b", "disciplinaTexto": "LÍNGUA PORTUGUESA", "totalTopicos": 7, "totalQuestoes": 0, "certas": 0, "rendimento": null }
    ],
    "dataReferencia": null,
    "fonte": "GERENCIAMENTO (blocos 1–10)",
    "avisos": [ { "codigo": "PD-012", "mensagem": "Status de tópicos sem taxonomia definida.", "severidade": "INFO" } ]
  },
  "pdfs": {
    "disponivel": true,
    "progressoId": "b2c3d4e5-2222-4b3c-8d4e-5f6a7b8c9d0e",
    "totalPdfs": 147,
    "lidos": 45,
    "pendentesImportados": 91,
    "pendentesReais": 102,
    "progressoMedio": 0.430605,
    "totalQueFaltam": 0.569395,
    "dataReferencia": "2025-07-23",
    "fonte": "REVISÃO PDF PROJETO MISSÃO (B2:G13)",
    "avisos": [
      { "codigo": "PD-017", "tipo": "DIVERGENCIA", "mensagem": "Pendentes reais (102/147 = 69,39%) é o indicador principal; o KPI legado totalQueFaltamLegado (1 − média dos progressos = 56,94%) é mantido e rotulado.", "severidade": "INFO" },
      { "codigo": "PD-018", "tipo": "DIVERGENCIA", "mensagem": "D13 = 0 em Arquivologia preservado em pendentesImportado; pendentes calculados = 11 e soma de pendentes = 102 (soma de D = 91).", "severidade": "ATENCAO" }
    ]
  },
  "raioX": {
    "disponivel": true,
    "snapshotId": "e5f6a7b8-5555-4e6f-8a7b-8c9d0e1f2a3b",
    "nome": "Raio X PF",
    "totalQuestoes": 6350,
    "distribuicao": [
      { "disciplinaId": null, "disciplinaTexto": "CONTABILIDADE GERAL", "totalQuestoes": 187 },
      { "disciplinaId": null, "disciplinaTexto": " Língua Portuguesa ", "totalQuestoes": 1970 }
    ],
    "dataReferencia": null,
    "fonte": "RAIO X PF (snapshot importado)",
    "avisos": [ { "codigo": "PD-021", "mensagem": "LP linha 74 sem quantidade; percentual 0,13 isolado.", "severidade": "ATENCAO" } ]
  },
  "aulas": {
    "disponivel": true,
    "totalRegistros": 84,
    "concluidos": 12,
    "totalVideoaulaSegundos": 1278000,
    "totalQuestoes": 418,
    "totalPontosLiquidos": 99,
    "totalRepoAulaSegundos": -882000,
    "dataReferencia": "2024-04-27",
    "fonte": "FINAL (linhas 5–88)",
    "avisos": [
      { "codigo": "PD-023", "mensagem": "Fórmula de pontos líquidos para questões > 0 pendente; valores históricos manuais.", "severidade": "ATENCAO" },
      { "codigo": "PD-024", "mensagem": "Campos de horas líquidas/estudadas sem cálculo definido; preenchimento parcial.", "severidade": "ATENCAO" }
    ]
  }
}
```

> `gerenciamento.porDisciplina` no exemplo é um recorte; o endpoint retorna as 10 disciplinas com agregados calculados sobre `desempenhos_topico` (todos com contadores zero no histórico importado, portanto `rendimento = null`). `raioX.distribuicao` também é um recorte das 10 disciplinas. `simulados.serie` contém todos os simulados ordenados por `ordem` (recorte de 1 item no exemplo).

- **Contrato de agregação:** cada cartão deve trazer `fonte` (texto) e `avisos` (códigos `PD-xxx` relevantes, sem escolher interpretações alternativas). `CA-M10-01`/`CA-M10-02`: nenhum indicador pode omitir a origem nem mascarar divergência; `PD-017`/`PD-018` aparecem nos cartões de PDFs enquanto abertos. **`dataReferencia`** é a data de referência do conteúdo do cartão quando conhecida: `horas` = `dataFim` da última semana (`2025-07-27`), `pdfs` = maior `ultimaLeitura` (`2025-07-23`), `aulas` = última `data` (`2024-04-27`); nos demais cartões é `null` porque o Excel não informa data de referência. `geradoEm` é o instante da consulta, não a data de referência dos dados.
- **Sem parâmetros no MVP:** filtros de período/usuário só após `PD-028`; o dashboard lê o usuário do contexto de autenticação quando ativado.
- **Respostas:** `200 DashboardResumoDto`; `503` apenas se o banco estiver indisponível (via health/ready). Consultas usam projeções `AsNoTracking()` e no máximo um conjunto fixo de consultas agregadas (sem N+1).

---
## 4. Matriz de rastreabilidade — endpoint × UC × RN × teste

| Endpoint(s) | UC | Regras | Testes de equivalência | DTO principal / entrada | Tabelas |
|---|---|---|---|---|---|
| `POST /api/v1/auth/register`, `/verify-email`, `/resend-verification-code`, `/login`, `/external/google`, `/external/apple`, `/refresh`, `/logout` | UC-17 | `RN-CT-04` (auth SaaS — `PD-028`) | TE-33..TE-36 | `RegisterRequest`, `VerifyEmailRequest`, `LoginRequest`, `TokenResponseDto`, `ExternalLoginRequest`, `RefreshRequest`, `LogoutRequest` | `usuarios`, `email_verification_codes`, `refresh_tokens`, `usuarios_logins_externos` |
| `POST /importacoes/excel`, `GET /importacoes`, `GET /importacoes/{id}`, `GET /importacoes/{id}/alertas`, `GET /importacoes/{id}/pre-visualizacao`, `POST /importacoes/{id}/confirmar`, `POST /importacoes/{id}/cancelar` | UC-01 | RN-CT-01..04 | TE-22..TE-25, TE-37 | `ImportacaoDto`, `AlertaImportacaoDto`, `PreVisualizacaoImportacaoDto` | `importacoes_excel`, `importacoes_alertas`, `importacoes_staging` |
| `/disciplinas` (+ `/{id}`, `/{id}/aliases`), `/disciplinas/aliases-pendentes` (+ `/{id}/confirmar`, `/{id}/ignorar`) | UC-02 | RN-GE-01, RN-PE-04, RN-CT-02, RN-CT-04 | TE-08, TE-22, TE-23, TE-37 | `DisciplinaDto`, `AliasDisciplinaDto`, `AliasPendenteDto` | `disciplinas`, `disciplinas_alias`, `aliases_pendentes` |
| `/topicos` (+ `/{id}`, `/{id}/desempenho`, `/{id}/revisoes`), `GET /disciplinas/{disciplinaId}/topicos` | UC-02, UC-03, UC-04 | RN-GE-01..05, RN-CT-04 | TE-08, TE-09, TE-10, TE-37 | `TopicoDto`, `BlocoTopicosDto`, `DesempenhoTopicoDto` | `topicos_programaticos`, `desempenhos_topico`, `topicos_revisoes` |
| `/planos-estudo` (+ `/{id}`, `/metas-diarias`, `/blocos`, `/blocos-foco`, `/publicar`) | UC-05 | RN-PE-01..05, RN-PE-08, RN-PE-09, RN-CT-01 | TE-06, TE-07, TE-37 | `PlanoEstudoDto`, `BlocoHorarioDto`, `BlocoFocoDto` | `planos_estudo_semanal`, `planos_metas_dia`, `planos_blocos_horario`, `planos_blocos_foco` |
| `/estrategias-questoes` (+ `/{id}`, `/grupos`, `/itens`, `/ativar`) | UC-16 | RN-PE-05..RN-PE-08 | TE-07, TE-37 | `EstrategiaQuestoesDto`, `GrupoEstrategiaDto`, `ItemEstrategiaDto` | `estrategias_questoes`, `estrategias_grupos`, `estrategias_itens` |
| `/controle-horas/semanas` (+ `/{id}`), `GET /controle-horas/resumo` | UC-06, UC-15 | RN-CH-01..05, RN-CT-01 | TE-11..TE-14, TE-37 | `SemanaHorasDto`, `ResumoControleHorasDto` | `registros_horas_semanal`, `registros_horas_dia` |
| `/simulados` (+ `/{id}`, `/resultados`, `/resultados/{id}`, `/grafico`) | UC-07, UC-08 | RN-AF-01..07 | TE-01..TE-05, TE-37 | `SimuladoDto`, `SimuladoResumoDto`, `ResultadoSimuladoDto`, `GraficoSimuladoDto` | `simulados`, `simulados_resultados` |
| `/materiais-estudo` (+ `/{id}`) | UC-09 | RN-ME-01 | TE-26, TE-37 | `MaterialEstudoDto` | `materiais_estudo` |
| `/progresso-pdfs` (+ `/{id}`, `/itens/{itemId}`, `/resumo`) | UC-10 | RN-RP-01..03 | TE-15..TE-17, TE-37 | `ProgressoPdfDto`, `ItemProgressoPdfDto`, `ResumoProgressoPdfDto` | `progressos_leitura_pdf`, `progressos_leitura_pdf_itens` |
| `/analises-materias` (+ `/{id}`) | UC-11 | RN-AM-01 | TE-27, TE-37 | `AnaliseMateriaDto` | `analises_materia` |
| `/raio-x-pf/snapshots` (+ `/{id}`, `/resumo`, itens condicionais) | UC-12 | RN-RX-01..04 | TE-18..TE-21, TE-37 | `RaioXSnapshotDto`, `ItemRaioXDto`, `ResumoRaioXDto` | `snapshots_raio_x`, `itens_raio_x` |
| `/registros-aula` (+ `/{id}`) | UC-13 | RN-AA-01..06 | TE-28..TE-30, TE-37 | `RegistroAulaDto` | `registros_aula` |
| `/checklists-revisao-simulado` (+ `/{id}`, `/itens`, `/itens/{id}`) | UC-14 | RN-AS-01..03 | TE-31, TE-37 | `ChecklistRevisaoDto`, `ItemChecklistRevisaoDto` | `checklists_revisao_simulado`, `checklist_revisao_itens` |
| `/dashboard/resumo` | UC-15 | Regras dos módulos de origem, RN-CT-01..04 | TE-32 + agregação, TE-37 | `DashboardResumoDto` | Read models |
| `/health/live`, `/health/ready` | — | — | Smoke de infraestrutura | — | — |
| Service worker / shell PWA (frontend) | — | — | TE-38 | — | — |

**Cobertura:** todos os 17 casos de uso (`UC-01`..`UC-17`) possuem pelo menos um endpoint; todos os módulos `M00`..`M10` estão representados; os 38 cenários de teste (`TE-01`..`TE-38`) são detalhados em `PLANO-DE-TESTES-EQUIVALENCIA.md`. O contrato de autenticação (`M00`, `UC-17`) é detalhado em `CONTRATOS-API-AUTH.md` e referenciado nesta matriz. Endpoints novos além dos já citados em `CASOS-DE-USO.md` §4 são extensões compatíveis (sub-recursos e operações auxiliares), não substituem nenhum dos referenciados.

---

## 5. Pendências que afetam o contrato

**Status em 21/12/2026 (Fase 0):** 13 decisões aplicadas — `PD-006`, `PD-007`, `PD-008`, `PD-009`, `PD-012`, `PD-017`, `PD-018`, `PD-023`, `PD-025`, `PD-027`, `PD-028`, `PD-029`, `PD-030`; **17 pendências abertas** — `PD-001`..`PD-005`, `PD-010`, `PD-011`, `PD-013`..`PD-016`, `PD-019`..`PD-022`, `PD-024`, `PD-026`. Apenas as abertas podem gerar aviso `tipo = "PENDENCIA"`; as decididas aparecem, quando muito, como `DIVERGENCIA` informativa (§1.7). Fonte canônica: `PENDENCIAS-E-DUVIDAS.md`.

| PD | Status | Efeito no contrato da API | Endpoints / campos | Comportamento |
|---|---|---|---|---|
| PD-001 | Aberta | Códigos de nível sem legenda | `nivel`, `nivelTotal` | Retorna `"1"\|"2"\|"3"` e não inventa rótulo; UI exibe o código; aviso `PD-001` (`PENDENCIA`) |
| PD-002 | Aberta | Exceção `H11` (51%) | `resultados[].limiteInferiorNivel`, `nivel` | `limiteInferiorNivel = 0.51` somente no resultado histórico; novos simulados usam `0.50`; aviso `PD-002` (`PENDENCIA`) |
| PD-003 | Aberta | `F3:F17` constantes | Importação | Equivalência numérica preservada (`emBranco = total − certas − erradas`); alerta de importação `PD-003` |
| PD-004 | Aberta | Gráficos quebrados | `GET /simulados/{id}/grafico` | Gera série própria por simulado; nunca referencia outro bloco; aviso opcional `PD-004` |
| PD-005 | Aberta | Numeração/títulos | `ordem`, `numeroOriginal`, `blocoOrigem`, `titulo` | Preserva ambos; ordenação por `ordem` (posição do bloco), não por `numeroOriginal` |
| PD-006 | **Decidida (21/12/2026) — opção C** | Meta 42h × grade 67h | `PlanoEstudoDto.metaSemanalSegundos`, `metaSemanalSnapshotSegundos`, `cargaGradeSegundos`, `divergenciaMetaCarga` | Planos novos: meta própria alinhada à grade (`metaSemanal = Σ diárias`, sem snapshot); histórico: snapshot de `151200` s (42h) preservado com alerta informativo (`DIVERGENCIA`/`INFO`) frente a `241200` s (67h); ambos os valores expostos |
| PD-007 | **Decidida (21/12/2026) — opções A+B** | Metas diárias 50h × 42h | `PlanoEstudoDto.metasDiariasInformadas`, `avisos`, `ResumoControleHorasDto.avisos` | Novos planos consistentes (`metaSemanal = Σ diárias`); histórico preserva o snapshot de 50h (`B2:I2`) em `metasDiariasInformadas` apenas para auditoria/alerta frente a `I2` (42h); `metaSegundos` das semanas históricas = 42h; aviso `PD-007` (`DIVERGENCIA`/`INFO`) |
| PD-008 | **Decidida (21/12/2026) — opção C** | Estratégias conflitantes 120 × 108 | `/estrategias-questoes`, `versao`, `ativa`, `totalQuestoes`, `POST /{id}/ativar` | Estratégias versionadas e rotuladas sem mesclagem (`image2` 120q/10 disciplinas; `image3` 108q/5 disciplinas); apenas uma ativa por usuário (`ux_estrategias_questoes_ativa`); troca explícita via `POST /{id}/ativar`; conflito concorrente → `409 ESTRATEGIA_ATIVA_CONFLITO`; nenhuma ativa automaticamente na importação |
| PD-009 | **Decidida (21/12/2026) — opção C** | 3 posições × 4 disciplinas nos blocos de foco | `blocosFoco[]` | N itens independentes (`DisciplinaTexto`, `Carga`, `Blocos`, `DuracaoBloco`, `Ordem`), sem vínculo obrigatório entre `POSICAO` e `DISCIPLINA_PRIORIZADA` nem à grade; histórico com 7 registros (3 + 4); sem aviso de pendência |
| PD-010 | Aberta | Imagens da aba 8 sem dados | — | Sem endpoint/tabela; não há grade derivada; `PD-010` apenas documentado |
| PD-011 | Aberta | CF quebrada | — | Sem efeito na API (não implementada como regra) |
| PD-012 | **Decidida (21/12/2026) — opção A evoluível** | Status de tópico livre | `DesempenhoTopicoDto.statusTexto`, `statusSugestoes` | Texto livre validado (1..60 caracteres) + sugestões via datalist na UI; sem enum fechado no MVP (futuro enum configurável por usuário); sem aviso `PD-012` |
| PD-013 | Aberta | Alerta `<50%` inválido no Excel | `DesempenhoTopicoDto` | Não calcula alerta de rendimento baixo até decisão; não afirma aprovação/reprovação |
| PD-014 | Aberta | Semântica das revisões | `PUT /topicos/{id}/revisoes` (`data`) | `concluida` aceito; `data` preenchida → `422 OPERACAO_NAO_SUPORTADA_PENDENTE` (`PD-014`) |
| PD-015 | Aberta | Blocos vazios/`MATÉRIA 1`/`SELA` | Importação de disciplinas/tópicos | Apenas blocos nomeados 1–10 (77 tópicos) são importados; `SELA`/vazios não viram tópicos |
| PD-016 | Aberta | Lacuna/rótulos/resíduos no Controle de Horas | `SemanaHorasDto.dataInicio/dataFim/rotuloPeriodo/avisos` | Importa 67 semanas; datas nulas quando rótulo inválido; não importa linhas 73–200; aviso `PD-016` (`PENDENCIA`) |
| PD-017 | **Decidida (21/12/2026) — A + métrica complementar** | Semântica de `TOTAL QUE FALTAM` | `pendentesReaisPercentual`, `totalQueFaltamLegado`, `progressoMedio` | Indicador principal/ponderado `pendentesReaisPercentual = 102/147 = 0,693878` (69,39%, “Pendentes reais”); KPI legado rotulado `totalQueFaltamLegado = 0,569395` (56,94%, `1 − média simples`); ambos expostos; aviso `PD-017` (`DIVERGENCIA`/`INFO`) |
| PD-018 | **Decidida (21/12/2026) — opção C** | `D13 = 0` em Arquivologia | `pendentesImportado`, `pendentes`, `pendentesReais` | Preserva `0` importado em `pendentesImportado`; calcula `pendentes = 11` na leitura; soma importada de `D` permanece 91 e soma de pendentes calculados = 102; aviso `PD-018` (`DIVERGENCIA`/`ATENCAO`) |
| PD-019 | Aberta | DV não bloqueante | — | Sem efeito no contrato; validações propostas são explícitas |
| PD-020 | Aberta | Baixa evidência de materiais/análises | `MaterialEstudoDto`, `AnaliseMateriaDto` | Texto original preservado (inclui `\n`, espaço final, `concluido`); sem normalização silenciosa; sem `DELETE` em análises |
| PD-021 | Aberta | LP linha 74 sem quantidade | `ItemRaioXDto` | `quantidade = null`, `percentual = 0.13`, `percentualAcumulado = null`; aviso `PD-021` (`PENDENCIA`) |
| PD-022 | Aberta | Snapshot estático × dinâmico | escrita de itens do Raio X | Snapshots importados somente leitura; escrita → `422 OPERACAO_NAO_SUPORTADA_PENDENTE` (`PD-022`) |
| PD-023 | **Decidida (21/12/2026) — opção A** | Fórmula de pontos líquidos (`questoes > 0`) | `RegistroAulaDto.pontosLiquidos` | Manual opcional quando `questoes > 0`; `0` automático **apenas** quando `questoes = 0`; preserva os 18 pares históricos (`F > 0`); sem aviso `PD-023` |
| PD-024 | Aberta | Campos de horas e preenchimento parcial | `horasLiquidasSegundos`, `horasEstudadasSegundos`, `repoAulaSegundos` | Repo calculado quando aplicável (importado 5–52, `null` em 53–88); horas líquidas/estudadas opcionais sem cálculo; importação preserva ausência (`null`); aviso `PD-024` (`PENDENCIA`) |
| PD-025 | **Decidida (21/12/2026) — opções A+C** | 13 grafias de status no checklist | `statusTexto`, `statusSugestoes`, `contagemPorStatus`, filtro `status` | Preserva exatamente as 13 grafias (incl. `CPC 16`, sinalizado para revisão); texto exato e case-sensitive na contagem; novos/edições com texto livre ≤ 60 caracteres + datalist; `CPC 16` não é contado como concluído; sem aviso `PD-025` |
| PD-026 | Aberta | Alcance da observação “20 Questões” | `ChecklistRevisaoDto.observacao` | Apenas exibida; não gera metas/cálculos; aviso `PD-026` (`PENDENCIA`) |
| PD-027 | **Decidida (21/12/2026) — opção A** | Disciplinas/tópicos com grafias divergentes | `disciplinaId` (nullable), `disciplinaTexto`, `disciplinas_alias`, `aliases_pendentes` | Catálogo canônico de 10 disciplinas + tabela de aliases (`LP`, `NDA`, `NDC`, `NDP`, `NDPP`, `LE`, `EST`, `RLM`, `INF`, `CG`) por usuário; normalização só para comparação; grafias divergentes (ex.: `Redação Oficial`) → fila `aliases_pendentes` (`PENDENTE`/`CONFIRMADO`/`IGNORADO`), sem bloqueio; texto original preservado |
| PD-028 | **Decidida (21/12/2026) — opções B+C (SaaS multiusuário)** | Usuários/autenticação/multiusuário | Todos os endpoints; `/api/v1/auth/*` | `Authorization: Bearer` obrigatório em negócio; `usuario_id` vem da claim `sub`; Global Query Filter + RLS; registro de outro tenant → `404`; unicidades por usuário; login local + OTP, Google/Apple, refresh rotativo, logout (detalhes em `CONTRATOS-API-AUTH.md`) |
| PD-029 | **Decidida (21/12/2026) — opção A** | Offline/PWA/WebView | Frontend (sem alteração de contrato) | PWA instalável com shell/estáticos em cache, **sem escrita offline** no MVP; API sem modo offline e sem endpoint de sincronização; `TE-38` |
| PD-030 | **Decidida (21/12/2026) — opção A** | Importação/idempotência/baseline | `POST /importacoes/excel`, `confirmar`, `resumo` | Cache do Excel como baseline histórico + recálculo validado no domínio + alerta de divergência; hash SHA-256 único **por usuário** (`(usuario_id, hash_sha256)`); mesmo usuário + mesmo hash → `200 OK` com o job existente (sem duplicar); outro usuário pode importar; sem reimportação forçada nem `reprocessar` no MVP |

---

## 6. Endpoints e campos propostos (não evidenciados no Excel)

Os itens abaixo são **decisões de contrato** para atender às necessidades de um sistema transacional (`RN-CT-04`); não existem na planilha e não devem ser confundidos com regras de negócio confirmadas. Os marcados com decisão da Fase 0 já estão consolidados; os demais permanecem propostas sujeitas à validação na Fase 1:

| Item | Onde aparece | Observação |
|---|---|---|
| `dataRealizacao` em simulado | §3.8 | Campo opcional; planilha não possui data de simulado |
| `vigenciaInicio`/`vigenciaFim`/`descricao` em plano | §3.5 | Não existem no Excel; `descricao` recebe observações da imagem 1 |
| `ordem` automática de simulado/resultado/item | §3.8, §3.10, §3.14 | Servidor atribui sequência quando omitida |
| `DELETE` restrito a registros não importados | §3.6–§3.8, §3.10, §3.13 | Preservação de histórico; alternativamente pode ser removido do MVP |
| Regras de unicidade (`nome`, `sigla`, `alias`, `versão`, `ano + rótulo`, `data` de aula) por usuário | Vários | Necessárias para integridade; não há validação no Excel |
| Validações `certas + erradas ≤ total`, `certas + erradas + brancas ≤ total`, `lidos ≤ totalPdfs`, `horaFim > horaInicio`, sem sobreposição | Vários | Propostas; histórico importado não viola (verificado) e continua importável com alerta se violar |
| `ETag`/`If-Match`, `Idempotency-Key`, rate limit | §1.4, §1.9 | Controles de operação; não são regras de negócio |
| `avisos[]` e `fonte` no dashboard | §1.7, §3.15 | Requisito de transparência derivado de `CA-M10-01`/`CA-M10-02` |
| `POST /api/v1/estrategias-questoes/{id}/ativar` | §3.6 | Decisão do usuário sobre versão vigente — já decidida (`PD-008`, opção C) |
| `/api/v1/auth/*` (8 endpoints: `register`, `verify-email`, `resend-verification-code`, `login`, `external/google`, `external/apple`, `refresh`, `logout`) | `CONTRATOS-API-AUTH.md` | Autenticação SaaS/multi-tenant (`PD-028`, decidida em 21/12/2026); contrato canônico próprio |
| `/api/v1/disciplinas/aliases-pendentes` (+ `/{id}/confirmar`, `/{id}/ignorar`) | §3.3 | Fila de revisão de aliases (`PD-027`, decidida); itens `PENDENTE` gerados na importação para grafias fora do catálogo |
| `DELETE` de itens de checklist / exclusão de grupos vazios | §3.6, §3.14 | Operações de manutenção propostas |

---

## 7. Versionamento, evolução e contrato OpenAPI

1. **Fonte da verdade:** este documento define a intenção; a especificação OpenAPI 3.1 (Swagger UI em desenvolvimento) será gerada a partir dos endpoints ASP.NET Core e versionada no repositório. Divergência entre código e OpenAPI quebra o build de contrato. O namespace `/api/v1/auth/*` tem contrato canônico próprio em `CONTRATOS-API-AUTH.md`, referenciado a partir deste documento.
2. **Regras de compatibilidade em `v1`:** adicionar campos opcionais, novos valores em `avisos[].codigo` (`PD-xxx`) e novos endpoints são mudanças compatíveis; remover/renomear campos, alterar tipos, mudar semântica de cálculo ou de status HTTP exige `v2`.
3. **Enums e textos livres:** campos persistidos como texto com `CHECK` (`tipoAtividade`, `dificuldade`, `status` de importação, `tipo` de alerta, `status` de alias pendente) são enums fechados em `v1`; `statusTexto` de tópicos e checklists é texto livre validado (1..60 caracteres) com sugestões via datalist — `PD-012` e `PD-025` decididas em 21/12/2026; não há enum fechado no MVP, com evolução futura para enum configurável por usuário.
4. **Períodos de transição:** quando `v2` existir, `v1` permanece por pelo menos uma versão de frontend; depreciação comunica via cabeçalho `Deprecation`/`Sunset` (RFC 8594/9745) e changelog.
5. **Testes de contrato:** os testes de API da matriz `TE` validam códigos HTTP, formato `ProblemDetails`, nomes de campos, valores golden e presença de `avisos`; snapshots OpenAPI são comparados em CI (ver `PLANO-DE-TESTES-EQUIVALENCIA.md`).
6. **Fronteira de segurança:** o contrato não expõe detalhes internos (stack trace, SQL, nomes de tabela) em erros `5xx`; `traceId` permite correlação com logs. Uploads são limitados e nunca executados; nenhum endpoint retorna o arquivo Excel original. Senhas, códigos OTP e refresh tokens nunca aparecem em respostas ou logs (`CONTRATOS-API-AUTH.md` §2).

---

## 8. Checklist de aceite do contrato

- [ ] Todos os endpoints de `CASOS-DE-USO.md` §4 estão presentes com o mesmo caminho e método, incluindo `/api/v1/auth/*` (`CONTRATOS-API-AUTH.md`) e a fila de revisão de aliases.
- [ ] Todos os DTOs usam nomes em português `camelCase` e os tipos de §1.1 (segundos para duração, fração para percentual).
- [ ] Todos os erros usam `ProblemDetails` com `code`, `errors` (quando validação) e `traceId`; o catálogo de §1.6 cobre os códigos de `CONTRATOS-API-AUTH.md` e não emite `IMPORTACAO_HASH_DUPLICADO`.
- [ ] Listagens usam paginação `pagina`/`tamanhoPagina` com envelope padrão, exceto listas pequenas documentadas.
- [ ] Recursos dependentes de pendência aberta retornam `avisos[]` com `tipo = "PENDENCIA"` e não escolhem interpretação alternativa silenciosa; divergências conhecidas e já decididas (`PD-006`, `PD-007`, `PD-008`, `PD-009`, `PD-012`, `PD-017`, `PD-018`, `PD-023`, `PD-025`, `PD-027`, `PD-030`) aparecem apenas como `DIVERGENCIA`/`INFO`/`ATENCAO`, nunca `BLOQUEANTE`.
- [ ] Todos os endpoints de negócio exigem `Authorization: Bearer`, isolam os dados por `usuario_id` do token (outro tenant → `404`) e aplicam unicidades por usuário (`PD-028`).
- [ ] Cobertura completa: 17 UCs (`UC-01`..`UC-17`), módulos `M00`..`M10` e 38 testes de equivalência (`TE-01`..`TE-38`).
- [ ] Importação: `POST /importacoes/excel` devolve `202` (job novo) ou `200` (job existente do mesmo usuário e mesmo hash SHA-256), sem duplicar; política de `200` por hash descrita em §1.4 e §3.2.
- [ ] PDFs: `pendentesReaisPercentual` (69,39%) como indicador principal e `totalQueFaltamLegado` (56,94%) como KPI legado rotulado; `pendentesImportado = 91` preservado e `pendentes = 102` calculados (`PD-017`/`PD-018`).
- [ ] Exemplos de valores golden conferem com `ANALISE-COMPLETA-EXCEL.md` e `PLANO-DE-TESTES-EQUIVALENCIA.md` (17 simulados/120/63/57/52,5%/2; 67 semanas/1.633,45h; 12 PDFs/147/45/91/102/56,94% legado e 69,39% principal; 174 itens/6.350 questões; 84 aulas/355h/418/99/−245; 107 itens/43 status) e permanecem inalterados nesta etapa.
- [ ] Nenhum endpoint implementado nesta etapa (apenas documentação).
