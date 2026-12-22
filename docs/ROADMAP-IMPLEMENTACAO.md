# Roadmap de Implementação

**Sistema:** Alto Desempenho Concursos (`StudySystem`)  
**Data:** 21/12/2026 — Fase 0 concluída em 21/12/2026 (13 decisões)  
**Status:** planejamento documental — **Fase 0 entregou 13 decisõesdocumentais (21/12/2026); Fase 1 foca em M00 Auth SaaS + multi-tenant, portões de decisão e pipelines. Nenhum código ainda implementado.**  
**Fonte de verdade funcional:** `docs/PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx` (SHA-256 `9B04EFADB6C4049B21CAD2C91B28BAAF13430CE34B1D14127500B6D83598FDCD`), interpretada pelos demais documentos de `docs/`  
**Documentos relacionados:** `ANALISE-COMPLETA-EXCEL.md`, `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `CASOS-DE-USO.md`, `MODELAGEM-DDD.md`, `ARQUITETURA-TECNICA.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md`, `PENDENCIAS-E-DUVIDAS.md`

---

## 1. Objetivo, princípios e restrições

### 1.1 Objetivo

Transformar os 11 documentos de engenharia reversa em um plano de execução **incremental, verificável e rastreável** para o sistema web de estudo, entregando os 11 módulos funcionais (`M00`..`M10`), os 17 casos de uso (`UC-01`..`UC-17`), as 49 regras de negócio (`RN`) e os 38 cenários de equivalência (`TE-01`..`TE-38`) em fases que possam ser aceitas individualmente, sem “big bang” e sem perder a fidelidade aos dados históricos da planilha.

O roadmap é um **documento de planejamento**: as decisões de negócio em aberto continuam registradas em `PENDENCIAS-E-DUVIDAS.md` e não são tomadas aqui por antecipação. Onde este documento indica uma sequência técnica (por exemplo, qual módulo entra antes), trata-se de uma decisão de sequenciamento, não de uma regra de negócio nova.

### 1.2 Princípios de execução

1. **Decidir antes de codificar.** Nenhuma fase começa com pendência **Bloqueante** daquela fase aberta. As 12 pendências bloqueantes devem ser fechadas, preferencialmente, já na Fase 0; no mínimo, cada uma é decidida até o portão da fase indicada em §2.2.
2. **Equivalência como critério de aceite.** Cada fase só é concluída quando os `TE` da fase passam com os golden values de `PLANO-DE-TESTES-EQUIVALENCIA.md` e o hash do `.xlsx` original permanece inalterado.
3. **Fatia vertical por fase.** Cada fase entrega domínio + persistência + aplicação + API + telas + testes do seu escopo (não apenas camadas isoladas).
4. **Preservar o histórico; não “corrigir” a planilha em silêncio.** Divergências (`42h × 67h`, `H11 = 51%`, `D13 = 0`, `120 × 108` questões, `LP linha 74`, grafias de status, lacuna de ~31 semanas) são exibidas com aviso `PD-xxx`, nunca normalizadas sem decisão registrada.
5. **Simplicidade arquitetural.** Monólito modular com DDD tático + Clean Architecture, um único PostgreSQL, sem microserviços, sem broker, sem CQRS com banco separado no MVP (`ARQUITETURA-TECNICA.md`).
6. **Segurança e privacidade por padrão.** Validação no backend, upload restrito a `.xlsx` sem macros, CORS restrito, logs sem dados sensíveis, HTTPS em produção; autenticação e isolamento por usuário conforme `PD-028`.
7. **Design system antes das telas.** A primeira entrega de UI da Fase 1 cria `docs/DESIGN.md` (tokens, tipografia, espaçamento, componentes, layouts e acessibilidade). Nenhuma tela é criada antes desse contrato visual, e todas as telas das fases seguintes o seguem.
8. **Documentação viva.** Toda decisão que altere comportamento atualiza `PENDENCIAS-E-DUVIDAS.md`, `REGRAS-DE-NEGOCIO.md`, contrato, modelo e testes afetados no mesmo PR (procedimento em `PENDENCIAS-E-DUVIDAS.md` §5).
9. **Sem dados inventados.** Onde a planilha não tem evidência (abas 6–8, campos vazios, validações inexistentes), o sistema preserva `null`/texto original e não completa lacunas com suposições.
10. **PWA progressivo, sem escrita offline no MVP.** App shell e estáticos em cache; dados sensíveis sem cache offline; WebView/Capacitor apenas preparados, sem app nativo no MVP (`PD-029`).

### 1.3 Restrições e premissas

| Item | Definição |
|---|---|
| Stack alvo | C# / .NET 10 LTS, ASP.NET Core Web API, EF Core 10 + Npgsql, PostgreSQL 16+, Angular 22.x (Node `^22.22.3 \|\| ^24.15.0 \|\| ^26.0.0`, TypeScript `>=6.0.0 <6.1.0`), PWA com `@angular/service-worker`; preparação para WebView/Capacitor sem app nativo no MVP |
| Arquitetura | DDD tático + Clean Architecture; bounded contexts `Planejamento`, `ConteudoProgramatico`, `Acompanhamento`, `Avaliacao`, `MateriaisLeitura`, `Importacao`; `IdentidadeAcesso` condicionado a `PD-028` |
| Modelo de dados | 28 tabelas `snake_case` no schema `public`; PK `uuid`; durações em segundos; percentuais em fração decimal (`numeric`); enums via `varchar + CHECK`; concorrência otimista via `xmin` |
| API | REST `/api/v1`, ProblemDetails RFC 7807 (`code`, `errors`, `traceId`), `X-Correlation-Id`, `Idempotency-Key` na importação, paginação `pagina`/`tamanhoPagina`, DTOs em português `camelCase`, `avisos[]` para pendências |
| Volume histórico de referência | 1.785 registros de domínio + 1 job em `importacoes_excel` = 1.786 registros após a carga inicial (fora staging, alertas e `disciplinas_alias`) |
| Fonte de dados | O `.xlsx` é **somente leitura**; nenhum script, teste ou build pode gravar, mover, renomear ou alterar seus metadados |
| Fora do MVP | App nativo empacotado, escrita offline/sincronização, reimportação forçada do mesmo hash sem decisão, correção automática dos erros do Excel |
| Idioma | Interface, mensagens de erro e documentação em pt-BR |
| Equipe e ritmo (premissa) | Equipe enxuta (referência: 2 desenvolvedores full-stack + QA parcial), sprints de 2 semanas; tamanhos relativos `P`/`M`/`G` são indicativos e devem ser replanejados após a Fase 0 |

### 1.4 Legenda de status das fases

| Status | Significado |
|---|---|
| `NAO_INICIADA` | Nenhuma atividade executada (situação atual de todas as fases) |
| `EM_ANDAMENTO` | Fase iniciada com portão de entrada aprovado |
| `CONCLUIDA` | Critérios de aceite e portão de saída atendidos e registrados |
| `BLOQUEADA` | Portão de entrada ou decisão obrigatória pendente |

> **Situação atual (21/12/2026):** Fase 0 CONCLUIDA em 21/12/2026 (13 decisões aplicadas); Fase 1 EM_ANDAMENTA (M00 Auth SaaS/multi-tenant com portões liberados); fases 2–7 `NAO_INICIADA`. Fase 0 fechou `PD-006`/`PD-007`/`PD-008`/`PD-009`/`PD-012`/`PD-017`/`PD-018`/`PD-023`/`PD-025`/`PD-027`/`PD-028`/`PD-029`/`PD-030`; 17 pendências abertas permanecem para as fases indicadas.

---

## 2. Visão geral das fases

| Fase | Nome | Módulos | Foco principal | Decisões-gate | Cenários `TE` | Tamanho | Status |
|---|---|---|---|---|---|---|---|
| 0 | Decisões e baseline | — (transversal) | Fechar as 12 pendências bloqueantes, congelar golden values e baseline | `PD-006`, `PD-007`, `PD-008`, `PD-009`, `PD-012`, `PD-017`, `PD-018`, `PD-023`, `PD-025`, `PD-027`, `PD-028`, `PD-030` | Preparação dos golden G-01..G-10 | P | `NAO_INICIADA` |
| 1 | Fundação técnica, arquitetura e identidade | Transversal (M00..M10) | Solução, banco, CI/CD, observabilidade, segurança, shell Angular, `DESIGN.md`, PWA base, M00 Auth SaaS/multi-tenant (`PD-028`) | `PD-028` (SaaS multiusuário — decisões aplicadas), `PD-030` (idempotência por hash por usuário), `PD-029` (PWA sem escrita offline), `PD-006`..`PD-009`/`PD-012`/`PD-017`/`PD-018`/`PD-023`/`PD-025`/`PD-027` (decisões da Fase 0 liberando portões) | `TE-32`; smoke/E2E base + auth + isolamento multi-tenant (`TE-33`..`TE-38`) | M | `EM_ANDAMENTA` |
| 2 | Importação Excel + Raio X PF | `M01`, `M07` | Pipeline de importação (staging, prévia, alertas, confirmar/cancelar) e módulo Raio X PF | `PD-027`, `PD-030`; `PD-021`, `PD-022` | `TE-18`..`TE-23`, `TE-25`; parte de `TE-24` | G | `NAO_INICIADA` |
| 3 | Gerenciamento de tópicos + Controle de horas | `M02`, `M04` | Catálogo, desempenho, revisões 1ª–5ª; semanas, histórico e resumo de horas | `PD-012`..`PD-016`, `PD-007` | `TE-08`..`TE-14`; parte de `TE-11` | G | `NAO_INICIADA` |
| 4 | Simulados + Revisão de simulados | `M05`, `M06` | Simulados, resultados ponderados, níveis, gráficos; checklist de revisão | `PD-001`..`PD-005`, `PD-025`, `PD-026` | `TE-01`..`TE-05`, `TE-31` | M | `NAO_INICIADA` |
| 5 | Planejamento de estudos e estratégia | `M03` | Plano semanal, metas, grade, blocos de foco, publicação; estratégias versionadas | `PD-006`, `PD-008`..`PD-011`; completa `TE-11` | `TE-06`, `TE-07`; fecha `TE-11` | G | `NAO_INICIADA` |
| 6 | Materiais, PDFs, análise e diário de aulas | `M08`, `M09` | Progresso de PDFs, materiais, análise de matérias, diário de aulas; fecha a importação completa | `PD-017`..`PD-020`, `PD-023`, `PD-024` | `TE-15`..`TE-17`, `TE-26`..`TE-30`; fecha `TE-24` (1.785 registros) | G | `NAO_INICIADA` |
| 7 | Dashboard, PWA e preparação WebView (MVP) | `M10` | Dashboard consolidado, auditoria de PWA, acessibilidade, desempenho, E2E completo | `PD-029`; avisos das pendências ainda abertas | `TE-32`; E2E completo com auth e isolamento (`TE-33`..`TE-38`) | M | `NAO_INICIADA` |

### 2.1 Como a importação evolui entre as fases

O contrato `POST /api/v1/importacoes/excel` é único e cobre as 11 abas, mas a promoção para as tabelas de domínio depende das regras de cada módulo. Para evitar acoplamento prematuro e retrabalho, a importação é implementada em **duas camadas**:

1. **Pipeline completo na Fase 2 (`M01`):** leitura somente leitura do `.xlsx`, hash SHA-256, detecção de macros/corrupção/tamanho, staging de todas as abas, pré-visualização, **varredura de alertas de todas as pendências aplicáveis (`PD-001`..`PD-030`)** e máquina de estados (`AGUARDANDO_CONFIRMACAO` → `CONCLUIDA`/`CANCELADA`/`FALHOU`), com transação e idempotência.
2. **Handlers de promoção por módulo:** cada fase registra o handler das abas do seu módulo (Fase 2: aba 9 e catálogo canônico de disciplinas/aliases; Fase 3: abas 3 e 4; Fase 4: abas 1 e 11; Fase 5: aba 2; Fase 6: abas 5, 6, 7 e 10). A contagem acumulada de registros promovidos é verificada a cada fase; **`TE-24` só fecha com 1.785 registros de domínio na Fase 6**, e `CA-M01-01` tem sua verificação final nessa mesma fase. Os cenários `TE-22`, `TE-23` e `TE-25` (parte de importação) passam já na Fase 2.

Essa estratégia mantém o contrato estável e permite testar upload, staging, alertas e cancelamento antes de todos os módulos existirem, sem criar todas as 28 tabelas e regras de uma só vez.

### 2.2 Portões de decisão (pendências bloqueantes)

Os prazos abaixo reproduzem `PENDENCIAS-E-DUVIDAS.md` §2 e §3. **Recomendação de planejamento:** fechar as 12 decisões na Fase 0; se alguma não puder ser fechada de imediato, ela deve estar obrigatoriamente decidida antes do portão da fase indicada. `PD-028` e `PD-029` não nascem da planilha e são decisões de produto/arquitetura.

| Pendência | Tema | Prazo no catálogo | Impacto principal | Testes afetados |
|---|---|---|---|---|
| `PD-006` | Meta 6h/dia e 42h/semana × grade de 67h | Fase 0 / Fase 5 (M03), com impacto na Fase 3 (M04) e Fase 7 (M10) | `M03`, `M04`, `M10` | `TE-06`, `TE-11` |
| `PD-007` | Metas diárias 6h/8h (50h) × meta semanal 42h | Fase 0 / Fase 3 (M04) | `M04`, `M10` | `TE-11`..`TE-14` |
| `PD-008` | Estratégia 120 questões (10 disc.) × 108 questões (5 disc.) | Fase 0 / Fase 5 (M03) | `M03` | `TE-07` |
| `PD-009` | Blocos de foco: 3 matérias × 4 disciplinas listadas | Fase 0 / Fase 5 (M03) | `M03` | `TE-06` |
| `PD-012` | Status dos tópicos em `GERENCIAMENTO` sem domínio | Fase 3 (M02) | `M02` | `TE-08`, `TE-09` |
| `PD-017` | Semântica de `TOTAL QUE FALTAM` | Fase 0 / Fase 6 (M08), com impacto na Fase 7 (M10) | `M08`, `M10` | `TE-15`..`TE-17` |
| `PD-018` | `D13 = 0` constante (Arquivologia) | Fase 0 / Fase 6 (M08) | `M08`, `M10` | `TE-16` |
| `PD-023` | Fórmula de `Pontos Liquidos` para `F > 0` | Fase 6 (M09) | `M09`, `M10` | `TE-29` |
| `PD-025` | Taxonomia dos status livres de `Revisão Simulados` | Fase 4 (M06) | `M06` | `TE-31` |
| `PD-027` | Normalização de disciplinas/tópicos entre abas | Fase 0 (lista inicial de aliases) / Fase 2 (M01) | `M01` e todos os módulos | `TE-08`, `TE-22`, `TE-23` |
| `PD-028` | Usuários, autenticação e multiusuário | Fase 0 / Fase 1 (base do modelo e API) | Transversal | Testes de API/E2E (`TE-32`) |
| `PD-030` | Estratégia de importação e baseline cache × recálculo | Fase 0 / Fase 2 (M01) | `M01` | `TE-22`..`TE-25` |

**Pendências não bloqueantes que precisam de decisão até as fases indicadas:** `PD-001`..`PD-005` (Fase 4), `PD-010` (Fase 0 / Fase 5) e `PD-011` (Fase 5), `PD-013`..`PD-016` (Fase 3), `PD-019` (Fase 6) e `PD-020` (escopo preferencialmente na Fase 0 / Fase 6), `PD-021` e `PD-022` (Fase 2), `PD-024` e `PD-026` (Fases 6 e 4), `PD-029` (decisão de arquitetura na Fase 1, implementação na Fase 7).

### 2.3 Cadeia de dependências entre fases

```text
Fase 0 (decisões + baseline)
   └── Fase 1 (fundação + identidade + shell + DESIGN.md)
          └── Fase 2 (M01 importação + M07 Raio X + catálogo canônico)
                 ├── Fase 3 (M02 tópicos + M04 horas)
                 │      └── Fase 4 (M05 simulados + M06 checklist)  [independente de M03]
                 │      └── Fase 5 (M03 plano + estratégia) ── fecha TE-11 (meta snapshot)
                 ├── Fase 4 (M05+M06)
                 ├── Fase 5 (M03)
                 └── Fase 6 (M08+M09) ── fecha TE-24 (1.785 registros)
                           └── Fase 7 (M10 dashboard + PWA + E2E completo)
