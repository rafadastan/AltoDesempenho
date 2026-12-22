# Memória do Projeto — Alto Desempenho Concursos (`StudySystem`)

> Este arquivo é a memória persistente do projeto para agentes e desenvolvedores. Leia antes de qualquer alteração.
> Última atualização: 22/12/2026.

## 1. Visão do produto (decidido em 22/12/2026 — PD-031)

- O sistema é um **software web de estudos para concursos públicos** (controle de estudos, questões, simulados, ciclo de estudos, plano semanal, controle de horas, materiais, revisões, Raio X etc.).
- O arquivo `docs/PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx` foi apenas a **base/referência** do que o usuário fazia no Excel. Ele **não é contrato de fidelidade** e **não deve ser modificado** (fonte histórica; SHA-256 `9B04EFADB6C4049B21CAD2C91B28BAAF13430CE34B1D14127500B6D83598FDCD`).
- **Não haverá importação de Excel no produto.** Nada de `ImportacaoExcel`, staging, alertas de importação, hash de arquivo, idempotência por hash, baseline de cache, fila de aliases vindos de importação ou regras que existam apenas para acomodar a planilha.
- Regras de negócio que existiam **somente** para viabilizar a importação do Excel podem ser **ignoradas, alteradas ou removidas** (ex.: PD-027 como fila de revisão de importação, PD-030, snapshots/cache legados, 13 grafias preservadas por causa da importação, `pendentes_importado`, exceções históricas de células específicas da planilha).
- As regras de **domínio de estudo** (cálculos de rendimento, níveis, controle de horas, registro de aulas, simulados, checklist de revisão, progresso de PDFs, plano de estudo, estratégias de questões, Raio X) continuam válidas como regras do produto, mas podem ser simplificadas/melhoradas quando fizerem sentido para o software web — sempre com decisão registrada.
- O Excel serve como **inspiração funcional**: se algo da planilha não fizer sentido como software web, o software web prevalece.

## 2. Decisões arquiteturais vigentes

- **Stack:** .NET 10 (`net10.0`), ASP.NET Core Web API, EF Core 9 (downgrade temporário; migrar para 10 depois), PostgreSQL, Angular 22 + PWA, xUnit + FluentAssertions.
- **Arquitetura:** DDD + Clean Architecture. Projetos em `study-system/backend/src/`:
  - `StudySystem.Domain` — entidades ricas, value objects, enums, eventos, serviços de domínio, interfaces de repositório.
  - `StudySystem.Application` — DTOs, validadores (FluentValidation), serviços de caso de uso (sem MediatR/CQRS/Event Sourcing).
  - `StudySystem.Infrastructure` — `AppDbContext`, mapeamentos EF Core, repositórios, DI, migrations.
  - `StudySystem.CrossCutting` — JWT, tenant provider, hashing de senha, middleware de exceção, DI transversal.
  - `StudySystem.API` — controllers `/api/v1`, Swagger, `Program.cs`, CORS.
  - `StudySystem.Tests` — testes unitários e de integração (fica em `backend/src/StudySystem.Tests`, **sem** pasta `tests`).
- **Bounded contexts no Domain:** `IdentidadeAcesso`, `ConteudoProgramatico`, `Planejamento`, `Acompanhamento`, `Avaliacao`, `MateriaisLeitura`. (Contexto `Importacao` foi **removido** em 22/12/2026.)
- **Multi-tenant (PD-028):** todas as tabelas de domínio têm `UsuarioId` (tenant) obrigatório; isolamento por Global Query Filter no EF Core + RLS no PostgreSQL; unicidades sempre por usuário; JWT com claim `sub` = `usuario_id`; registro de outro usuário → `404 RECURSO_NAO_ENCONTRADO` (nunca 403).
- **IDs:** `Guid` em todas as entidades.
- **Autenticação:** login local (userName ou e-mail + senha) com confirmação de e-mail por OTP de 6 dígitos (15 min, 5 tentativas, cooldown 60 s), refresh token rotativo com revogação de família, login social Google/Apple previsto; LGPD.
- **PWA:** instalável, shell/estáticos em cache, sem escrita offline no MVP (PD-029).
- **Sem MediatR/CQRS/Event Sourcing** por padrão.

## 3. Regras de domínio relevantes

- Simulados: `EmBranco = Total − Certas − Erradas`; `Rendimento = Certas ÷ Total`; Nível 3 se ≥ 80%, Nível 1 se < 50%, senão Nível 2.
- Controle de horas: percentual = horas cumpridas ÷ meta semanal (snapshot); alerta se < 90%.
- Registro de aula: `Concluido = VideoAula ≥ TotalAula`; `RepoAula = VideoAula − TotalAula`; `Questoes = 0 ⇒ PontosLiquidos = 0`; `Questoes > 0 ⇒ PontosLiquidos` manual opcional.
- Progresso de PDFs: `Pendentes = Total − Lidos`; progresso = `Lidos ÷ Total`.
- Plano de estudo: meta semanal alinhada à soma das metas diárias; blocos de foco são N itens independentes.
- Status em texto livre com até 60 caracteres (preserva grafia; case-sensitive na exibição).
- Disciplinas: catálogo do usuário com normalização para comparação (caixa/acento/espaço) e aliases; pode ser simplificado por ser decisão de produto.

## 4. Diretrizes de execução

- Documentação de referência em `docs/` (histórica; a decisão PD-031 prevalece sobre qualquer regra exclusiva de importação de Excel).
- Não alterar o arquivo `.xlsx` original.
- Novas decisões de produto devem ser registradas em `docs/PENDENCIAS-E-DUVIDAS.md` (§6 — Histórico de decisões) e refletidas aqui quando relevantes.
- Responder ao usuário em português.
- Shell: PowerShell 5.1 (não usar `&&`; usar `;` ou `workdir`).