```

- A Fase 2 é pré-requisito de todas as fases de módulo porque fornece o pipeline de importação e o catálogo canônico.
- As Fases 3, 4 e 5 podem ser executadas em paralelo por squads diferentes **se** houver capacidade e ambientes de teste isolados; a ordem sugerida é 3 → 4 → 5 para reduzir risco de integração.
- A Fase 6 depende da Fase 2 (pipeline) e é independente das Fases 4 e 5 para seus próprios `TE`; fecha a contagem completa da importação.
- A Fase 7 depende de todas as anteriores para o dashboard completo; o shell PWA já terá base desde a Fase 1.

---

## 3. Fase 0 — Decisões e baseline (sem código de produção)

### 3.1 Objetivo

Eliminar a incerteza que hoje bloqueia o código: registrar decisões para as 12 pendências bloqueantes, congelar o baseline de equivalência e deixar o backlog pronto para a Fase 1.

### 3.2 Atividades e escopo

1. **Sessões de decisão com o usuário/produto** para as 12 pendências bloqueantes, usando as opções e recomendações técnicas não vinculantes de `PENDENCIAS-E-DUVIDAS.md`. Para cada uma: registrar opção escolhida, data, responsável e impacto.
2. **Atualização dos documentos impactados** (`REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `CASOS-DE-USO.md`, `MODELAGEM-DDD.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md`, `ROADMAP-IMPLEMENTACAO.md`) e dos testes/golden afetados, conforme `PENDENCIAS-E-DUVIDAS.md` §5.
3. **Congelamento do baseline:** materializar os golden values `G-01`..`G-10` em `fixtures/golden/*.json`, com script de conferência contra o `.xlsx` (somente leitura) e registro do hash SHA-256 e do tamanho `467685` bytes.
4. **Catálogo inicial de aliases de disciplinas** (`PD-027`), se a decisão for por catálogo canônico: lista mínima aprovada (ex.: `Lingua portuguesa`, `Estatítisca`, `RACIOCÍNIO LÓGICO`, `Contabilidade `), com regra de normalização explícita (espaços, acentos, maiúsculas) e sem reescrever os textos originais.
5. **Decisões arquiteturais iniciais (ADRs):**
   - biblioteca .NET de leitura de `.xlsx` (suporte a valores em cache, fórmulas, rejeição de macros, licença compatível);
   - opção de identidade de `PD-028` (single-user, login local ou OIDC) e modelo de propriedade dos dados;
   - política de baseline de `PD-030` (cache como fonte histórica + recálculo validado no domínio, com alerta de divergência);
   - escopo de `PD-029` para a Fase 1/PWA (sem escrita offline no MVP; preparação WebView/Capacitor).
6. **Preparação do repositório de trabalho:** definir branching (trunk-based com PRs curtos), convenção de commits, estratégia de migrations, ambientes (dev/homologação/produção), gestão de segredos e calendário de revisões.
7. **Fatiamento do backlog:** épicos e histórias por fase, com vínculo explícito a `Mxx`, `UC-xx`, `RN-xx`, `TE-xx` e `PD-xxx`, e definição de pronto por fase (§9).
8. **Confirmação de versões:** revalidar na data de início as versões estáveis de .NET 10 LTS, Angular 22.x, PostgreSQL 16+ e das bibliotecas de apoio; registrar em arquivo central de dependências na Fase 1.

### 3.3 Entregáveis

- PENDENCIAS atualizadas com o registro das 12 decisões na seção “Histórico de decisões” e status correspondente (`Decidida` ou `Aberta` com prazo confirmado).
- Documentos e golden values revisados de forma coerente (um PR documental por decisão ou por bloco de decisões).
- ADRs iniciais aprovadas (leitura `.xlsx`, identidade, baseline, offline/PWA).
- Backlog inicial rastreado e calendário de fases acordado.
- Script de verificação do hash do `.xlsx` e dos golden values executável localmente.

### 3.4 Critérios de aceite e portão de saída

- [ ] As 12 pendências bloqueantes têm decisão registrada (ou, no mínimo, as da Fase 1 e Fase 2: `PD-028`, `PD-030`, `PD-027`, `PD-021`, `PD-022` — as demais podem ter prazo confirmado, mas recomenda-se fechar todas).
- [ ] Nenhum `PD` bloqueante permanece com impacto desconhecido nos documentos.
- [ ] Golden `G-01`..`G-10` conferem com o `.xlsx`; hash `9B04EFADB6C4049B21CAD2C91B28BAAF13430CE34B1D14127500B6D83598FDCD` e tamanho `467685` bytes revalidados.
- [ ] ADRs iniciais aprovadas e registro de decisão criado em `PENDENCIAS-E-DUVIDAS.md` §6.
- [ ] Nenhum arquivo em `src/`, `apps/` ou migration criado antes do aceite deste portão.

### 3.5 Riscos específicos da Fase 0

| Risco | Impacto | Mitigação |
|---|---|---|
| Decisões de negócio atrasarem | Todas as fases param | Priorizar as 5 decisões da Fase 1/2; usar as recomendações técnicas como ponto de partida e registrar explicitamente a escolha |
| Decisão tomada sem atualizar os documentos | Divergência entre contrato e implementação | PR documental obrigatório e checklist de impacto de `PENDENCIAS` §4 |
| Escopo do MVP crescer com novas ideias | Atraso e retrabalho | Registrar novas ideias como `PD` ou backlog pós-MVP; não alterar o baseline sem decisão formal |
| Alteração acidental do `.xlsx` | Perda do baseline | Arquivo somente leitura; verificação de hash no CI desde o primeiro commit |

---

## 4. Fase 1 — Fundação técnica, arquitetura e identidade

### 4.1 Objetivo

Criar o **walking skeleton** do sistema: backend e frontend executando localmente e em CI, com PostgreSQL, migrações, tratamento de erros, observabilidade, segurança base, shell responsivo e design system — sem regras de negócio dos módulos funcionais.

### 4.2 Escopo backend

- Solução `StudySystem.sln` com projetos `StudySystem.Domain`, `StudySystem.Application`, `StudySystem.Infrastructure`, `StudySystem.API` e `StudySystem.Tests` (estrutura de `ARQUITETURA-TECNICA.md` §3), `.NET 10 LTS`, `Directory.Packages.props` com versões centralizadas.
- PostgreSQL 16+ via `docker-compose` para desenvolvimento e CI; EF Core 10 + Npgsql; `DbContext` base; convenções de mapeamento (snake_case, schema `public`, PK `uuid`, `xmin` como token de concorrência); primeira migration apenas com tabelas de infraestrutura/identidade (se exigidas por `PD-028`).
- Pipeline de requisição: `X-Correlation-Id` ↔ `traceId`, logging estruturado, ProblemDetails RFC 7807 com `code`, `errors`, `traceId`, catálogo de códigos de erro de `CONTRATOS-API.md` §1.6, paginação/ordenação padrão, envelope de `avisos[]`, `ETag`/`If-Match` (infraestrutura), `Idempotency-Key` (middleware/base), CORS restrito, limites de upload, health checks `/health/live` e `/health/ready`.
- Documentação OpenAPI 3.1 gerada e versionada; endpoint de referência (ex.: health) coberto por teste de contrato.
- `IUsuarioAtual` e pipeline de autorização conforme `PD-028`:
  - opção single-user (A): proteção de acesso conforme decisão registrada (ex.: acesso restrito/rede confiável) e abstração de identidade para evolução futura;
  - opções multiusuário (B/C): identidade, login/claims, políticas `Estudante` e `Importador/Administrador`, estratégia de `usuario_id`/tenant definida na Fase 0.
- Scripts de banco, backup/restauração documentados e execução de migrações em CI.

### 4.3 Escopo frontend

- Aplicação Angular 22.x em `apps/study-system-web/` (standalone components, signals, lazy loading, roteamento, `HttpClient` com interceptors de correlação/erro, ambientes por configuração).
- **`docs/DESIGN.md`** (contrato visual) criado antes de qualquer tela: tokens de cor, tipografia, espaçamento, grid, componentes base (botões, inputs, tabelas, cards, alertas/badges de `PD`, estados vazios), acessibilidade (WCAG 2.1 AA) e comportamento responsivo (375 px, 768 px, 1280 px). A biblioteca de componentes (Angular Material/CDK ou equivalente) é decidida aqui e registrada em ADR.
- Shell da aplicação: layout com navegação prevista (Dashboard, Planejamento, Estudos, Avaliação, Materiais, Conteúdo, Importação), menu lateral colapsável em telas pequenas, página de estado vazio/erro/404, componente reutilizável de aviso de pendência (`PD-xxx`), serviço de notificações e serviço de acesso à API.
- Base de PWA: `manifest.webmanifest`, ícones, service worker para app shell/estáticos (sem cache de respostas de dados), estratégia de atualização; preparação para WebView/Capacitor (URL base configurável, allowlist de navegação, sem plugins sensíveis), sem empacotamento nativo.
- Testes de componente/serviço com TestBed e smoke E2E com Playwright (aplicação abre, navega, health check responde).

### 4.4 Escopo de qualidade, CI/CD e operação

- Pipeline de CI: restore/build com warnings como erro, testes unitários backend e frontend, verificação de migrations, build de produção Angular, verificação do hash do `.xlsx` e dos golden values, publicação do OpenAPI.
- Ambientes separados (dev/homologação/produção), configuração por variáveis de ambiente, segredos fora do repositório, Docker para API e banco, frontend estático servido por servidor web/CDN.
- Observabilidade mínima: logs estruturados, correlation id ponta a ponta, health checks, documentação de operação (README).
- Repositório de fixtures de teste (`fixtures/golden`, `fixtures/xlsx` somente leitura) e builders iniciais quando aplicável.

### 4.5 Regras, entidades, endpoints, telas e testes

| Item | Conteúdo da Fase 1 |
|---|---|
| Regras de negócio | Nenhuma `RN` de negócio; `RN-CT-04` no que se refere a validações propostas e tratamento de erros |
| Entidades/tabelas | Apenas infraestrutura/identidade (condicionada a `PD-028`); nenhuma tabela de domínio dos módulos |
| Endpoints | `/health/live`, `/health/ready`; endpoints de autenticação/sessão somente se a opção de `PD-028` exigir (formalizados no contrato na Fase 0); nenhum endpoint de negócio |
| Telas | Shell/navegação, página inicial neutra; `S02` Dashboard apenas como rota placeholder; nenhuma tela funcional |
| Testes | Infraestrutura de `TE-32` (ProblemDetails, `traceId`, 500 sem stack trace, CORS, health, contrato OpenAPI, 401/403 quando auth ativa); script de baseline; smoke E2E |
| Pendências | `PD-028` decidida; `PD-029` com decisão de arquitetura registrada |

### 4.6 Entregáveis

- Solução backend e app Angular executando com `docker-compose` e README reproduzível.
- Pipeline de CI verde com build, testes, hash check e OpenAPI.
- `docs/DESIGN.md` aprovado (contrato visual) e ADRs de fundação registradas.
- Shell Angular responsivo e acessível, com base PWA instalável.
- Mecanismo de identidade/proteção conforme `PD-028`.

### 4.7 Critérios de aceite e portão de saída

- [ ] `dotnet build` sem warnings e `ng build` de produção sem erros; CI executa build, testes e verificação de hash.
- [ ] `/health/live` e `/health/ready` respondem e o `ready` verifica conectividade com PostgreSQL.
- [ ] Erros seguem ProblemDetails com `code`, `errors` e `traceId`; `X-Correlation-Id` é propagado e aparece nos logs.
- [ ] Migration aplicada em banco limpo e reversível; nenhum `EnsureCreated` ou alteração manual de schema.
- [ ] `docs/DESIGN.md` cobre tokens, tipografia, espaçamento, componentes, acessibilidade e breakpoints; shell navega por teclado e atende contraste AA na base.
- [ ] Base PWA instalável em build de produção (manifest e service worker ativos), sem cache de dados.
- [ ] Autenticação/proteção implementada conforme a decisão de `PD-028`; com auth ativa, endpoints de negócio futuros já herdam a política.
- [ ] Smoke E2E verde e hash do `.xlsx` inalterado.

### 4.8 Riscos específicos da Fase 1

| Risco | Impacto | Mitigação |
|---|---|---|
| Over-engineering (abstrações genéricas demais) | Atraso e complexidade | Implementar apenas o necessário para a Fase 2; evitar repositório genérico, CQRS pesado e camadas cerimoniais |
| Escolha de biblioteca `.xlsx` inadequada | Retrabalho na importação | Spike curto na Fase 1 com a opção escolhida, lendo cache e fórmulas do arquivo real sem alterá-lo |
| Escopo de autenticação maior que o necessário | Atraso na Fase 2 | Decidir `PD-028` na Fase 0; para single-user, manter a abstração mínima |
| Design system incompleto | Retrabalho visual nas fases seguintes | Revisar `DESIGN.md` com um caso de tela real (Raio X PF da Fase 2) antes de congelar tokens |

---
## 5. Fase 2 — Importação Excel (`M01`) + Raio X PF (`M07`)

### 5.1 Objetivo

Entregar a primeira fatia vertical completa: importar o arquivo original com segurança (upload → staging → pré-visualização → alertas → confirmação/cancelamento) e disponibilizar o módulo **Raio X PF** (snapshot importado, distribuição por disciplina, percentuais e revisões), junto com o catálogo canônico inicial de disciplinas e aliases.

### 5.2 Decisões-gate

- **Bloqueantes:** `PD-030` (política de importação, idempotência e baseline cache × recálculo) e `PD-027` (catálogo canônico e aliases).
- **Não bloqueantes, mas necessárias nesta fase:** `PD-021` (linha 74 de LP e revisões mistas) e `PD-022` (Raio X como snapshot histórico ou previsão).

### 5.3 Escopo backend

**`M01` — Importação e administração de dados (`UC-01`, `RN-CT-01`..`RN-CT-04`)**

- Contexto `Importacao`: agregados `ImportacaoExcel` (raiz), `AlertaImportacao`, `RegistroStaging`; máquina de estados `AGUARDANDO_CONFIRMACAO` → `CONCLUIDA` | `CANCELADA` | `FALHOU`; `reprocessar` opcional conforme `PD-030`.
- Tabelas: `importacoes_excel` (hash, tamanho, nome, status, resumo `jsonb`, erro, datas), `importacoes_staging` (`aba`, `linha`, `coluna`, `valor`, `formula`), `importacoes_alertas` (`aba`, `celula`, `codigo`, `tipo`, `severidade`, `mensagem`, `regra_relacionada`, `pendencia_relacionada`).
- Leitura do `.xlsx` em stream somente leitura, sem executar fórmulas ou macros: validação de assinatura ZIP, rejeição de `xl/vbaProject.bin` (`422 ARQUIVO_COM_MACRO`), corrupção (`422 ARQUIVO_CORROMPIDO`), tipo inválido (`415 TIPO_DE_MIDIA_NAO_SUPORTADO`), limite de tamanho (`413 ARQUIVO_MUITO_GRANDE`, 10 MB), hash SHA-256 e detecção de duplicidade (`409 IMPORTACAO_HASH_DUPLICADO`, conforme `PD-030`).
- Leitura dos **valores em cache** das fórmulas como baseline histórico e registro da fórmula original no staging; nunca gravar no arquivo; nenhum binário do `.xlsx` é retornado pela API.
- Staging de todas as 11 abas (11 abas, 2.862 fórmulas inventariadas, 1.762 na aba 1, 525 na aba 3, 550 na aba 4, 24 na aba 5, 1 na aba 2), com limites contra zip bomb e planilhas malformadas.
- Varredura de alertas de todas as pendências aplicáveis (`PD-001`..`PD-030`): cada alerta com `aba`, `celula` (quando aplicável), `codigo` estável, `tipo` (`DEFEITO`/`DIVERGENCIA`/`PENDENCIA`/`RESIDUO`/`VALIDACAO`), `severidade` (`INFO`/`ATENCAO`/`BLOQUEANTE`), `mensagem`, `regraRelacionada` e `pendenciaRelacionada`.
- Confirmação em **transação única** com `Idempotency-Key`; rollback total em falha com status `FALHOU` e erro sanitizado; cancelamento antes da confirmação (`CANCELADA`) sem dados de domínio; registros importados protegidos contra exclusão (`409 REGRA_NEGOCIO_VIOLADA`).
- **Catálogo canônico inicial:** o handler da confirmação cria `disciplinas` (10 registros) e `disciplinas_alias` com os aliases aprovados em `PD-027` **dentro da mesma transação** (não em migration/seed fora dela, preservando o rollback total de `TE-24`); a importação usa esse catálogo para **sugerir vínculo** na pré-visualização, sem reescrever os textos originais. O CRUD completo de disciplinas/aliases é entregue na Fase 3 (`M02`).
- **Handler de promoção da aba 9** (Raio X) registrado no pipeline; os demais handlers entram nas fases seguintes (§2.1).

**`M07` — Conteúdo programático e Raio X PF (`UC-12`, `RN-RX-01`..`RN-RX-04`)**

- Tabelas: `snapshots_raio_x`, `itens_raio_x`; agregado `SnapshotRaioX` (raiz) com `ItemRaioX`; origem `"RAIO X PF"`; snapshot importado com `dataReferencia = null`.
- Regras: estrutura em 10 blocos/disciplinas; percentual por item `ROUND_HALF_UP(quantidade / total da disciplina, 2)`; percentual acumulado pela soma de quantidades brutas (não dos percentuais arredondados); `totalQuestoes = 6.350`; `quantidadeItens = 174` (173 com quantidade + linha 74 de LP sem quantidade); item 74 preservado com `quantidade = null`, `percentual = 0,13`, `percentualAcumulado = null` e aviso `PD-021`; `E61 = 'Data mining 30/05'` preservado em `revisaoTexto` (nunca convertido em data); 20 datas reais em `revisaoData`; nenhuma data inventada.
- Snapshot importado é **somente leitura** para itens: `POST/PUT/DELETE` de itens → `422 OPERACAO_NAO_SUPORTADA_PENDENTE` citando `PD-022`; metadados (`nome`, `descricao`, `origem`, `dataReferencia`) editáveis; criação de snapshot vazio (`POST /snapshots`) permitida.
- Serviço de domínio de cálculo de percentuais preparado para o modo dinâmico, caso `PD-022` o permita (a decisão define se a escrita de itens será liberada e em que fase).

### 5.4 Escopo frontend

| Tela | Conteúdo | Requisitos |
|---|---|---|
| `S01 Importar planilha` | Upload `.xlsx` (drag-and-drop e seletor), resumo da importação, pré-visualização por aba, lista de alertas agrupada por severidade e `PD`, ações `Confirmar` e `Cancelar` | Estados de upload/processamento/erro; mensagens de erro do contrato; confirmação explícita antes de promover; bloqueio de dupla submissão |
| `S14 Histórico de importações` | Lista de importações (data, arquivo, hash, status, contagens), acesso ao detalhe/alertas | Paginação, estado vazio, badges de status |
| `S10 Raio X PF` | Cabeçalho do snapshot, total de questões (6.350), 10 disciplinas com totais, tabela/lista de itens com quantidade, percentual, acumulado e revisão, destaque para a linha 74 de LP e para `revisaoTexto` | Tabelas responsivas com colunas prioritárias; filtro por disciplina; avisos `PD-021`/`PD-022`; acessibilidade AA e navegação por teclado |

### 5.5 Regras, entidades, endpoints, telas e testes

| Item | Conteúdo da Fase 2 |
|---|---|
| Regras | `RN-CT-01`, `RN-CT-02`, `RN-CT-03`, `RN-CT-04`; `RN-RX-01`, `RN-RX-02`, `RN-RX-03`, `RN-RX-04` |
| Casos de uso | `UC-01`, `UC-12` |
| Tabelas | `importacoes_excel`, `importacoes_staging`, `importacoes_alertas`, `snapshots_raio_x`, `itens_raio_x`, `disciplinas`, `disciplinas_alias` |
| Endpoints | `POST /api/v1/importacoes/excel`; `GET /api/v1/importacoes`; `GET /api/v1/importacoes/{id}`; `GET /api/v1/importacoes/{id}/alertas`; `GET /api/v1/importacoes/{id}/pre-visualizacao`; `POST /api/v1/importacoes/{id}/confirmar`; `POST /api/v1/importacoes/{id}/cancelar`; `POST /api/v1/importacoes/{id}/reprocessar` (opcional, conforme `PD-030`); `GET/POST /api/v1/raio-x-pf/snapshots`; `GET/PUT /api/v1/raio-x-pf/snapshots/{id}`; `GET /api/v1/raio-x-pf/snapshots/{id}/resumo`; `POST/PUT/DELETE /api/v1/raio-x-pf/snapshots/{id}/itens[...]` (bloqueados por `PD-022`) |
| Telas | `S01`, `S14`, `S10` |
| Testes | `TE-18`, `TE-19`, `TE-20`, `TE-21`, `TE-22`, `TE-23`, `TE-25` (parte de importação); **parcial** de `TE-24` (job de importação + Raio X + catálogo canônico); smoke E2E de upload e visualização do Raio X |
| Pendências | `PD-027`, `PD-030` (bloqueantes); `PD-021`, `PD-022`; avisos de `PD-002`..`PD-018`, `PD-020`, `PD-023`..`PD-026`, `PD-030` no relatório de alertas |

### 5.6 Entregáveis

- Pipeline de importação funcional (upload, staging, prévia, alertas, confirmar, cancelar) e tela de importação/histórico.
- Módulo Raio X PF completo (API + telas + testes) com snapshot importado equivalente à aba 9.
- Catálogo canônico inicial de disciplinas e aliases (dados + consulta), sem CRUD completo.
- Relatório de alertas cobrindo todas as pendências aplicáveis, com `aba`/`celula` e severidade.
- Fixtures de importação e testes de equivalência `TE-18`..`TE-23` e `TE-25` (parte) verdes.

### 5.7 Critérios de aceite e portão de saída

- [ ] Upload do `.xlsx` original retorna hash `9B04EFADB6C4049B21CAD2C91B28BAAF13430CE34B1D14127500B6D83598FDCD`, 11 abas e 2.862 fórmulas; arquivo original inalterado.
- [ ] `.xls`/`.csv`/renomeado → `415`; macro → `422 ARQUIVO_COM_MACRO`; corrompido → `422 ARQUIVO_CORROMPIDO`; > 10 MB → `413 ARQUIVO_MUITO_GRANDE`; hash duplicado → `409` conforme `PD-030`.
- [ ] Antes de confirmar não existe linha em nenhuma tabela de domínio; após confirmar existem 1 job `CONCLUIDA`, 1 snapshot, 10 disciplinas, 174 itens do Raio X e os aliases aprovados; rollback total em falha simulada.
- [ ] `GET /raio-x-pf/snapshots/{id}` retorna 174 itens, `totalQuestoes = 6.350`, contagens por disciplina `11, 21, 20, 22, 14, 23, 12, 15, 31, 5` e somas `187, 261, 855, 1.970, 183, 333, 793, 544, 806, 418`.
- [ ] Percentuais e acumulados conferem com o Excel em 173/173 itens (half-up); linha 74 de LP preservada com aviso; `E61` em `revisaoTexto`; 20 datas reais preservadas.
- [ ] Escrita em itens do snapshot importado retorna `422 OPERACAO_NAO_SUPORTADA_PENDENTE`; metadados editáveis.
- [ ] Pré-visualização não altera status; alertas trazem `aba`, `celula`, `codigo`, `tipo`, `severidade`, `mensagem`, `regraRelacionada`/`pendenciaRelacionada`; `PD-006`, `PD-008`, `PD-017` marcados como `BLOQUEANTE`.
- [ ] Telas `S01`, `S14` e `S10` responsivas (375/768/1280 px), acessíveis (AA) e com estados vazios/erro/carregando.
- [ ] Contrato OpenAPI atualizado; `TE-18`..`TE-23` e `TE-25` (parte) verdes no CI; nenhum `PD` bloqueante da fase aberto.

### 5.8 Riscos específicos da Fase 2

| Risco | Impacto | Mitigação |
|---|---|---|
| Divergência entre cache e recálculo ao ler o `.xlsx` | Golden incorreto | Baseline em cache (`PD-030`), sem reabrir/salvar o arquivo; testes comparam cache e recálculo do domínio e alertam divergência |
| Leitura de fórmulas/macros ou zip bomb | Segurança | Biblioteca sem execução de macros, validação de assinatura e tamanho, limites de expansão, arquivo tratado como stream somente leitura |
| Promoção parcial em caso de erro | Dados inconsistentes | Transação única, rollback testado (`TE-24`), `Idempotency-Key`, status `FALHOU` |
| Volume de staging/alertas | Desempenho | Processamento em streaming, staging por aba, retenção configurável; 2.862 fórmulas e ~11 mil células preenchidas são volume modesto |
| Pseudônimos de disciplinas nas sugestões | Vínculo errado | Sugestão é apenas sugestão; texto original preservado; vínculo só é persistido quando confirmado e conforme `PD-027` |
| Gráficos/tabelas extensos no frontend | UX em telas pequenas | Colunas prioritárias, rolagem horizontal controlada, filtro por disciplina e paginação/expansão |

---

## 6. Fase 3 — Gerenciamento de tópicos (`M02`) + Controle de horas (`M04`)

### 6.1 Objetivo

Disponibilizar o catálogo de disciplinas/tópicos com desempenho e revisões 1ª–5ª (`M02`) e o acompanhamento semanal de horas com histórico, totais e alerta de 90% (`M04`).

### 6.2 Decisões-gate

- **Bloqueante:** `PD-012` (taxonomia de status dos tópicos).
- **Não bloqueantes necessárias nesta fase:** `PD-013` (alerta `<50%`), `PD-014` (semântica das revisões), `PD-015` (blocos vazios/`MATÉRIA 1`/`SELA`), `PD-016` (lacuna, rótulos e resíduos), `PD-007` (metas diárias divergentes; decidida até a Fase 3). `PD-006` impacta `M04` e deve estar decidida na Fase 0.

### 6.3 Escopo backend

**`M02` — Catálogo e Gerenciamento de tópicos (`UC-02`, `UC-03`, `UC-04`, `RN-GE-01`..`RN-GE-06`, `RN-PE-04`)**

- Agregados `Disciplina`, `TopicoProgramatico` (com `DesempenhoTopico`) e `TopicoRevisao`; tabelas `topicos_programaticos`, `desempenhos_topico`, `topicos_revisoes` (além de `disciplinas`/`disciplinas_alias` criadas na Fase 2).
- CRUD completo de disciplinas e aliases (`GET/POST/PUT/DELETE /api/v1/disciplinas`, `GET/POST/DELETE /api/v1/disciplinas/{id}/aliases`), com inativação lógica e unicidade normalizada.
- Tópicos (`GET/POST/PUT/DELETE /api/v1/topicos`, `GET /api/v1/disciplinas/{disciplinaId}/topicos`), desempenho (`PUT /api/v1/topicos/{id}/desempenho`) e revisões (`PUT /api/v1/topicos/{id}/revisoes`).
- Regras: `brancas` é entrada independente (não derivada de `total − certas − erradas`); `rendimento = certas / total` (`null` quando `total = 0`); totais do bloco ponderados (`Σ certas / Σ total`); `statusTexto` é texto livre ≤ 100 sem enum enquanto `PD-012` não decidido; alerta `< 50%` **não** é calculado (`PD-013`, CF inválida `se+$H$4<50%`); revisões 1..5 persistidas e marcáveis, `data` preenchida → `422 OPERACAO_NAO_SUPORTADA_PENDENTE` (`PD-014`).
- Importação da aba 3 (handler registrado no pipeline): 10 disciplinas nomeadas, **77 tópicos**, **77 desempenhos** (zerados) e **385 posições de revisão** (77 × 5, não concluídas); blocos 11–21 ignorados (11–17 vazios, 18–20 `MATÉRIA 1` vazios, 21 `MATÉRIA 1` com `SELA` em `B457`); alertas `PD-012`, `PD-013`, `PD-014`, `PD-015`; `Disciplina.ordemEstrategia` preservada de `Q3:S13` (LP, NDA, NDC, NDP, NDPP, LE, EST, RLM, INF, CG), sem confundir com `ordemGlobal` das estratégias.

**`M04` — Controle de horas (`UC-06`, `RN-CH-01`..`RN-CH-05`)**

- Agregado `RegistroHorasSemanal` (com 7 dias); tabelas `registros_horas_semanal`, `registros_horas_dia`.
- Endpoints: `GET/POST /api/v1/controle-horas/semanas`, `GET/PUT/DELETE /api/v1/controle-horas/semanas/{id}`, `GET /api/v1/controle-horas/resumo`.
- Regras: `dias` exige exatamente os 7 dias (1..7) sem duplicatas; `horasCumpridasSegundos = Σ dias`; `percentual = horas / metaSegundos` (`null` se `metaSegundos = 0`); `alertaMeta = percentual < 0,90` (estrito; `0,90` não alerta; `> 1` permitido); `metaSegundos` é snapshot e, quando omitido, copiado do plano ativo (`422` sem plano ativo); `metaSegundos` explícito é aceito no comando.
- Integração com `M03`: a cópia da meta do plano ativo é feita por uma porta de aplicação (`IPlanoAtivoMetaReader`). Na Fase 3, enquanto `M03` não existe, a implementação retorna “sem plano ativo” (criação sem `metaSegundos` → `422`) e o snapshot explícito é usado nos testes; em `TE-11`, os casos 3–7 e o ramo “sem plano ativo → `422`” do caso 1 passam nesta fase; o ramo de cópia a partir do plano ativo (caso 1) e o caso 2 são habilitados na Fase 5, quando `M03` publica planos.
- Importação da aba 4 (handler registrado): **67 semanas** (linhas 5–71; 2023 = 16, 2024 = 25, 2025 = 26) e **469 dias**; `metaSegundos = 151.200` (42h) em todas; totais `1.095.840 s` (2023), `1.286.748 s` (2024), `3.497.832 s` (2025) e `5.880.420 s` (geral); `52` semanas abaixo de 90%, `15` com `≥ 90%`, `13` acima de 100%; máximo linha 65 (`186.000 s`, `1,23015873`), mínimo linha 16 (`10.800 s`, `0,07142857`), última linha 71 (`21/07 - 27/07`, `0,904762`); rótulos inválidos (linhas 15, 25, 27, 28, 32, 46) → `dataInicio`/`dataFim = null`; lacuna entre linhas 45 e 46 preservada sem semanas sintéticas; `H71 = 'PROVA FINAL'` e linhas 72–200 ignorados; alerta `PD-016`. O snapshot de 42h não replica as metas diárias 6h/8h da linha 2 (`PD-007`), apenas exibe aviso.

### 6.4 Escopo frontend

| Tela | Conteúdo | Requisitos |
|---|---|---|
| `S03 Gerenciamento de tópicos` | Disciplinas com 10 blocos e 77 tópicos, busca/filtro, edição de tópico, painel de desempenho (total, certas, erradas, brancas, rendimento), 5 marcas de revisão, status livre | Cabeçalho de bloco com totais ponderados; rendimento “Sem dados” quando total = 0; sem alerta automático `<50%`; avisos `PD-012`/`PD-013`/`PD-014`/`PD-015`; formulário acessível |
| `S06 Controle de horas` | Semanas com 7 dias, meta, horas cumpridas, percentual e alerta; resumo com total, média, semanas <90% / >100%, por ano; destaque para a lacuna e rótulos inválidos | Semana com `%` > 100 exibida corretamente; alerta apenas `< 90%`; metas divergentes (6/8h × 42h) com aviso; responsivo e acessível |

### 6.5 Regras, entidades, endpoints, telas e testes

| Item | Conteúdo da Fase 3 |
|---|---|
| Regras | `RN-GE-01`..`RN-GE-06`, `RN-PE-04`; `RN-CH-01`..`RN-CH-05`; `RN-CT-02`, `RN-CT-04` |
| Casos de uso | `UC-02`, `UC-03`, `UC-04`, `UC-06` |
| Tabelas | `topicos_programaticos`, `desempenhos_topico`, `topicos_revisoes`, `registros_horas_semanal`, `registros_horas_dia` (além de `disciplinas`/`disciplinas_alias`) |
| Endpoints | `/api/v1/disciplinas` (+ `/{id}`, `/{id}/aliases`); `/api/v1/topicos` (+ `/{id}`, `/{id}/desempenho`, `/{id}/revisoes`); `GET /api/v1/disciplinas/{disciplinaId}/topicos`; `/api/v1/controle-horas/semanas` (+ `/{id}`); `GET /api/v1/controle-horas/resumo` |
| Telas | `S03`, `S06` |
| Testes | `TE-08`, `TE-09`, `TE-10`, `TE-11` (parcial, fecha na Fase 5), `TE-12`, `TE-13`, `TE-14`; E2E de edição de tópico e lançamento de semana |
| Pendências | `PD-012` (bloqueante); `PD-013`, `PD-014`, `PD-015`, `PD-016`, `PD-007`; `PD-006` (impacto) |

### 6.6 Entregáveis

- Módulo `M02` completo (CRUD, desempenho, revisões, importação da aba 3, tela).
- Módulo `M04` completo (semanas, resumo, importação da aba 4, tela), com a porta de integração com o plano ativo pronta para a Fase 5.
- Contagens parciais de importação atualizadas (10 disciplinas, 77 tópicos, 77 desempenhos, 385 revisões, 67 semanas, 469 dias) e testes `TE-08`..`TE-14` conforme escopo.

### 6.7 Critérios de aceite e portão de saída

- [ ] `GET /disciplinas` retorna 10 disciplinas; `GET /topicos` retorna 77 tópicos da aba 3; blocos 11–21 não geram registros e geram alerta `PD-015`.
- [ ] `PUT /topicos/{id}/desempenho` com `10/6/3/1` persiste `brancas = 1` (não derivado); `total = 0` → `rendimento = null`; totais ponderados corretos; nenhum alerta `<50%` (aviso `PD-013`).
- [ ] Revisões 1..5 retornam 385 posições para 77 tópicos; `0`/`6` → `422 REVISAO_FORA_DO_INTERVALO`; `data` → `422 OPERACAO_NAO_SUPORTADA_PENDENTE` (`PD-014`).
- [ ] Importação da aba 4 resulta em 67 semanas e 469 dias; totais por ano e geral exatos; `metaSegundos = 151.200` em todas; resumo retorna `52` abaixo de 90%, `15` ≥ 90%, `13` > 100%, média `87.767,46 s`; rótulos inválidos com datas nulas; lacuna preservada e alerta `PD-016`.
- [ ] `alertaMeta = percentual < 0,90`: `0,90` não alerta; `> 1` permitido; `metaSegundos = 0` → `percentual = null`, `alertaMeta = false`.
- [ ] Criação de semana sem `metaSegundos`: com plano ativo copia a meta (habilitado na Fase 5); sem plano ativo → `422 VALIDACAO_INVALIDA`; alteração posterior da meta do plano não reescreve semanas existentes.
- [ ] Registros importados não podem ser excluídos (`409 REGRA_NEGOCIO_VIOLADA`); `PUT` recalcula derivados.
- [ ] Telas `S03` e `S06` responsivas/AA, com estados vazios e avisos de pendência visíveis.
- [ ] `TE-08`, `TE-09`, `TE-10`, `TE-12`, `TE-13`, `TE-14` e casos aplicáveis de `TE-11` verdes; `PD-012` decidida.

### 6.8 Riscos específicos da Fase 3

| Risco | Impacto | Mitigação |
|---|---|---|
| Interpretação errada de `brancas` | Divergência com `Aferição` | Testes explícitos (`TE-09`) e destaque na UI de que é campo de entrada |
| Revisões sem semântica definida (`PD-014`) | Modelo/UX retrabalho | Persistir apenas 1..5 + marca; bloquear `data` até decisão; registrar aviso |
| Dependência futura de `M03` para meta snapshot | `TE-11` incompleto na fase | Porta `IPlanoAtivoMetaReader`, testes explícitos do ramo “sem plano” e do snapshot explícito; fechamento rastreado na Fase 5 |
| Rótulos/lacuna em horas | Cálculo ou datas erradas | Preservar texto original, datas nulas quando inválido, nenhuma semana sintética, alerta `PD-016` |
| Importação sem `disciplinas`/aliases corretos | Duplicidade de catálogo | Catálogo canônico aprovado em `PD-027` criado na transação de confirmação; sugestão de vínculo; textos originais nunca reescritos |
| Valores `> 100%` ou divisões por zero | Erros de UI/`#DIV/0!` | Percentual `null` quando meta zero; sem teto de 100%; formatação consistente |

---

## 7. Fase 4 — Aferição de Rendimento / Simulados (`M05`) + Revisão de Simulados (`M06`)

### 7.1 Objetivo

Entregar o acompanhamento de simulados (registro, resultados por disciplina, totais ponderados, níveis e gráficos por simulado) e o checklist de revisão de simulados com status livres e observação.

### 7.2 Decisões-gate

- **Bloqueante:** `PD-025` (taxonomia dos status livres de `Revisão Simulados`).
- **Não bloqueantes necessárias nesta fase:** `PD-001` (legenda dos níveis), `PD-002` (exceção `H11`), `PD-003` (`F3:F17` constantes), `PD-004` (gráficos quebrados), `PD-005` (numeração/títulos), `PD-026` (alcance da observação `20 Questões`).

### 7.3 Escopo backend

**`M05` — Aferição de Rendimento / Simulados (`UC-07`, `UC-08`, `RN-AF-01`..`RN-AF-07`)**

- Agregado `Simulado` (raiz) com `ResultadoSimulado`; tabelas `simulados`, `simulados_resultados`.
- Regras: `emBranco = total − certas − erradas` (derivado, nunca entrada); `rendimento = certas / total` (`null` quando total = 0); `nivel = "1"` se `rendimento < 0,50`, `"2"` se `0,50 ≤ rendimento < 0,80`, `"3"` se `rendimento ≥ 0,80` (sem rótulo textual enquanto `PD-001` aberta); exceção histórica `H11` (Raciocínio Lógico, bloco 1): `limiteInferiorNivel = 0,51` persistido no resultado importado, válido apenas para aquele resultado (novos resultados usam 0,50); totais do simulado ponderados (`Σ certas / Σ total`), nunca média simples; limite de 20 resultados por simulado; disciplina duplicada no simulado → `422 DISCIPLINA_DUPLICADA`.
- Endpoints: `GET/POST /api/v1/simulados`, `GET/PUT/DELETE /api/v1/simulados/{id}`, `PUT /api/v1/simulados/{id}/resultados`, `POST /api/v1/simulados/{id}/resultados`, `DELETE /api/v1/simulados/{id}/resultados/{resultadoId}`, `GET /api/v1/simulados/{id}/grafico`.
- Gráfico por simulado: `GET /simulados/{id}/grafico` gera a série somente com as disciplinas do próprio simulado, exclui `TOTAL` e nunca referencia outro bloco nem `G363:G383`/`B363:B383`; simulado sem resultados → `itens: []`; `PD-004` documentado em aviso.
- Importação da aba 1 (handler registrado): **17 simulados** e **220 resultados** dos blocos 1–17; blocos 18–27 (títulos `NOME DA MATÉRIA OU SIMULADO`, totais `0`, `#DIV/0!`) ignorados com alerta `PD-004`/`PD-005`; `ordem` = posição do bloco (1..17), `numeroOriginal` = coluna `A` original (ex.: bloco 4 com `A73 = 3`), `titulo` preservado; totais conferem com `G-02`; alertas `PD-002` (`H11`), `PD-003` (`F3:F17`), `PD-005` (numeração/títulos).
- `emBranco` no input é rejeitado como campo somente leitura (`400`); `certas + erradas > total` em novo resultado → `422 VALIDACAO_INVALIDA` (proposto); na importação, alerta `PD-003`/`PD-030` e preservação do histórico.

**`M06` — Revisão de Simulados (`UC-14`, `RN-AS-01`..`RN-AS-03`)**

- Agregado `ChecklistRevisaoSimulado` (raiz) com `ItemChecklistRevisao`; tabelas `checklists_revisao_simulado`, `checklist_revisao_itens`.
- Regras: checklist organizado em 10 blocos/disciplinas; `statusTexto` é texto livre ≤ 100 (sem enum enquanto `PD-025` não decidido; 13 grafias preservadas, case-sensitive: `Ok` 15, `Revisar` 6, `ESTUDAR**` 5, `OK` 4, `ok` 2, `Revisar > 100` 2, `Estudar` 2, `Terminar` 2, `Revisar > 50` 1, `Estudar**` 1, `estudar hj` 1, `Estudar 10x mais` 1, `CPC 16` 1); `CPC 16` preservado e não contado como concluído; filtro por status é exato (case-sensitive); `contagemPorStatus` é calculado por chave exata; observação `G23 = 'OBS: 20 Questões de cada assunto'` apenas exibida, sem derivar meta (`PD-026`).
- Endpoints: `GET/POST /api/v1/checklists-revisao-simulado`, `GET/PUT /api/v1/checklists-revisao-simulado/{id}`, `POST /api/v1/checklists-revisao-simulado/{id}/itens`, `PUT/DELETE /api/v1/checklists-revisao-simulado/itens/{id}` (e `GET /{id}/resumo` previsto na visão geral/recurso).
- Importação da aba 11 (handler registrado): **1 checklist**, **10 blocos**, **107 itens**, **43 com status**; grafia `Noções de Direto Constitucional` (typo) preservada; alertas `PD-025`/`PD-026`.

### 7.4 Escopo frontend

| Tela | Conteúdo | Requisitos |
|---|---|---|
| `S07 Simulados` | Lista dos simulados (ordem, título, data, total de questões, rendimento, nível), cadastro/edição, ação de abrir detalhe | Paginação; nível como código `1/2/3` sem rótulo inventado; avisos `PD-005`; estados vazios |
| `S08 Detalhe e gráfico` | Cabeçalho com totais ponderados do simulado, tabela de resultados por disciplina (total, certas, erradas, em branco, rendimento, nível) e gráfico de barras por disciplina | Gráfico apenas do próprio simulado, sem `TOTAL`; exceção `H11` visível com aviso `PD-002`; biblioteca de gráficos escolhida em ADR compatível com Angular 22; acessibilidade (tabela equivalente ao gráfico, contraste) |
| `S09 Checklist de revisão` | 10 blocos, 107 itens, status livre com edição inline, filtro exato por status, contagem por status, observação `G23` | Preservar grafias; `CPC 16` visível como status e não como concluído; avisos `PD-025`/`PD-026`; responsivo |

### 7.5 Regras, entidades, endpoints, telas e testes

| Item | Conteúdo da Fase 4 |
|---|---|
| Regras | `RN-AF-01`..`RN-AF-07`; `RN-AS-01`..`RN-AS-03` |
| Casos de uso | `UC-07`, `UC-08`, `UC-14` |
| Tabelas | `simulados`, `simulados_resultados`, `checklists_revisao_simulado`, `checklist_revisao_itens` |
| Endpoints | `/api/v1/simulados` (+ `/{id}`, `/{id}/resultados`, `/{id}/resultados/{resultadoId}`, `/{id}/grafico`); `/api/v1/checklists-revisao-simulado` (+ `/{id}`, `/{id}/itens`, `/itens/{id}`, `/{id}/resumo`) |
| Telas | `S07`, `S08`, `S09` |
| Testes | `TE-01`, `TE-02`, `TE-03`, `TE-04`, `TE-05`, `TE-31`; E2E de cadastro de simulado com gráfico e edição de checklist |
| Pendências | `PD-025` (bloqueante); `PD-001`..`PD-005`, `PD-026` |

### 7.6 Entregáveis

- Módulo `M05` completo (API, domínio, importação da aba 1, telas e gráfico).
- Módulo `M06` completo (API, domínio, importação da aba 11, tela).
- Contagens parciais de importação ampliadas em 17 simulados, 220 resultados, 1 checklist e 107 itens.
- Testes `TE-01`..`TE-05` e `TE-31` verdes; alertas de `PD-001`..`PD-005`, `PD-025` e `PD-026` disponíveis na importação.

### 7.7 Critérios de aceite e portão de saída

- [ ] Bloco 1 (`120/63/57`) → `0,525`, nível `"2"`; bloco 4 (`120/96/22`) → `0,80`, nível `"3"`; bloco 13 (`120/60/44`) → `0,50`, nível `"2"`; bloco 14 (`126/57/51/18`) → `0,452381`, nível `"1"`; totais dos 17 simulados conferem com `G-02`.
- [ ] `H11` mantém `limiteInferiorNivel = 0,51` apenas no resultado histórico; `0,505` nesse resultado → `"1"` e em resultado novo → `"2"`; 566 demais células usam 0,50.
- [ ] Em branco é sempre derivado; bloco 1 resulta `0` em 15/15 linhas; `emBranco` enviado no input é rejeitado; totais usam soma ponderada, não média de rendimentos.
- [ ] 17 simulados/220 resultados importados; blocos 18–27 ignorados; `ordem` 1..17, `numeroOriginal` preservado, títulos originais; ordem duplicada → `409`.
- [ ] Gráfico retorna somente disciplinas do próprio simulado, sem `TOTAL`; simulado sem resultados → `itens: []`.
- [ ] Checklist: 107 itens, 43 status, 13 grafias exatas; `CPC 16` não conta como concluído; filtros `Ok`/`OK`/`ok` retornam 15/4/2; observação `G23` exibida.
- [ ] Telas `S07`, `S08`, `S09` responsivas/AA com tabela alternativa ao gráfico e avisos de pendência.
- [ ] `TE-01`..`TE-05` e `TE-31` verdes; `PD-025` decidida; contrato OpenAPI atualizado.

### 7.8 Riscos específicos da Fase 4

| Risco | Impacto | Mitigação |
|---|---|---|
| Tratar nível como rótulo fixo antes de `PD-001` | Retrabalho/UI enganosa | Exibir apenas código `"1"/"2"/"3"` e manter legenda configurável |
| Exceção `H11` virar regra geral | Resultado incorreto em novos simulados | Persistir `limiteInferiorNivel` por resultado; testes de fronteira `TE-03` |
| Gráficos ou totais reproduzirem defeitos do Excel | Perda de confiança | Gerar série no servidor a partir do próprio simulado; excluir `TOTAL`; testes `TE-05` |
| Status livres remapeados silenciosamente | Perda de informação | Texto livre, contagem case-sensitive, alerta `PD-025`; nenhuma normalização sem decisão |
| Biblioteca de gráficos pesada ou inacessível | Performance/acessibilidade | ADR na fase; componente leve, tabela equivalente, carregamento lazy da rota |

---
## 8. Fase 5 — Planejamento de estudos e estratégia (`M03`)

### 8.1 Objetivo

Entregar o plano de estudo semanal (metas, grade, blocos, blocos de foco, publicação e versionamento) e as estratégias de questões (grupos, itens, ciclo/dificuldade e ativação de uma única versão), fechando a integração de meta snapshot com `M04` (`TE-11`).

### 8.2 Decisões-gate

- **Bloqueantes:** `PD-006` (meta 42h × grade 67h), `PD-008` (estratégia 120 × 108 questões) e `PD-009` (blocos de foco).
- **Não bloqueantes necessárias nesta fase:** `PD-010` (imagens da aba 8 sem dados), `PD-011` (CF quebrada do plano). `PD-007` deve estar decidida desde a Fase 3.

### 8.3 Escopo backend

**Plano de estudo semanal (`UC-05`, `RN-PE-01`..`RN-PE-05`, `RN-PE-08`, `RN-PE-09`)**

- Agregado `PlanoEstudoSemanal` (raiz) com `MetaDiaria`, `BlocoHorario` e `BlocoFoco`; tabelas `planos_estudo_semanal`, `planos_metas_dia`, `planos_blocos_horario`, `planos_blocos_foco`.
- Regras:
  - grade semanal de segunda a domingo (ISO 1..7), com blocos de estudo e de almoço; `duracaoSegundos = horaFim − horaInicio`; `24:00` aceito como fim; `horaFim <= horaInicio` ou sobreposição no mesmo dia → `422 BLOCO_HORARIO_INVALIDO`; bloco `DISCIPLINA` exige `disciplinaId`; `descricao` preserva o texto original;
  - metas diárias: 7 dias sem duplicata (1..7); `metaSemanalSegundos = Σ metas diárias`; grade importada tem 7 × 6h = **151.200 s (42h)**, 44 blocos (37 de estudo + 7 de almoço) e carga de **241.200 s (67h)**; `divergenciaMetaCarga = true` e aviso `PD-006` (`BLOQUEANTE`), sem ajustar meta ou grade automaticamente;
  - `blocosFoco`: 7 registros independentes — 3 `POSICAO` (1º: `9.000 s`, 3 × `3.000 s`; 2º: `7.200 s`, 3 × `2.400 s`; 3º: `5.400 s`, 3 × `1.800 s`) e 4 `DISCIPLINA_PRIORIZADA` (`Contabilidade 9.000 s`, `Português 7.200 s`, `Informática 5.400 s`, `RLM 5.400 s`); nenhum vínculo é inferido entre posições e disciplinas nem com a grade (`PD-009`); `PUT /blocos-foco` substitui o conjunto em transação;
  - `publicar` ativa o plano e desativa o anterior na mesma transação; `DELETE` apenas desativa (`ativo = false`), preservando histórico; dois planos ativos nunca coexistem;
  - observações `S33:S35` preservadas no plano (`S33 = 'OBS:. Estatística 12 Questões'`, `S34 = 'OBS:. RLM 12 Questões'`, `S35 = 'REVISÃO SEMANAL**'`); imagem 1 registrada como texto em `descricao`; CFs quebradas `"C1"`..`"C4"` não implementadas (`PD-011`); imagens da aba 8 não geram dados (`PD-010`).
- Endpoints: `GET/POST /api/v1/planos-estudo`, `GET/PUT/DELETE /api/v1/planos-estudo/{id}`, `PUT /api/v1/planos-estudo/{id}/metas-diarias`, `POST /api/v1/planos-estudo/{id}/blocos`, `PUT/DELETE /api/v1/planos-estudo/{id}/blocos/{blocoId}`, `PUT /api/v1/planos-estudo/{id}/blocos-foco`, `POST /api/v1/planos-estudo/{id}/publicar`.
- Integração com `M04`: ao publicar um plano, a porta `IPlanoAtivoMetaReader` passa a ler `metaSemanalSegundos` do plano ativo; `POST /controle-horas/semanas` sem `metaSegundos` copia o valor; alterações posteriores no plano não reescrevem semanas existentes. **`TE-11` é concluído nesta fase** (ramo de cópia a partir do plano ativo).

**Estratégias de questões (`UC-16`, `RN-PE-05`..`RN-PE-09`)**

- Agregado `EstrategiaQuestoes` (raiz) com `GrupoEstrategia` e `ItemEstrategia`; tabelas `estrategias_questoes`, `estrategias_grupos`, `estrategias_itens`.
- Duas versões **independentes e não mescladas**:
  - `image2` — `versao = "image2"`, `origem = "PLANO_ESTUDO_IMAGE2"`, 3 grupos, 10 itens, **120 questões** (`totalQuestoes`): G1 — Português 24, Informática 36, Contabilidade 24, `RAC. LÓGICO` 10 (subtotal 94); G2 — Estatística 10, Constitucional 4, Administrativo 4 (18); G3 — Penal 2, Proc. Penal 3, Leg. Especial 3 (8); RLM e Estatística com **10** questões cada;
  - `image3` — `versao = "image3"`, `origem = "PLANO_ESTUDO_IMAGE3"`, 5 itens (sem grupos), **108 questões**: Informática 36 (`I`), Português 24 (`II`), Contabilidade 24 (`III`), Estatística 12 (`III`), RLM 12 (`I`); ciclo `Contabilidade → Estatística → Português → Informática → RLM → Contabilidade` persistido em `ordemCiclo`; RLM e Estatística com **12** questões cada.
- Regras: `ativa = false` na importação; `POST /ativar` ativa uma e desativa a outra na mesma transação; índice único parcial garante no máximo uma `ativa`; `DELETE` de estratégia ativa → `409 ESTRATEGIA_ATIVA_CONFLITO`; `ordemGlobal` única → `409 CONFLITO_UNICIDADE`; `dificuldade` fora de `{I, II, III}` → `422`; nunca mesclar itens de versões diferentes; itens referenciam `disciplinaId` quando resolvidos ou `disciplinaTexto` livre (conforme `PD-027`).
- Endpoints: `GET/POST /api/v1/estrategias-questoes`, `GET/PUT/DELETE /api/v1/estrategias-questoes/{id}`, `POST/PUT/DELETE .../{id}/grupos[...]`, `POST/PUT/DELETE .../{id}/itens[...]`, `POST /api/v1/estrategias-questoes/{id}/ativar`.

**Importação (handlers registrados no pipeline da Fase 2)**

- Aba 2: **1 plano**, **7 metas**, **44 blocos**, **7 blocos de foco**, **2 estratégias**, **3 grupos** e **15 itens** (10 da imagem 2 + 5 da imagem 3) — total **79 registros**.
- Alertas: `PD-006`, `PD-007`, `PD-008` (`BLOQUEANTE`), `PD-009`, `PD-010` (aba 8 sem dados estruturados), `PD-011` (20 regras CF quebradas).

### 8.4 Escopo frontend

| Tela | Conteúdo | Requisitos |
|---|---|---|
| `S04 Plano semanal` | Grade de segunda a domingo com blocos (estudo, almoço, simulado, correção), edição de blocos, metas diárias, cartão comparando meta 42h × carga 67h, blocos de foco (3 posições + 4 disciplinas priorizadas), publicar/desativar, observações do plano | Visualização semanal responsiva (lista por dia em telas pequenas); avisos `PD-006`/`PD-007`/`PD-009`; selector de disciplina/bloco; acessibilidade por teclado |
| `S05 Estratégia de questões` | Lista de versões (120 questões/10 itens/3 grupos e 108 questões/5 itens), detalhe com grupos, itens, quantidades, dificuldade e ciclo, ação de ativar versão | Indicar claramente que são versões independentes e qual está ativa; avisos `PD-008`/`PD-010`; nunca sugerir mesclagem automática |

### 8.5 Regras, entidades, endpoints, telas e testes

| Item | Conteúdo da Fase 5 |
|---|---|
| Regras | `RN-PE-01`..`RN-PE-09`; `RN-CH-01` (integração de snapshot) |
| Casos de uso | `UC-05`, `UC-16` |
| Tabelas | `planos_estudo_semanal`, `planos_metas_dia`, `planos_blocos_horario`, `planos_blocos_foco`, `estrategias_questoes`, `estrategias_grupos`, `estrategias_itens` |
| Endpoints | `/api/v1/planos-estudo` (+ `/{id}`, `/metas-diarias`, `/blocos`, `/blocos/{blocoId}`, `/blocos-foco`, `/publicar`); `/api/v1/estrategias-questoes` (+ `/{id}`, `/grupos`, `/grupos/{grupoId}`, `/itens`, `/itens/{itemId}`, `/ativar`) |
| Telas | `S04`, `S05` |
| Testes | `TE-06`, `TE-07`; **fecha `TE-11`** (ramo de cópia a partir do plano ativo); E2E de publicar plano e ativar estratégia |
| Pendências | `PD-006`, `PD-008`, `PD-009` (bloqueantes); `PD-010`, `PD-011`; `PD-007` (já decidida) |

### 8.6 Entregáveis

- Módulo `M03` completo (plano + estratégias) com importação da aba 2 e telas.
- Integração plano ativo → meta snapshot do controle de horas concluída.
- 79 registros adicionais promovidos pela importação (acumulado de domínio após esta fase: **1.684 registros** = 185 da Fase 2 + 1.075 da Fase 3 + 345 da Fase 4 + 79 desta fase; restam 101 para fechar os 1.785 na Fase 6 — ver consolidado em §11).
- `TE-06`, `TE-07` e `TE-11` completos.

### 8.7 Critérios de aceite e portão de saída

- [ ] Plano importado: 1 plano, 7 metas de `21.600 s` (semana `151.200 s`), 44 blocos (37 estudo + 7 almoço), `cargaGradeSegundos = 241.200`, `divergenciaMetaCarga = true`, avisos `PD-006` e `PD-007`; grade e rotação da tarde reproduzem a planilha (segunda `Direitos/Direitos/Estatística`, terça `RLM/RLM/Direitos`, quarta `Estatística/Estatística/Direitos`, quinta `Direitos/Direitos/RLM`, sexta `RLM/RLM/Direitos`, sábado `Redação×3`, domingo `Simulado`/`Almoço`/`Correção`).
- [ ] `blocosFoco` com 7 registros independentes (3 `POSICAO` + 4 `DISCIPLINA_PRIORIZADA`); nenhum vínculo inferido; `PUT /blocos-foco` transacional.
- [ ] Validações de bloco: `horaFim <= horaInicio`, sobreposição, `DISCIPLINA` sem `disciplinaId` → `422`; `24:00` aceito; `publicar` desativa o plano anterior; `DELETE` apenas desativa.
- [ ] Estratégia `image2`: 3 grupos, 10 itens, 120 questões (94+18+8; RLM 10, Estatística 10); estratégia `image3`: 5 itens, 108 questões (RLM 12, Estatística 12), ciclo e dificuldades preservados; nunca mescladas; `ativa=false` após importação; ativar uma desativa a outra; duas ativas impossível por constraint.
- [ ] Aba 8 não gera dados (apenas alerta `PD-010`); CFs `"C1".."C4"` não implementadas (`PD-011`).
- [ ] `POST /controle-horas/semanas` sem `metaSegundos` copia a meta do plano ativo; mudança posterior da meta não reescreve semanas; `TE-11` 100% verde.
- [ ] Telas `S04` e `S05` responsivas/AA, com avisos de pendência e estados de edição/erro.
- [ ] `TE-06` e `TE-07` verdes; `PD-006`, `PD-008`, `PD-009` decididas.

### 8.8 Riscos específicos da Fase 5

| Risco | Impacto | Mitigação |
|---|---|---|
| Meta e carga semanal mal interpretadas | Cálculos de aderência e dashboard divergentes | Exibir ambos separadamente, nunca recalcular histórico; testes `TE-06`/`TE-11`; aviso `PD-006` |
| Estratégias mescladas por engano | Dados sem correspondência com a planilha (124 questões inexistentes) | Duas raízes independentes, `versao`/`origem` explícitos, teste que impede mesclagem (`TE-07`) |
| Inferir vínculo entre blocos de foco | Regra inventada | Modelo com `origem` (`POSICAO`/`DISCIPLINA_PRIORIZADA`) independente; sem FK inferida |
| Validação de sobreposição de blocos custosa | UX lenta em planos grandes | Algoritmo linear por dia após ordenação; 44 blocos é volume pequeno |
| Publicação concorrente de planos | Dois planos ativos | Transação com índice único parcial para `ativo = true` e `409 CONFLITO_CONCORRENCIA` |

---

## 9. Fase 6 — Materiais, PDFs, análise de matérias (`M08`) + Diário de aulas (`M09`)

### 9.1 Objetivo

Entregar os módulos restantes de acompanhamento (`M08` e `M09`), concluir a promoção de todas as abas do Excel e fechar a equivalência completa da importação (`TE-24`, 1.785 registros de domínio).

### 9.2 Decisões-gate

- **Bloqueantes:** `PD-017` (KPI de PDFs), `PD-018` (`D13 = 0`), `PD-023` (Pontos Líquidos).
- **Não bloqueantes necessárias nesta fase:** `PD-019` (validação de dados da aba 5), `PD-020` (escopo de materiais/análise), `PD-024` (campos de horas, abrangência de F/G/H e dia 55).

### 9.3 Escopo backend

**`M08` — Materiais, leitura de PDFs e análise de matérias (`UC-09`, `UC-10`, `UC-11`, `RN-RP-01`..`RN-RP-03`, `RN-ME-01`, `RN-AM-01`)**

- Agregados: `MaterialEstudo`; `ProgressoLeituraPdf` (raiz) com `ItemProgressoLeituraPdf`; `AnaliseMateria`. Tabelas: `materiais_estudo`, `progressos_leitura_pdf`, `progressos_leitura_pdf_itens`, `analises_materia`.
- **Materiais (`RN-ME-01`):** cadastro livre; importação da aba 6 com 1 registro — `disciplinaTexto = "Português\nVariados: Domínio Da Estrutura Diafórica"` (quebra de linha preservada), `tipo = "PDF"`, `titulo = "Aula 1 – Compreensão e Interpretação de Textos Gêneros"`; `autorProfessor`, `editora`, `ano` nulos; `disciplinaId = null` enquanto `PD-020`/`PD-027` abertas; `DELETE` é inativação lógica (`ativo = false`); busca `q` case-insensitive em título, disciplina, autor, editora e tipo; `tipo`/`titulo` obrigatórios; `ano` validado (proposto 1900..ano atual + 1).
- **Progresso de PDFs (`RN-RP-01`..`RN-RP-03`):**
  - `pendentes = totalPdfs − lidos` (derivado); `pendentesImportado` preserva o valor da coluna `D` (em especial `D13 = 0` para Arquivologia, `B = 11`, `C = 0`), com `pendentes = 11` e aviso `PD-018`; na edição do item, derivados recalculados e `pendentesImportado` pode ser limpo por decisão explícita;
  - `progresso = lidos / totalPdfs` (`null` quando `totalPdfs = 0`; `totalPdfs = 0` com `lidos > 0` → `422 VALIDACAO_INVALIDA`; `lidos > totalPdfs` → `422`); `lidos` e `totalPdfs` são inteiros ≥ 0;
  - totais do snapshot importado: `Σ totalPdfs = 147`, `Σ lidos = 45`, `Σ D = 91` (`pendentesImportados`), `pendentesReais = 102` (69,39% de 147);
  - KPI `totalQueFaltam = 1 − média simples dos 12 progressos = 0,569395` (`progressoMedio = 0,430605`), **não** `102/147`; exposto com rótulo explícito e aviso `PD-017` (`BLOQUEANTE` no cartão do dashboard);
  - importação da aba 5: 1 progresso + **12 itens**; datas `E2:E9` em `ultimaLeitura`; `E10:E13` nulas; DV obscura não replicada (`PD-019`); alertas `PD-017`, `PD-018`, `PD-019`.
  - endpoints: `GET/POST /api/v1/progresso-pdfs`, `GET/PUT /api/v1/progresso-pdfs/{id}`, `POST/PUT/DELETE /api/v1/progresso-pdfs/{id}/itens[...]`, `GET /api/v1/progresso-pdfs/{id}/resumo`.
- **Análise de matérias (`RN-AM-01`):** importação da aba 7 com **3 registros** — temas `00 Objeto, Objetivo e Finalidade da Contabilidade`, `01 Componentes_Patrimoniais`, `02 Contas Patrimoniais Teoria das Contas_e_Plano_de_Contas`; `disciplinaTexto = "Contabilidade "` (espaço final preservado); `statusTexto = "concluido"` (sem acento); datas e observações nulas; sem normalização silenciosa; `DELETE` não existe (`405 METODO_NAO_PERMITIDO`); `POST/PUT` validam `temaPdf` e `dataInicio ≤ dataTermino`; endpoints `/api/v1/analises-materias` (+ `/{id}`).
- Importação das abas 5, 6 e 7 por meio dos handlers registrados: **1 progresso, 12 itens, 1 material, 3 análises**; alertas `PD-017`, `PD-018`, `PD-019`, `PD-020`.

**`M09` — Diário de aulas (`UC-13`, `RN-AA-01`..`RN-AA-06`)**

- Agregado `RegistroAula`; tabela `registros_aula`; chave natural temporal `data` (única, `409 CONFLITO_UNICIDADE`), `diaOriginal` apenas informativo.
- Regras:
  - `totalAulaSegundos` padrão `36.000` (10h) quando omitido; `concluido = videoaulaSegundos >= totalAulaSegundos` (inferida; `12` concluídos e `72` não concluídos nos dados históricos, `B = sim ⇔ A >= 10` em 84/84);
  - `repoAulaSegundos = videoaulaSegundos − totalAulaSegundos` em novos registros e edições; **na importação** é preenchido somente nas linhas 5–52 (`48` registros, `H = A − D`) e permanece `null` nas linhas 53–88 (`PD-024`); totais: `Σ repo = −882.000 s (−245h)` apenas nas linhas 5–52;
  - `pontosLiquidos = 0` quando `questoes = 0` (`16` registros históricos); quando `questoes > 0`, o valor é **manual** (sem fórmula; `18` registros; exemplos `(A=10, F=20) → G=14` na linha 8 e `→ G=−4` na linha 20; `F=58 → G=0` na linha 28), aceito inclusive negativo, com aviso `PD-023`; `questoes = null` permitido em histórico; `questoes = 0` com `pontosLiquidos ≠ 0` → `422`; `questoes` negativo → `422`;
  - `horasLiquidasSegundos` e `horasEstudadasSegundos` permanecem `null` (colunas `I/J` vazias; `J86 = ' '` ignorado) até decisão de `PD-024`; não há cálculo automático;
  - descontinuidade do dia 55: linha 58 `diaOriginal = 54`, `data = 2024-03-28`; linha 59 `diaOriginal = 56`, `data = 2024-03-29` (`videoaula = 1h`, `total = 10h`, `concluido = false`, `repo` importado `null`, calculado `−32.400 s` em novo registro/`PUT`); nenhum registro sintético para o dia 55;
  - importação da aba 10: **84 registros** de `2024-02-04` a `2024-04-27`; `Σ videoaula = 1.278.000 s` (355h), `Σ questoes = 418`, `Σ pontosLiquidos = 99`; linhas 5–88 apenas; `A89 = ' '` e `J86 = ' '` ignorados; alertas `PD-023`, `PD-024`.
- Endpoints: `GET/POST /api/v1/registros-aula`, `GET/PUT/DELETE /api/v1/registros-aula/{id}` (exclusão de importado → `409 REGRA_NEGOCIO_VIOLADA`).

**Fechamento da importação completa**

- Com os handlers de todas as abas, `POST /importacoes/{id}/confirmar` promove exatamente **1.785 registros de domínio** (+ 1 linha em `importacoes_excel` = 1.786): 237 simulados/resultados + 79 plano/metas/blocos/foco/estratégias/grupos/itens + 549 disciplinas/tópicos/desempenhos/revisões + 536 semanas/dias + 13 progresso/itens de PDF + 1 material + 3 análises + 175 snapshot/itens Raio X + 84 aulas + 108 checklist/itens. `TE-24` passa a exigir a contagem completa e `CA-M01-01` tem sua verificação final.

### 9.4 Escopo frontend

| Tela | Conteúdo | Requisitos |
|---|---|---|
| `S11 Materiais` | Um registro importado; CRUD com campos livres, busca, tipo, título, autor/editora/ano; inativação/reativação | Preservar quebra de linha; exibir `disciplinaTexto` sem normalizar; aviso `PD-020` |
| `S12 Progresso PDFs` | Cabeçalho com `totalPdfs = 147`, `lidos = 45`, pendentes importados `91`, pendentes reais `102`, progresso médio `43,06%`, `TOTAL QUE FALTAM 56,94%`; 12 linhas por disciplina com `total`, `lidos`, `pendentesImportado`, `pendentes`, `progresso` e `ultimaLeitura` | Distinguir visualmente o KPI original (“Total que faltam”) da pendência real; destacar `D13 = 0` com aviso `PD-018`; permitir edição de itens não importados; responsivo |
| `S13 Análise de matérias` | 3 registros com tema, disciplina (`Contabilidade `), status (`concluido`) e datas; edição, filtros e busca | Não normalizar espaço final/acento; sem ação de exclusão; aviso de escopo `PD-020` |
| `S15 Diário de aulas` | 84 registros; resumo (355h de videoaula, 418 questões, 99 pontos líquidos, −245h de repo); tabela com data, `diaOriginal`, videoaula, total, concluído, questões, pontos líquidos, repo; edição e criação | `repo` vazio nas linhas 53–88; pontos líquidos manuais com aviso `PD-023`; destaque para a ausência do dia 55; `horasLiquidas`/`horasEstudadas` não exibidas como calculadas; responsivo |

### 9.5 Regras, entidades, endpoints, telas e testes

| Item | Conteúdo da Fase 6 |
|---|---|
| Regras | `RN-RP-01`..`RN-RP-03`, `RN-ME-01`, `RN-AM-01`, `RN-AA-01`..`RN-AA-06`, `RN-CT-01`..`RN-CT-04` |
| Casos de uso | `UC-09`, `UC-10`, `UC-11`, `UC-13` |
| Tabelas | `materiais_estudo`, `progressos_leitura_pdf`, `progressos_leitura_pdf_itens`, `analises_materia`, `registros_aula` |
| Endpoints | `/api/v1/materiais-estudo` (+ `/{id}`); `/api/v1/progresso-pdfs` (+ `/{id}`, `/{id}/itens[...]`, `/{id}/resumo`); `/api/v1/analises-materias` (+ `/{id}`); `/api/v1/registros-aula` (+ `/{id}`) |
| Telas | `S11`, `S12`, `S13`, `S15` |
| Testes | `TE-15`, `TE-16`, `TE-17`, `TE-26`, `TE-27`, `TE-28`, `TE-29`, `TE-30`; **fecha `TE-24`** (1.785 registros) e parte de `TE-25` (exclusão de registros importados de todos os módulos); E2E dos quatro fluxos |
| Pendências | `PD-017`, `PD-018`, `PD-023` (bloqueantes); `PD-019`, `PD-020`, `PD-024` |

### 9.6 Entregáveis

- Módulos `M08` e `M09` completos (API, domínio, importação das abas 5, 6, 7 e 10, telas e testes).
- Importação completa das 11 abas promovendo os **1.785 registros de domínio**; contagem e totais globais verificados no CI.
- `TE-15`..`TE-17`, `TE-26`..`TE-30` e `TE-24` completos.
- Revisão de `CA-M01-01` com evidência da carga completa.

### 9.7 Critérios de aceite e portão de saída

- [ ] Material importado: 1 registro com `disciplinaTexto` contendo `\n`, `tipo = "PDF"`, título exato; `DELETE` inativa (`ativo = false`); busca funciona; `GET` traz aviso `PD-020`.
- [ ] Progresso de PDFs: 12 itens; totais `147/45/91/102`; `D13` preservado em `pendentesImportado = 0` e `pendentes = 11` (aviso `PD-018`); `totalQueFaltam = 0,569395` e `progressoMedio = 0,430605`; `totalPdfs = 0` → `progresso = null`; `lidos > totalPdfs` → `422`.
- [ ] Análise de matérias: 3 registros literais, `Contabilidade ` com espaço final e `concluido` sem acento; filtro por status exato; `DELETE` → `405`.
- [ ] Aulas: 84 registros e datas corretas; `12` concluídos / `72` não; `repo` preenchido em 48 e `null` em 36; `questoes = 0 → pontosLiquidos = 0`; `questoes > 0` preserva valor manual com aviso `PD-023`; totais `1.278.000 s`, `418`, `99`, `−882.000 s`; dia 55 ausente e data é a chave; `J86` ignorado.
- [ ] `confirmar` da importação completa promove **1.785 registros de domínio** com os totais globais; segunda confirmação → `409`; rollback testado; exclusão de qualquer registro importado → `409 REGRA_NEGOCIO_VIOLADA`.
- [ ] Telas `S11`, `S12`, `S13` e `S15` responsivas/AA, com avisos de pendência e estados vazios.
- [ ] `TE-15`..`TE-17`, `TE-24`, `TE-26`..`TE-30` verdes; `PD-017`, `PD-018`, `PD-023` decididas; `CA-M01-01` verificado.

### 9.8 Riscos específicos da Fase 6

| Risco | Impacto | Mitigação |
|---|---|---|
| Confundir KPI original com pendência real | Indicador enganoso | Exibir ambos com rótulos explícitos; testes `TE-16`/`TE-17`; aviso `PD-017` |
| Normalizar `D13 = 0`, espaços ou acentos | Perda de evidência | Preservar `pendentesImportado`, `disciplinaTexto` e `statusTexto`; comparação byte a byte nos testes |
| Criar fórmula para Pontos Líquidos | Regra inventada | Manter manual com aviso `PD-023`; teste dos exemplos contraditórios `(20 → 14)` e `(20 → −4)` |
| Preencher `repo` ou horas vazias nas linhas 53–88 | Dado inventado | `null` explícito na importação; cálculo apenas em novo registro/`PUT`; testes `TE-28`/`TE-30` |
| Contagem final de importação divergente | Falha de aceite | Teste de contagem por tabela (`TE-24`) e script de conferência com golden G-10 antes do release |

---

## 10. Fase 7 — Dashboard (`M10`), PWA e preparação WebView (MVP)

### 10.1 Objetivo

Consolidar os indicadores dos módulos no dashboard único, concluir a experiência PWA responsiva e acessível, preparar o empacotamento futuro em WebView/Capacitor (sem app nativo) e executar a verificação final de equivalência e de release do MVP.

### 10.2 Decisões-gate

- `PD-029` (escopo offline/PWA/WebView) — decisão de arquitetura registrada na Fase 1; implementação conforme decisão nesta fase.
- Pendências não bloqueantes ainda abertas devem permanecer visíveis como avisos; nenhuma fase de módulo pode ter pendência bloqueante aberta. `PD-028` deve estar implementada conforme decidido.

### 10.3 Escopo backend

- Endpoint `GET /api/v1/dashboard/resumo` retornando em chamada única as 7 seções: `simulados`, `plano`, `horas`, `gerenciamento`, `pdfs`, `raioX`, `aulas`; cada seção com `disponivel`, `fonte` (aba/célula/regra), `dataReferencia` (`horas = "2025-07-27"`, `pdfs = "2025-07-23"`, `aulas = "2024-04-27"`, demais `null`), `avisos[]` e indicadores.
- Valores de referência com a carga histórica:
  - `simulados`: `total = 17`; `ultimo` = 17º simulado (`rendimentoTotal = 0,541667`, `nivelTotal = "2"`); `serie` com 17 itens;
  - `plano`: `metaSemanalSegundos = 151.200`, `cargaGradeSegundos = 241.200`, `divergenciaMetaCarga = true`, avisos `PD-006` (`BLOQUEANTE`) e `PD-007`;
  - `horas`: `totalGeralSegundos = 5.880.420`, `totalSemanas = 67`, `mediaSemanalSegundos = 87.767,46`, `semanasAbaixo90 = 52`, `semanasAcima100 = 13`, `percentualUltimaSemana = 0,904762`, aviso `PD-016`;
  - `gerenciamento`: `totalDisciplinas = 10`, `totalTopicos = 77`, `topicosComDesempenho = 0`, `porDisciplina` com 10 itens e `rendimento = null`, aviso `PD-012`;
  - `pdfs`: `totalPdfs = 147`, `lidos = 45`, `pendentesImportados = 91`, `pendentesReais = 102`, `progressoMedio = 0,430605`, `totalQueFaltam = 0,569395`, avisos `PD-017` (`BLOQUEANTE`) e `PD-018`;
  - `raioX`: `totalQuestoes = 6.350`, `distribuicao` com 10 disciplinas (somas de `G-07`), aviso `PD-021`;
  - `aulas`: `totalRegistros = 84`, `concluidos = 12`, `totalVideoaulaSegundos = 1.278.000`, `totalQuestoes = 418`, `totalPontosLiquidos = 99`, `totalRepoAulaSegundos = −882.000`, avisos `PD-023` e `PD-024`.
- Banco vazio (após migrações): cada seção com `disponivel = false`, listas vazias/valores nulos, HTTP `200`, sem `500`; a UI exibe estado vazio orientativo.
- Consultas agregadas por seção (sem N+1), `AsNoTracking`, índices adequados; resposta < 2 s com a carga inicial; read models/consultas SQL quando necessário.
- Transversal: revisão final de segurança (CORS, cabeçalhos, ProblemDetails sem vazamento, logs sem dados sensíveis), health checks, backup/restauração documentados; se `PD-028` for multiusuário, todos os endpoints filtram por usuário e retornam `401`/`403` nos testes.

### 10.4 Escopo frontend

| Tela | Conteúdo | Requisitos |
|---|---|---|
| `S02 Dashboard` | 7 cartões/seções com indicadores, `fonte`, data de referência e avisos de pendência; navegação para o módulo de origem | Estado vazio orientativo; sem números “falsos” quando `disponivel = false`; responsivo em 375/768/1280 px sem overflow horizontal; contraste AA; navegação por teclado; carregamento/erro tratados |

**PWA e WebView/Capacitor (preparação)**

- Manifest completo (nome, ícones, tema, display standalone, start URL), service worker com cache do app shell e estáticos versionados, estratégia de atualização controlada, página de fallback offline; **sem escrita offline** e sem cache de respostas de dados sensíveis no MVP.
- Experiência instalável em desktop e mobile; verificação de PWA/Lighthouse como smoke no CI.
- Preparação para WebView/Capacitor (sem app nativo no MVP): URL base da API configurável, allowlist de navegação, política de plugins (nenhum plugin sensível), suporte a safe areas e viewport, documentação de build/empacotamento futuro em ADR; nenhuma dependência nativa bloqueia o build web.

### 10.5 Regras, entidades, endpoints, telas e testes

| Item | Conteúdo da Fase 7 |
|---|---|
| Regras | Consolidação das regras dos módulos de origem; `RN-CT-01`..`RN-CT-04`; `RN-CH-03`..`RN-CH-05` (horas, percentual e histórico) |
| Casos de uso | `UC-15` (e validação final dos demais `UC`) |
| Tabelas | Sem novas tabelas de domínio; consultas/read models sobre as 28 tabelas existentes |
| Endpoints | `GET /api/v1/dashboard/resumo`; auditoria final dos demais endpoints |
| Telas | `S02`; revisão final de todas as telas `S01`..`S15` |
| Testes | `TE-32`; E2E completo (importar arquivo original → confirmar → dashboard com valores históricos; fluxos críticos de cada módulo; banco vazio); PWA smoke; acessibilidade e performance |
| Pendências | `PD-029`; verificação de que todas as bloqueantes estão decididas e refletidas nos testes |

### 10.6 Entregáveis

- Dashboard consolidado com as 7 seções e valores de referência.
- Auditoria PWA concluída e documentação de preparação WebView/Capacitor.
- Suíte completa de testes (`TE-01`..`TE-32`, contrato, frontend, E2E) verde no CI.
- Checklist de release do MVP preenchido; documentação de operação e decisões atualizada.
- Tag/release do MVP (somente após aceite).

### 10.7 Critérios de aceite e portão de saída (MVP)

- [ ] `GET /api/v1/dashboard/resumo` retorna as 7 seções com `disponivel`, `fonte`, `dataReferencia` e `avisos[]`; valores históricos conferem com `TE-32`; banco vazio → `disponivel = false` sem erro.
- [ ] Sem N+1: número fixo de consultas agregadas; resposta < 2 s com a carga inicial.
- [ ] Dashboard responsivo (375/768/1280 px), acessível (WCAG 2.1 AA) e com avisos visíveis de `PD-006`, `PD-007`, `PD-012`, `PD-016`, `PD-017`, `PD-018`, `PD-021`, `PD-023`, `PD-024` enquanto abertas.
- [ ] PWA instalável, service worker servindo app shell/estáticos, fallback offline, sem cache de dados sensíveis e sem escrita offline; Lighthouse PWA smoke verde.
- [ ] Preparação WebView/Capacitor documentada (URL base, allowlist, plugins, safe areas), build web sem dependência nativa.
- [ ] E2E completo verde: importar o arquivo original → confirmar → 1.785 registros de domínio → dashboard; fluxos críticos de todos os módulos; estados vazios.
- [ ] **Todos os `TE-01`..`TE-32` verdes**, com rastreabilidade `RN → TE → teste`; nenhum teste crítico ignorado; testes condicionais documentados.
- [ ] Nenhuma pendência bloqueante aberta para o escopo do MVP; pendências não bloqueantes abertas aparecem como avisos e estão registradas.
- [ ] Hash do `.xlsx` original revalidado (`9B04EFADB6C4049B21CAD2C91B28BAAF13430CE34B1D14127500B6D83598FDCD`, `467685` bytes); nenhum arquivo `docs/` original removido.
- [ ] Documentação de operação, backup/restauração e runbook mínimo revisados; aceite formal do MVP registrado.

### 10.8 Riscos específicos da Fase 7

| Risco | Impacto | Mitigação |
|---|---|---|
| Dashboard lento ou com N+1 | Experiência ruim e risco de timeout | Consultas agregadas por seção, índices, cache curto apenas se inofensivo, teste de performance no CI |
| Avisos de pendência poluírem a UI | Fadiga visual | Componente padronizado de aviso com severidade, agrupamento e link para a pendência; `INFO` menos destacado que `ATENCAO`/`BLOQUEANTE` |
| Service worker servir versão antiga | Usuários presos em build antigo | Estratégia de atualização versionada e prompt de reload; testar atualização no E2E |
| Cache offline expor dados | Privacidade/LGPD | Sem cache de respostas de dados; apenas shell/estáticos; política documentada |
| Autenticação “encaixada” no fim | Retrabalho e brechas | Decisão e fundação na Fase 1; testes 401/403 contínuos a partir da Fase 2 |
| Escopo de dashboard crescer com métricas não evidenciadas | Atraso | Exibir apenas indicadores rastreáveis a RN/coluna; novas métricas entram como backlog |

### 10.9 Backlog pós-MVP (não comprometido)

- Escrita offline e sincronização (se `PD-029` evoluir para isso).
- Empacotamento nativo com Capacitor e distribuição em lojas.
- Reimportação forçada/versionada do mesmo hash (opção D de `PD-030`) e comparação entre versões de importação.
- Raio X dinâmico/previsão, se `PD-022` optar por esse modelo.
- Evolução de identidade de single-user para multiusuário/OIDC (`PD-028`) e recursos de colaboração.
- Relatórios/exportações adicionais, desde que derivados apenas de regras confirmadas.
- Testes de mutação e endurecimento adicional de observabilidade/segurança.

---
## 11. Consolidação da promoção na importação

A tabela abaixo mostra a contagem de registros de domínio promovidos por fase e o cenário que a valida. Não incluem `importacoes_excel` (1 job), `importacoes_staging`, `importacoes_alertas` nem `disciplinas_alias` (tabela de apoio criada na Fase 2), que ficam fora do total de 1.785 registros de domínio.

| Fase | Tabelas promovidas | Registros | Acumulado de domínio | Validação |
|---|---|---:|---:|---|
| 2 | `disciplinas` (10), `snapshots_raio_x` (1), `itens_raio_x` (174) | 185 | 185 | `TE-18`..`TE-23`, parte de `TE-24`; `disciplinas_alias` fora do total |
| 3 | `topicos_programaticos` (77), `desempenhos_topico` (77), `topicos_revisoes` (385), `registros_horas_semanal` (67), `registros_horas_dia` (469) | 1.075 | 1.260 | `TE-08`..`TE-14` |
| 4 | `simulados` (17), `simulados_resultados` (220), `checklists_revisao_simulado` (1), `checklist_revisao_itens` (107) | 345 | 1.605 | `TE-01`..`TE-05`, `TE-31` |
| 5 | `planos_estudo_semanal` (1), `planos_metas_dia` (7), `planos_blocos_horario` (44), `planos_blocos_foco` (7), `estrategias_questoes` (2), `estrategias_grupos` (3), `estrategias_itens` (15) | 79 | 1.684 | `TE-06`, `TE-07`, `TE-11` |
| 6 | `progressos_leitura_pdf` (1), `progressos_leitura_pdf_itens` (12), `materiais_estudo` (1), `analises_materia` (3), `registros_aula` (84) | 101 | **1.785** | `TE-15`..`TE-17`, `TE-24`, `TE-26`..`TE-30` |

**Conferência final (Fase 6):** 237 (simulados + resultados) + 79 (plano, metas, blocos, blocos de foco, estratégias, grupos e itens) + 549 (disciplinas, tópicos, desempenhos e revisões) + 536 (semanas e dias) + 13 (progresso e itens de PDF) + 1 (material) + 3 (análises) + 175 (snapshot e itens do Raio X) + 84 (aulas) + 108 (checklist e itens) = **1.785**. Incluindo o job em `importacoes_excel`, o total é **1.786 registros**.

Totais globais que devem conferir no `confirmar` ao final da Fase 6: simulados `17`/resultados `220`; horas `5.880.420 s`; PDFs `147`/`45` (pendentes importados `91`, reais `102`); Raio X `6.350` questões; aulas `1.278.000 s`/`418`/`99`/`−882.000 s`; checklist `107` itens/`43` status.

---

## 12. Matriz de rastreabilidade — fase × módulo × UC × RN × endpoint × tela × teste

| Fase | Módulo | UC | Regras | Endpoints principais | Telas | Testes | Pendências |
|---|---|---|---|---|---|---|---|
| 1 | Transversal | — | `RN-CT-04` (validações propostas) | `/health/live`, `/health/ready`; auth conforme `PD-028` | Shell + `S02` placeholder | Infraestrutura de `TE-32`; smoke E2E | `PD-028`, `PD-029` |
| 2 | `M01` | `UC-01` | `RN-CT-01`..`RN-CT-04` | `/api/v1/importacoes/excel`, `/api/v1/importacoes` (+ `/{id}`, `/alertas`, `/pre-visualizacao`, `/confirmar`, `/cancelar`, `/reprocessar` opcional) | `S01`, `S14` | `TE-22`, `TE-23`, `TE-25` (parte), `TE-24` (parcial) | `PD-027`, `PD-030` |
| 2 | `M07` | `UC-12` | `RN-RX-01`..`RN-RX-04` | `/api/v1/raio-x-pf/snapshots` (+ `/{id}`, `/{id}/resumo`, `/{id}/itens[...]`) | `S10` | `TE-18`..`TE-21` | `PD-021`, `PD-022` |
| 3 | `M02` | `UC-02`, `UC-03`, `UC-04` | `RN-GE-01`..`RN-GE-06`, `RN-PE-04` | `/api/v1/disciplinas` (+ aliases), `/api/v1/topicos` (+ `/{id}`, `/desempenho`, `/revisoes`), `/api/v1/disciplinas/{id}/topicos` | `S03` | `TE-08`..`TE-10` | `PD-012`..`PD-015` |
| 3 | `M04` | `UC-06` | `RN-CH-01`..`RN-CH-05` | `/api/v1/controle-horas/semanas` (+ `/{id}`), `/api/v1/controle-horas/resumo` | `S06` | `TE-11` (parcial), `TE-12`..`TE-14` | `PD-006`, `PD-007`, `PD-016` |
| 4 | `M05` | `UC-07`, `UC-08` | `RN-AF-01`..`RN-AF-07` | `/api/v1/simulados` (+ `/{id}`, `/resultados`, `/{id}/resultados`, `/{id}/grafico`) | `S07`, `S08` | `TE-01`..`TE-05` | `PD-001`..`PD-005` |
| 4 | `M06` | `UC-14` | `RN-AS-01`..`RN-AS-03` | `/api/v1/checklists-revisao-simulado` (+ `/{id}`, `/{id}/itens`, `/itens/{id}`, `/{id}/resumo`) | `S09` | `TE-31` | `PD-025`, `PD-026` |
| 5 | `M03` | `UC-05`, `UC-16` | `RN-PE-01`..`RN-PE-09`; integração `RN-CH-01` | `/api/v1/planos-estudo` (+ `/{id}`, `/metas-diarias`, `/blocos`, `/blocos-foco`, `/publicar`); `/api/v1/estrategias-questoes` (+ `/{id}`, `/grupos`, `/itens`, `/ativar`) | `S04`, `S05` | `TE-06`, `TE-07`; fecha `TE-11` | `PD-006`, `PD-008`..`PD-011` |
| 6 | `M08` | `UC-09`, `UC-10`, `UC-11` | `RN-ME-01`, `RN-RP-01`..`RN-RP-03`, `RN-AM-01` | `/api/v1/materiais-estudo`; `/api/v1/progresso-pdfs` (+ `/{id}`, `/itens[...]`, `/{id}/resumo`); `/api/v1/analises-materias` | `S11`, `S12`, `S13` | `TE-15`..`TE-17`, `TE-26`, `TE-27` | `PD-017`..`PD-020` |
| 6 | `M09` | `UC-13` | `RN-AA-01`..`RN-AA-06` | `/api/v1/registros-aula` (+ `/{id}`) | `S15` | `TE-28`..`TE-30`; fecha `TE-24` | `PD-023`, `PD-024` |
| 7 | `M10` | `UC-15` | Regras dos módulos de origem; `RN-CT-01`..`RN-CT-04` | `/api/v1/dashboard/resumo` | `S02` | `TE-32`; E2E completo | `PD-029`; avisos das pendências abertas |

**Cobertura da matriz:** 10/10 módulos, 16/16 casos de uso (`UC-01`..`UC-16`), 49/49 regras (`RN`) e 32/32 cenários (`TE-01`..`TE-32`) estão associados a uma fase. A correspondência detalhada regra → teste está em `PLANO-DE-TESTES-EQUIVALENCIA.md` §6; a correspondência caso de uso → endpoint → teste está em `CASOS-DE-USO.md` §4 e `CONTRATOS-API.md` §4.

---

## 13. Marcos de entrega (milestones)

| Marco | Fase | Critério de aceite resumido | Evidência mínima |
|---|---|---|---|
| `M0 — Baseline decidido` | 0 | 12 decisões bloqueantes registradas; golden `G-01`..`G-10` congelados; ADRs iniciais | PRs documentais + script de baseline + hash revalidado |
| `M1 — Walking skeleton` | 1 | Solução, banco, CI, observabilidade, shell Angular, `DESIGN.md`, PWA base | CI verde + build Angular + health checks + smoke E2E |
| `M2 — Importação + Raio X` | 2 | Upload/prévia/alertas/confirmar/cancelar; 10 disciplinas, 174 itens, 6.350 questões; telas `S01`, `S14`, `S10` | `TE-18`..`TE-23`, `TE-25` (parte) verdes; demo do fluxo |
| `M3 — Tópicos + Horas` | 3 | 77 tópicos, 77 desempenhos, 385 revisões; 67 semanas, 469 dias, totais e resumo | `TE-08`..`TE-10`, `TE-12`..`TE-14` verdes; `TE-11` parcial documentado |
| `M4 — Simulados + Checklist` | 4 | 17 simulados/220 resultados; 107 itens/43 status; gráficos próprios | `TE-01`..`TE-05`, `TE-31` verdes |
| `M5 — Plano + Estratégia` | 5 | 42h × 67h expostos; 7 blocos de foco; estratégias 120 e 108 independentes; integração de meta | `TE-06`, `TE-07`, `TE-11` verdes |
| `M6 — M08 + M09 + importação completa` | 6 | PDFs, materiais, análises, 84 aulas; `confirmar` promove 1.785 registros de domínio | `TE-15`..`TE-17`, `TE-24`, `TE-26`..`TE-30` verdes |
| `M7 — MVP` | 7 | Dashboard 7 seções; PWA instalável; E2E completo; 32/32 `TE` verdes; nenhuma bloqueante aberta | Relatório de rastreabilidade + release aprovado |

**Regra de avanço:** um marco só é considerado concluído quando todos os critérios de aceite da fase e o portão de saída correspondente estão marcados, com evidência anexada ao PR/release. Fases posteriores podem iniciar em paralelo somente após o marco anterior que fornece sua dependência (por exemplo, a Fase 3 depende do marco `M2`).

---

## 14. Governança, qualidade e gestão de mudanças

### 14.1 Papéis (proposta mínima)

| Papel | Responsabilidade |
|---|---|
| Product Owner / usuário decisor | Resolver `PD`s, priorizar backlog, aceitar fases |
| Tech Lead / arquiteto | Guardar arquitetura, ADRs, revisão de código e contrato OpenAPI |
| Desenvolvedores full-stack | Implementar domínio, API, frontend e testes da fase |
| QA / testes | Manter golden, cenários `TE`, E2E, acessibilidade e evidências de aceite |
| Operações (pode acumular) | CI/CD, ambientes, backup/restauração, observabilidade |

### 14.2 Definition of Ready (história pronta)

- Vinculada a `Mxx`, `UC-xx`, `RN-xx` e `TE-xx` (quando aplicável) e sem `PD` bloqueante aberta para o escopo.
- Critérios de aceite verificáveis e contrato de API/modelo de dados acordados.
- Dependências de fases anteriores atendidas e dados/fixtures disponíveis.
- Impacto em UI documentado em `docs/DESIGN.md` (quando houver tela).

### 14.3 Definition of Done (entrega de fase)

- Código revisado e integrado à branch principal; build sem warnings; lint/formatação aplicados.
- Testes unitários, de integração, contrato e E2E da fase verdes no CI, com `Trait("TE", "TE-xx")` nos cenários de equivalência.
- Migrations versionadas e testadas em banco limpo; OpenAPI atualizado e validado.
- Tela responsiva e acessível (AA), com estados vazio/carregando/erro e avisos de pendência.
- Logs/observabilidade e segurança revisados; nenhum segredo no repositório.
- Documentação atualizada (incluindo `PENDENCIAS-E-DUVIDAS.md` se houver decisão) e hash do `.xlsx` inalterado.
- Demo/aceite registrado com o usuário ou PO.

### 14.4 Gestão de decisões e mudanças

1. Toda decisão sobre `PD-xxx` segue o procedimento de `PENDENCIAS-E-DUVIDAS.md` §5 e é registrada em §6 (data, responsável, opção, impacto).
2. Mudanças de escopo entram como novo item de backlog ou nova pendência; não alteram silenciosamente regras confirmadas.
3. Se o `.xlsx` for substituído por uma versão corrigida (decisão explícita), ele entra como **nova versão** com novo hash, novos golden e registro histórico; a versão anterior não é sobrescrita.
4. Alteração de contrato de API segue versionamento em `CONTRATOS-API.md` §7; quebra de contrato exige nova versão ou negociação explícita.

### 14.5 Estratégia de branches, CI e releases

- Trunk-based development com branches curtas por história e PR obrigatório com revisão; commits pequenos e descritivos.
- CI em cada PR: build backend/frontend, testes unitários, integração com PostgreSQL, contrato OpenAPI, hash/golden, E2E smoke; E2E completo em pipeline noturno e antes de release.
- Migrations aplicadas em passo controlado; rollback documentado; nunca alterar schema manualmente.
- Releases marcadas por marco (`M0`..`M7`), com notas de release e evidências de aceite; deploy em homologação antes de produção.
- Feature flags apenas quando necessária para desacoplar entrega de UI e backend; evitam-se flags permanentes.

---

## 15. Riscos consolidados do programa

| # | Risco | Probabilidade | Impacto | Fases afetadas | Mitigação |
|---|---|---|---|---|---|
| R1 | Decisões bloqueantes atrasadas ou inconsistentes | Média | Alto | 0–7 | Gate por fase; fechar as 12 na Fase 0; registrar decisão e atualizar docs/testes |
| R2 | Fidelidade ao Excel vs. erros/ambiguidades (`#DIV/0!`, CFs inválidas, `H11`, `D13=0`) | Alta | Alto | 2–6 | Equivalência por `TE`, avisos de pendência explícitos, preservação de snapshots históricos |
| R3 | Cache do Excel mudar ao reabrir (`fullCalcOnLoad`) | Média | Alto | 0, 2–6 | Baseline em cache congelado em golden; arquivo nunca reaberto/salvo; verificação de hash no CI |
| R4 | Interpretação divergente entre abas (disciplinas/grafias) | Alta | Médio | 2–6 | Catálogo canônico e aliases (`PD-027`), sugestão sem reescrita, `disciplinaId` opcional |
| R5 | Importação parcial ou duplicada | Média | Alto | 2–6 | Transação única, `Idempotency-Key`, hash, rollback testado, contagem `TE-24` |
| R6 | Dados incompletos/estáticos nas abas 6–8 | Alta | Médio | 5–6 | Escopo mínimo evidenciado; preservar `null`/texto; documentar `PD-010`/`PD-020` |
| R7 | Escopo de autenticação/offline maior que o MVP | Média | Médio | 1–7 | Decidir `PD-028`/`PD-029` cedo; single-user e PWA sem escrita offline como opções de menor custo |
| R8 | Complexidade de UI (muitas tabelas, gráficos, avisos) | Média | Médio | 2–7 | Design system na Fase 1; componentes reutilizáveis; validação de responsividade/acessibilidade por fase |
| R9 | Desempenho do dashboard/consultas | Baixa | Médio | 7 | Consultas agregadas sem N+1, índices, teste de performance com a carga inicial |
| R10 | PWA com cache obsoleto ou exposição de dados | Média | Médio | 1, 7 | Cache só de shell/estáticos, versionamento e prompt de atualização, testes de update |
| R11 | Arredondamento e precisão numérica | Média | Médio | 1–7 | `decimal`/`numeric`, half-up documentado, tolerâncias explícitas no plano de testes |
| R12 | Ambiente de CI sem PostgreSQL/Testcontainers | Baixa | Médio | 1–7 | Serviço PostgreSQL no CI como alternativa; migrações idempotentes |
| R13 | Dependência de bibliotecas (`.xlsx`, gráficos, componentes) | Média | Baixo | 1, 2, 4 | Spike/ADR na fase; licença e compatibilidade verificadas; isolamento por interface |

---

## 16. Checklist de aceite deste roadmap

- [x] Fases 0–7 definidas com objetivo, escopo, decisões-gate, entregáveis, critérios de aceite e riscos.
- [x] As 12 pendências bloqueantes estão mapeadas para portões de decisão e fases.
- [x] Cada fase está alinhada à matriz de módulos (`M01`..`M10`), casos de uso (`UC-01`..`UC-16`), regras (`RN`), endpoints de `CONTRATOS-API.md`, telas de `ESPECIFICACAO-FUNCIONAL.md` e cenários `TE-01`..`TE-32`.
- [x] Plano de promoção incremental da importação fecha exatamente 1.785 registros de domínio na Fase 6 (1.786 com o job).
- [x] Dependências críticas entre fases estão explícitas (importação → módulos; `M03` → `TE-11`; módulos → dashboard).
- [x] Governança, Definition of Ready/Done, gestão de decisões, riscos e backlog pós-MVP documentados.
- [x] Nenhum código, estrutura de projeto, migration, endpoint ou tela foi criado nesta etapa; o `.xlsx` original permanece intocado.

---

## 17. Próxima etapa recomendada

1. **Executar a Fase 0:** agendar a sessão de decisão das 12 pendências bloqueantes (`PD-006`, `PD-007`, `PD-008`, `PD-009`, `PD-012`, `PD-017`, `PD-018`, `PD-023`, `PD-025`, `PD-027`, `PD-028`, `PD-030`), usando as opções e recomendações não vinculantes de `PENDENCIAS-E-DUVIDAS.md`. Começar pelas que destravam a Fase 1 e a Fase 2: `PD-028`, `PD-030`, `PD-027`, `PD-021` e `PD-022`.
2. **Congelar o baseline:** materializar `fixtures/golden/G-01..G-10` e o script de verificação de hash/golden, sem reabrir ou salvar o `.xlsx`.
3. **Revalidar versões e ADRs iniciais:** biblioteca `.xlsx`, estratégia de identidade, baseline cache × recálculo e escopo de PWA/offline.
4. **Iniciar a Fase 1 somente após o portão de saída da Fase 0**, criando a solução, o pipeline de CI, o `docs/DESIGN.md` e o shell Angular/PWA; em seguida, seguir para a Fase 2 (`M01` + `M07`).

> Enquanto a Fase 0 não for concluída, nenhum código de produção deve ser iniciado: as decisões pendentes alteram modelo de dados, contratos de API, cálculos e testes de equivalência, e implementá-las antes da decisão significaria escolher regras de negócio sem evidência.
