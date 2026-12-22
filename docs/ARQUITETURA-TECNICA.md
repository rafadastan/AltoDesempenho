# Arquitetura Técnica

**Sistema:** Alto Desempenho Concursos (`StudySystem`)  
**Escopo:** arquitetura-alvo documentada; nenhum projeto, código, migration ou configuração foi criado nesta etapa.  
**Documentos relacionados:** `MODELAGEM-DDD.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API.md`, `CONTRATOS-API-AUTH.md`, `ROADMAP-IMPLEMENTACAO.md`  
**Fase 0 (21/12/2026):** arquitetura atualizada com as 13 decisões — SaaS multiusuário com isolamento por `usuario_id` (`PD-028`), autenticação local + OTP + Google/Apple, PWA instalável sem escrita offline (`PD-029`), importação idempotente por hash SHA-256 com cache como baseline (`PD-030`) e decisões de domínio correlatas.

---

## 1. Tecnologias e versões

As versões foram verificadas em documentação oficial em **21/12/2026**. A implementação deve revalidar a versão estável no momento em que for iniciada e fixar as versões em arquivo central de dependências.

| Camada | Tecnologia | Versão de referência | Observação |
|---|---|---|---|
| Backend | C# / .NET | **.NET 10 LTS** (último patch de referência: 10.0.12; SDK 10.0.401) | Skill recomenda .NET 10 LTS; suporte até 14/11/2028. O .NET 11 é STS e só deve ser adotado com autorização e justificativa (não é a escolha inicial). |
| API | ASP.NET Core Web API | 10.x | Controllers ou endpoints versionados; ProblemDetails; OpenAPI. |
| ORM | Entity Framework Core | 10.x | Provedor Npgsql compatível com .NET 10; versões fixadas na implementação. |
| Validação | FluentValidation | compatível com .NET 10 | Validações de comandos/DTOs; complementa invariantes de domínio. |
| Documentação de API | OpenAPI | 3.1 | Geração a partir dos endpoints; UI de documentação a definir. |
| Banco | PostgreSQL | 16+ (versão estável suportada) | `numeric`, `jsonb`, `time`, `date`, constraints e índices. |
| Frontend | Angular | **22.x** (ativo desde 03/06/2026) | Angular 21 em LTS; Angular 22 é a versão ativa mais recente na data de referência. |
| Frontend | Node.js | `^22.22.3` \|\| `^24.15.0` \|\| `^26.0.0` | Requisito do Angular 22.x (documentação oficial de compatibilidade). |
| Frontend | TypeScript | `>=6.0.0 <6.1.0` | Requisito do Angular 22.x. |
| Frontend | RxJS | `^6.5.3` \|\| `^7.4.0` | Compatível com Angular 22.x. |
| Frontend | Angular CLI | 22.x | Mesma linha do framework. |
| UI | SCSS; biblioteca acessível compatível | — | Angular Material/CDK ou alternativa equivalente; decisão na implementação, priorizando acessibilidade. |
| PWA | `@angular/pwa` / `@angular/service-worker` | compatível com Angular 22 | `ng add @angular/pwa`; service worker via `provideServiceWorker`. |
| Mobile | Capacitor | versão estável compatível | Avaliado para WebView/wrapper; não faz parte do MVP nativo. |
| Testes backend | xUnit + FluentAssertions + Testcontainers (opcional) | compatíveis | Testes unitários, integração com PostgreSQL real e API. |
| Testes frontend | TestBed + Jasmine/Karma (ou runner suportado) + Playwright | compatíveis | Unitários de componentes/serviços e E2E. |
| Importação | Biblioteca .NET para `.xlsx` (ex.: ClosedXML ou OpenXML SDK) | decisão na implementação | Deve ler sem executar macros; validar licença/compatibilidade antes de adotar. |
| Autenticação | ASP.NET Core Identity / PasswordHasher + JWT Bearer | 10.x | Hash de senha (PBKDF2/Argon2id), emissão/validação de JWT de acesso (1h) e refresh token rotativo persistido como hash; `PD-028`. |
| Login social | OAuth 2.0 / OIDC — Google e Apple | bibliotecas compatíveis com .NET 10 | Validação de `idToken` Google (`Google.Apis.Auth`) e `identityToken` Apple via JWKS (`https://appleid.apple.com/auth/keys`); vínculo em `usuarios_logins_externos`. |
| E-mail transacional | SMTP ou provedor transacional (ex.: SendGrid/Postmark/SES) | configuração por ambiente | Envio de OTP de 6 dígitos e eventos de conta; remetente verificado; OTP nunca é registrado em log. |
| Isolamento de dados | EF Core Global Query Filter + PostgreSQL RLS | — | `usuario_id` obrigatório em todas as tabelas de domínio; `SET LOCAL app.usuario_id` por transação; `PD-028`. |

**Fontes oficiais consultadas:**

- Angular — versões ativas e compatibilidade: `https://angular.dev/reference/releases` e `https://angular.dev/reference/versions` (Angular 22.x ativo; requisitos de Node/TypeScript/RxJS acima).
- Angular — PWA/service worker: `https://angular.dev/ecosystem/service-workers/getting-started` e `https://angular.dev/cli/add`.
- .NET — versões suportadas e lifecycle: documentação oficial `dotnet/docs` (`releases-and-support.md`), consultada em 21/12/2026.

> Observação: o Angular 22 tem suporte ativo até 2027-06 e LTS até 2028-06; o Angular 21 está em LTS até 2027-06. Não usar versões fora de suporte.

---

## 2. Visão geral da arquitetura

```mermaid
flowchart TB
    subgraph Client["Cliente (Angular 22 / PWA)"]
        UI[Components standalone + Signals]
        APP[Application facades / use case services]
        HTTP[HTTP adapters / API client]
        UI --> APP --> HTTP
    end

    subgraph API["StudySystem.API (ASP.NET Core 10)"]
        EP[Controllers/Endpoints v1]
        AUTH[Auth endpoints /api/v1/auth/*]
        MW[Middleware: ProblemDetails, JWT Bearer, correlation, rate limit, CORS]
        EP --> MW
        AUTH --> MW
    end

    subgraph APP["StudySystem.Application"]
        UC[Casos de uso: Commands/Queries/Handlers]
        VAL[FluentValidation]
        DTO[DTOs / Validators]
        AUTHUC[Casos de uso de IdentidadeAcesso]
        UC --> VAL
        UC --> DTO
        AUTHUC --> VAL
        AUTHUC --> DTO
    end

    subgraph DOM["StudySystem.Domain"]
        AGG[Aggregates / Entities / VOs]
        DS[Domain Services / Events]
        REPO[Repository interfaces]
        AGG --> DS
    end

    subgraph INFRA["StudySystem.Infrastructure"]
        EF[EF Core DbContext / Global Query Filter / Configurations]
        REPOIMPL[Repository implementations]
        IMP[Importador Excel / ACL]
        MAIL[Adapter de e-mail transacional]
        OIDC[Validadores OIDC Google/Apple]
        MIG[Migrations + políticas RLS]
    end

    PG[(PostgreSQL\nRLS por usuario_id)]
    FILES[(Arquivo .xlsx original\nsomente leitura)]
    SMTP[(Provedor de e-mail\ntransacional)]
    IDPS[(Google / Apple OIDC)]

    HTTP -->|HTTPS/JSON + Bearer| EP
    HTTP -->|HTTPS/JSON público| AUTH
    EP --> UC
    AUTH --> AUTHUC
    UC --> AGG
    UC --> REPO
    AUTHUC --> AGG
    AUTHUC --> REPO
    REPOIMPL -.implementa.-> REPO
    REPOIMPL --> EF --> PG
    IMP --> FILES
    UC --> IMP
    AUTHUC --> MAIL --> SMTP
    AUTHUC --> OIDC --> IDPS
```

### 2.1 Princípios

- **DDD + Clean Architecture:** regras de negócio no domínio, sem dependência de EF Core, ASP.NET Core ou Angular.
- **Casos de uso explícitos:** comandos e consultas separados; nenhuma entidade de domínio é exposta na API.
- **Fronteiras transacionais:** cada comando altera um aggregate root por transação; operações que cruzam aggregates usam serviços de aplicação e transações explícitas.
- **Contrato primeiro:** DTOs e OpenAPI documentados antes do frontend; ProblemDetails para erros.
- **Simplicidade:** sem microserviços, message broker ou CQRS com banco separado no MVP; um único backend modular por bounded context e um único banco PostgreSQL.
- **Rastreabilidade:** toda regra implementada referencia `RN-xxx`; toda decisão pendente em aberto referencia `PD-xxx` (as 13 decididas na Fase 0 estão refletidas nos documentos e testes); todo cálculo tem teste de equivalência.
- **Multi-tenancy por padrão (`PD-028`):** toda entidade de domínio possui `usuario_id`; a autenticação é delegada ao módulo `M00 / IdentidadeAcesso`; nenhum dado trafega entre contas.

---

## 3. Estrutura do repositório (prevista)

```text
C:\projetos\AltoDesempenhoConcursos\
├── docs/
│   ├── PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx      # fonte intocada
│   ├── ANALISE-COMPLETA-EXCEL.md
│   ├── REGRAS-DE-NEGOCIO.md
│   ├── CONTRATOS-API-AUTH.md                      # contrato de M00 / Auth
│   ├── ... (demais documentos desta etapa)
├── src/
│   ├── StudySystem.Domain/
│   │   ├── Identity/                             # Usuario, OTP, RefreshToken, VinculoLoginExterno
│   │   ├── Aggregates/
│   │   ├── Entities/
│   │   ├── ValueObjects/
│   │   ├── DomainServices/
│   │   ├── DomainEvents/
│   │   ├── Repositories/
│   │   ├── Exceptions/
│   │   └── Specifications/
│   ├── StudySystem.Application/
│   │   ├── UseCases/
│   │   ├── Commands/
│   │   ├── Queries/
│   │   ├── Handlers/
│   │   ├── DTOs/
│   │   ├── Validators/
│   │   ├── Interfaces/
│   │   └── Behaviors/
│   ├── StudySystem.Infrastructure/
│   │   ├── Identity/                             # PasswordHasher, JWT, OTP, OIDC Google/Apple, e-mail
│   │   ├── Persistence/
│   │   ├── Repositories/
│   │   ├── Configurations/
│   │   ├── Migrations/
│   │   ├── Import/
│   │   └── DependencyInjection/
│   ├── StudySystem.API/
│   │   ├── Controllers/ (ou Endpoints/)
│   │   ├── Middleware/
│   │   ├── Filters/
│   │   ├── Authentication/
│   │   ├── Configuration/
│   │   └── Program.cs
│   └── StudySystem.Tests/
├── apps/
│   └── study-system-web/
│       ├── src/
│       │   ├── app/
│       │   │   ├── core/                         # interceptor Bearer/refresh, guards de rota, auth store
│       │   │   ├── shared/
│       │   │   └── features/                     # inclui autenticacao/ (S16)
│       │   ├── environments/
│       │   └── main.ts
│       ├── public/
│       ├── angular.json
│       └── package.json
├── tests/ (E2E Playwright, fixtures de equivalência)
├── scripts/
├── docker/
├── docker-compose.yml
├── StudySystem.sln
├── Directory.Packages.props
└── README.md
```

A estrutura é uma previsão; será criada apenas na fase de implementação. Nenhuma pasta `src/` ou `apps/` foi criada nesta etapa.

---

## 4. Backend

### 4.1 Camadas e dependências

- **Domain:** aggregates, entidades, value objects, domain services, eventos, exceções, interfaces de repositório. Não referencia pacotes de infraestrutura.
- **Application:** casos de uso, DTOs, validadores, interfaces de serviços (ex.: `IImportadorExcel`, `IRelogio`), behaviors de validação/log. Referencia Domain.
- **Infrastructure:** EF Core, configurações de mapeamento, repositórios, importador `.xlsx`, ACL de importação, DI. Referencia Application/Domain.
- **API:** composição, autenticação/autorização, versionamento, ProblemDetails, Swagger/OpenAPI, CORS, rate limiting, health checks. Referencia Application/Infrastructure.

### 4.2 Bounded contexts no código

Namespaces/pastas por contexto dentro de Domain/Application (ex.: `IdentidadeAcesso`, `Planejamento`, `Acompanhamento`, `Avaliacao`, `ConteudoProgramatico`, `MateriaisLeitura`, `Importacao`). Cada contexto possui seus aggregates, repositórios e serviços; integrações usam IDs e DTOs públicos, não navegação direta entre aggregates. `IdentidadeAcesso` fornece `UsuarioId` (tenant) a todos os contextos via token autenticado.

### 4.3 Persistência e transações

- Um `StudySystemDbContext` com `DbSet`s por aggregate, mapeamentos Fluent API em `Configurations/` e migrations versionadas em `Migrations/`.
- Repositórios retornam aggregates completos; consultas de leitura usam projeções `AsNoTracking()` para evitar N+1.
- Comandos que alteram mais de uma tabela do mesmo aggregate usam transação única; importação usa transação única para promoção e rollback completo em falha.
- Concorrência otimista em aggregates editáveis (token de concorrência baseado em `xmin` do PostgreSQL ou coluna `atualizado_em`/`versao`).
- Exclusão lógica (`ativo`/`excluido_em`) em catálogos e entidades com histórico; nunca apagar dados importados silenciosamente.
- Datas/horas: `date`/`time` para data e faixa horária; durações em segundos/minutos (evitar `time` do PostgreSQL para somas de mais de 24h). Timestamps em UTC; respostas em ISO 8601.
- **Isolamento multi-tenant (`PD-028`):** todas as tabelas de domínio têm `usuario_id` (`uuid not null`, FK `usuarios.id`) e índices únicos compostos com `usuario_id`; o `DbContext` aplica Global Query Filter (`HasQueryFilter(e => e.UsuarioId == _currentUser.UsuarioId)`) e cada transação executa `SET LOCAL app.usuario_id = @usuarioId` para as políticas de Row-Level Security. O `usuario_id` vem exclusivamente da claim `sub` do JWT; nunca é aceito do corpo/query. Registro de outro usuário é tratado como inexistente (`404`).

### 4.4 Importação Excel

- Endpoint recebe `.xlsx`, valida extensão, tamanho, assinatura ZIP e ausência de `xl/vbaProject.bin`; nunca executa macros.
- Leitura das 11 abas via biblioteca .NET; cada aba tem um mapeador para staging/tabelas de destino.
- O arquivo original permanece em `docs/` e não é alterado; o upload é armazenado apenas se necessário para auditoria (hash, nome, tamanho), com política de retenção.
- Alertas conhecidos: 27 gráficos com defeito, 20 + 21 + 1 regras de CF, DV não bloqueante, `D13=0`, `H11` 51%, lacuna de 31 semanas, dia 55, linhas residuais etc. (ver `PENDENCIAS-E-DUVIDAS.md`).
- **Decisão `PD-030` (opção A):** valores em cache do Excel são usados como **baseline histórico**; o sistema recalcula os campos derivados pelo domínio e registra alerta de divergência (`tipo = DIVERGENCIA`) quando o recálculo diferir do cache (ex.: `D13 = 0` × `pendentes = 11`), preservando o valor em cache.
- **Idempotência por hash (`PD-030`):** SHA-256 do arquivo é único por usuário (`ux_importacoes_hash` em `(usuario_id, hash_sha256)`); reenvio do mesmo arquivo pelo mesmo usuário retorna `200 OK` com o job existente (`id`, `status`, `hashSha256`) sem criar job nem duplicar dados. Outro usuário pode importar o mesmo arquivo em seu próprio escopo.
- **Promoção transacional (`PD-027`):** na confirmação, dados de domínio + catálogo canônico do usuário (`disciplinas` com as 10 disciplinas e `disciplinas_alias`) são promovidos na mesma transação; falha → rollback total (tabelas de domínio em 0). Não há seed global compartilhado entre contas.
- **Fila de revisão de aliases (`PD-027`):** grafias não reconhecidas pelo catálogo canônico + aliases explícitos são registradas como alertas (`PENDENCIA`/`DIVERGENCIA`) e itens da fila de revisão (`aliases_pendentes`); a importação não é bloqueada e o texto original é preservado.

### 4.5 Tratamento de erros

- `ProblemDetails` (RFC 7807) com `type`, `title`, `status`, `detail`, `instance`, `code`, `errors`, `traceId`.
- Exceções de domínio mapeadas: validação → 400/422; não encontrado → 404; conflito de unicidade/concorrência → 409; regra de negócio → 422; falha inesperada → 500 sem vazar stack trace.
- Validação de entrada na Application (FluentValidation) + invariantes no Domain; API não confia no frontend.

### 4.6 Autenticação SaaS e isolamento multi-tenant (`PD-028`)

- **Módulo:** `M00 / IdentidadeAcesso`, com endpoints em `/api/v1/auth/*` documentados em `CONTRATOS-API-AUTH.md` (`register`, `verify-email`, `resend-verification-code`, `login`, `external/google`, `external/apple`, `refresh`, `logout`).
- **Senhas locais:** validação de política (8..128, letras, número e símbolo); hash com ASP.NET Core Identity `PasswordHasher` (PBKDF2) ou Argon2id; `password_hash` nulo para contas exclusivamente sociais.
- **Confirmação de e-mail por OTP:** código numérico de 6 dígitos via RNG criptográfico, armazenado apenas como hash; expiração de 15 min; máximo de 5 tentativas; uso único; cooldown de 60 s para reenvio (novo código invalida os anteriores não usados); envio por e-mail transacional com adapter desacoplado.
- **Login social (OAuth 2.0/OIDC):** Google (`idToken` validado com chaves públicas; `email_verified = true`) e Apple (`identityToken` validado via JWKS; suporte a e-mails *private relay*); criação ou vínculo de conta de mesmo e-mail; registro em `usuarios_logins_externos` (`provedor`, `provedor_user_id`).
- **Sessão:** JWT de acesso (`expiresIn` 3600 s; claims `sub`, `email`, `userName`, `name`, `email_confirmed`, `jti`, `iss`, `aud`; assinatura RS256 ou HS256 com chave gerenciada por ambiente) + refresh token opaco (≥ 256 bits) persistido como SHA-256, com rotação a cada `POST /refresh`; reutilização de refresh token rotacionado revoga a família; logout revoga o token no banco.
- **Autorização e isolamento:** `[Authorize]` em todos os endpoints de negócio; políticas por papel (`Estudante`; `Importador/Administrador` como papel acumulado); Global Query Filter + RLS; `404` para registro de outro usuário.
- **Proteções:** rate limit por IP/e-mail/conta em login, cadastro, OTP, reenvio e refresh; mensagens que não revelam existência de conta (login genérico; reenvio idêntico para e-mail inexistente); OTP, senha, refresh tokens e chaves nunca aparecem em logs; `X-Correlation-Id` mantido.
- **LGPD:** registro de consentimento no cadastro (`consentimento_lgpd_em`), minimização de dados, retenção definida para tokens/OTP, fluxo de exclusão/anonimização de conta e exportação de dados do titular.
- **Falhas de e-mail:** se o provedor transacional estiver indisponível, o cadastro é mantido e a API retorna `503 ENVIO_EMAIL_INDISPONIVEL` com possibilidade de reenvio posterior.

---

## 5. Frontend Angular

### 5.1 Arquitetura

- **Standalone components**, `provideRouter`, `provideHttpClient` com interceptors funcionais, `provideServiceWorker` em produção.
- **Signals** para estado local/reativo e computed; serviços/fachadas de aplicação para orquestração; RxJS para HTTP/eventos assíncronos.
- **Reactive Forms** com validações tipadas; mensagens de erro acessíveis.
- **SCSS** com tokens de design (cores, espaçamento, tipografia) e componentes reutilizáveis; Angular Material/CDK ou biblioteca equivalente acessível (decisão na implementação).
- **Clean Architecture adaptada:** cada feature contém `domain/` (modelos e portas), `application/` (facades/casos de uso), `infrastructure/` (adapters HTTP) e `presentation/` (páginas/componentes). O componente não chama HTTP diretamente.

### 5.2 Estrutura de features

```text
apps/study-system-web/src/app/
├── core/                 # DI raiz, interceptors, auth, config, error handling, tema
├── shared/               # UI kit, pipes, diretivas, layouts responsivos
└── features/
    ├── autenticacao/       # S16: login, cadastro, confirmação OTP, botões sociais
    ├── dashboard/
    ├── importacao/
    ├── gerenciamento/
    ├── plano-estudo/
    ├── estrategia-questoes/
    ├── controle-horas/
    ├── simulados/
    ├── revisao-simulados/
    ├── raio-x-pf/
    ├── materiais/
    ├── progresso-pdfs/
    ├── analise-materias/
    └── diario-aulas/
```

### 5.3 Rotas e UX

- Lazy loading por feature; rotas públicas `/login`, `/cadastro`, `/confirmar-email` (M00/S16); rota inicial autenticada `/dashboard`. Guards funcionais (`CanActivate`) redirecionam usuário sem sessão para `/login` e preservam `returnUrl`.
- Layout responsivo com navegação lateral colapsável; em mobile, menu inferior/drawer e tabelas com colunas prioritárias ou cartões; menu do usuário com nome/e-mail e logout.
- Estados de carregamento, vazio, erro e “definição pendente” explícitos; nunca ocultar divergências conhecidas (ex.: meta 42h × grade 67h; alerta de `D13` com `pendentesImportado = 0` e `pendentes = 11`).
- PDFs: exibir “Pendentes reais 102/147 (69,39%)” como indicador principal e o KPI legado 56,94% com rótulo explícito; importação: exibir fila de revisão de aliases; estratégias: indicar a versão ativa e permitir ativar outra.
- Acessibilidade: foco visível, labels, contraste, navegação por teclado, `aria-live` para mensagens de erro/sucesso.

### 5.4 Comunicação com API

- Base URL por ambiente (`environment.ts`), versionamento `/api/v1`.
- Interceptor de correlação (`X-Correlation-Id`), interceptor de autenticação que anexa `Authorization: Bearer <accessToken>` nas requisições de negócio, trata `401` com renovação via `POST /api/v1/auth/refresh` (single-flight, evitando múltiplos refreshes concorrentes) e redireciona para `/login` quando a renovação falha; tratamento global de `ProblemDetails` (incluindo `403 EMAIL_NOT_CONFIRMED`, `403 CONTA_BLOQUEADA`, `429 RATE_LIMIT_EXCEEDED` com `Retry-After`).
- Sessão no cliente: tokens armazenados com critério de segurança (sem cache do service worker para respostas de API/autenticação); logout limpa o estado local e chama `POST /api/v1/auth/logout`.
- Sem lógica de negócio duplicada no frontend: cálculos exibidos vêm do backend ou de funções de apresentação puras (formatação); regras críticas centralizadas no domínio. Ações de escrita não são enfileiradas offline (`PD-029`).

---

## 6. PWA, offline e WebView

### 6.1 PWA

- `ng add @angular/pwa` para manifest, ícones, `ngsw-config.json` e registro do service worker; `provideServiceWorker` habilitado somente em produção.
- **`PD-029` decidida (opção A — 21/12/2026):** PWA instalável com shell da aplicação e recursos estáticos em cache; **sem escrita offline no MVP** — operações de escrita exigem conexão com a API SaaS e token válidos; falha de rede exibe erro de UI, sem fila local/outbox. Respostas de API, dados de negócio sensíveis e rotas `/api/v1/*` não são cacheadas pelo service worker (navegação para rotas autenticadas cai no shell e exige sessão).
- Estratégia de atualização: versionamento do app + aviso de nova versão; `SwUpdate` para ativar atualização quando seguro.
- Se no futuro houver escrita offline (opção B/C), definir outbox, idempotência, resolução de conflitos e sincronização — fora do MVP.
- Tokens: preferir armazenamento em memória com refresh via cookie/armazenamento seguro avaliado; nunca cachear tokens/dados pessoais no service worker. Implementação completa na Fase 7 (`TE-38`).

### 6.2 WebView / Capacitor

- Preparação sem app nativo no MVP. Se aprovado, usar Capacitor para empacotar o build Angular e consumir a API por HTTPS.
- Segurança: sem `cleartext`, allowlist de navegação, sem exposição de APIs nativas ao JavaScript além de plugins oficiais necessários, armazenamento seguro de token (quando houver wrapper Capacitor), deep links controlados; a autenticação continua sendo a mesma da API SaaS (`PD-028`).
- Notificações, câmera, arquivos e outros recursos nativos só entram se houver requisito aprovado.
- Distribuição: PWA instalável primeiro; wrapper Capacitor (Android/iOS) em fase posterior, se necessário; mesma lógica no backend/frontend web.

---

## 7. Segurança, qualidade e operação

| Aspecto | Diretriz |
|---|---|
| Autenticação/Autorização (`PD-028`) | Obrigatória em todos os endpoints de negócio: JWT Bearer (1h) + refresh token rotativo (hash no banco), login local com senha forte, OTP de 6 dígitos (15 min, 5 tentativas, cooldown 60 s), Google/Apple via OIDC, logout com revogação, rate limit em auth, bloqueio de conta; isolamento por `usuario_id` (Global Query Filter + RLS); registro de outro usuário → `404`. |
| HTTPS | Obrigatório em produção; HSTS; cookies seguros se houver sessão web. |
| CORS | Restrito às origens do frontend; sem `*` em produção. |
| E-mail transacional | Adapter desacoplado (SMTP/API) com credenciais por ambiente, remetente verificado, timeout/retry e registro sem OTP; falha → `503 ENVIO_EMAIL_INDISPONIVEL` sem perder o cadastro. |
| Rate limit | Limites por IP/e-mail/conta em login, cadastro, OTP, reenvio, refresh e upload; `429 RATE_LIMIT_EXCEEDED` com `Retry-After`. |
| Upload | Limite de tamanho, validação de tipo/assinatura, rejeição de macros, proteção contra zip bomb, análise em memória/stream com limites. |
| Segredos | Variáveis de ambiente/gestão de segredos; nunca versionar. |
| LGPD (`PD-028`) | Dados de estudo são pessoais; minimizar coleta, registrar `consentimento_lgpd_em`, não logar conteúdo sensível/segredos, reter tokens/OTP pelo prazo mínimo e prever exportação/exclusão ou anonimização da conta. |
| Logs/Observabilidade | Logs estruturados com correlation id, health checks `/health/live` e `/health/ready`, métricas de importação e erros. |
| Backup | Backup diário do PostgreSQL e teste periódico de restauração; retenção definida na operação. |
| Migrations | Versionadas, aplicadas em passo controlado no deploy; sem alteração manual de schema. |
| CI/CD | Build, testes unitários, integração, E2E, análise de dependências e migrations; ambientes separados. |
| Deploy | Containers para API e banco (docker-compose em dev/homologação); frontend estático servido por Nginx/CDN; configuração por ambiente. |

---

## 8. Decisões arquiteturais (ADRs resumidas)

| ID | Decisão | Motivo | Consequências |
|---|---|---|---|
| ADR-01 | .NET 10 LTS + ASP.NET Core | Skill e suporte oficial até 11/2028; maturidade. | Não adotar .NET 11 STS sem justificativa. |
| ADR-02 | Angular 22.x + standalone + signals | Versão ativa mais recente na data de referência; stack exigida. | Node/TS/RxJS nas faixas oficiais; revalidar no início da implementação. |
| ADR-03 | PostgreSQL + EF Core | Requisito da skill; constraints e integridade relacional. | Modelo relacional canônico; migrations versionadas. |
| ADR-04 | Monólito modular com DDD + Clean Architecture | Domínio pequeno/médio, simplicidade operacional. | Bounded contexts como módulos, sem microserviços. |
| ADR-05 | Importação com staging + ACL + idempotência por hash SHA-256 **por usuário** (`PD-030`, opção A) | Legado sujo e ambíguo não deve contaminar o domínio; mesmo arquivo não duplica dados. | Cache como baseline histórico + recálculo validado + alertas tipados; hash existente retorna `200` com job existente; catálogo canônico e fila de aliases (`PD-027`) na promoção. |
| ADR-06 | Durações em segundos/minutos; datas/horas separadas | Evitar confusão do `time` do Excel (hora do relógio × duração). | `RegistroHorasDia.Duracao` e `BlocoHorario` tratados de forma distinta. |
| ADR-07 | Erros `#DIV/0!` viram `null`/“Sem dados” | Não propagar erros do Excel como falhas de API. | Divergência intencional documentada nos testes de equivalência. |
| ADR-08 | Snapshots históricos (`PD-006`, `PD-007`, `PD-018`, `PD-030`) | Metas (42h/50h), Raio X, exceções (`H11`, `D13=0`), estratégias e valores em cache não mudam com novas regras. | Campos de snapshot (`metaSemanalSnapshot`, `pendentesImportado`) e alertas informativos/de divergência. |
| ADR-09 | PWA instalável com shell/estáticos em cache, **sem escrita offline** no MVP (`PD-029`, opção A) | Evitar sincronização/conflitos sem requisito; operações exigem conexão. | Sem outbox/fila local; service worker não cacheia API/dados sensíveis; avaliar modo offline depois. |
| ADR-10 | Sem app nativo no MVP; preparar Capacitor | Reduzir custo e duplicação. | Wrapper mobile só após validação da PWA. |
| ADR-11 | SaaS multiusuário com isolamento por `usuario_id` (`PD-028`, opções B + C) | Isolamento estrito entre contas; produto SaaS. | `usuario_id` obrigatório em todas as tabelas de domínio; Global Query Filter + RLS; unicidades por usuário; `404` para registro de terceiro. |
| ADR-12 | Autenticação local + OTP de 6 dígitos + Google/Apple via OAuth 2.0/OIDC (`PD-028`) | Atender login local seguro e social sem acoplamento a um único provedor. | Tabelas `usuarios`, `email_verification_codes`, `refresh_tokens`, `usuarios_logins_externos`; JWT (1h) + refresh rotativo; rate limit; e-mail transacional; `CONTRATOS-API-AUTH.md`. |
| ADR-13 | Estratégias de questões versionadas, uma ativa por vez (`PD-008`, opção C); blocos de foco como itens independentes (`PD-009`, opção C) | Preservar as duas versões históricas sem mesclagem e as 4 disciplinas de foco sem inferência. | `estrategias_questoes` com `versao`/`ativa` e unicidade de ativa por usuário; `planos_blocos_foco` como N itens. |
| ADR-14 | Indicadores de PDFs duplos (`PD-017`): KPI legado 56,94% + Pendentes reais 102/147 (69,39%) principal; `pendentes_importado` preservado (`PD-018`) | Fidelidade ao legado sem esconder a leitura ponderada. | DTO/dashboard expõem ambos os indicadores com rótulos e fonte; `D13=0` preservado e `pendentes=11` calculado com alerta. |

---

## 9. Riscos arquiteturais

1. **Pendências abertas remanescentes** (`PD-001`..`PD-005`, `PD-010`, `PD-011`, `PD-013`..`PD-016`, `PD-019`..`PD-022`, `PD-024`, `PD-026`) podem causar retrabalho localizado se a fase correspondente começar antes da decisão; todas têm prazo indicado na fase (`PENDENCIAS-E-DUVIDAS.md` §2.2) e não bloqueiam a Fase 1.
2. **Isolamento multi-tenant (`PD-028`):** falha em Global Query Filter, RLS ou em testes de vazamento entre usuários é risco crítico de segurança/dados; mitigado por `TE-37`, revisão de configurações EF Core, políticas RLS testadas em PostgreSQL real e proibição de `usuarioId` vindo do cliente.
3. **Autenticação/OIDC (`PD-028`):** configuração incorreta de validação de tokens Google/Apple (audiência, emissor, expiração, JWKS), vazamento de OTP/tokens em logs ou abuso de login/OTP; mitigado por rate limit, hash de OTP/refresh tokens, mensagens genéricas e testes `TE-33`..`TE-36`.
4. **E-mail transacional:** indisponibilidade do provedor afeta cadastro/OTP; mitigado por adapter desacoplado, retry, `503 ENVIO_EMAIL_INDISPONIVEL` e reenvio com cooldown.
5. **Equivalência do Excel (`PD-030`):** cache pode mudar com `fullCalcOnLoad`; mitigado por cache como baseline congelado em fixtures versionadas, recálculo validado no domínio e alertas de divergência.
6. **Muitas abas de baixa evidência** (6, 7, 8) podem gerar escopo desnecessário; confirmar se entram no MVP (`PD-020`, aberta).
7. **PWA/mobile (`PD-029`):** manter o escopo explícito “sem escrita offline”; qualquer evolução para outbox/sincronização exige nova decisão e testes próprios.
8. **Nomes divergentes (`PD-027`):** catálogo canônico + aliases explícitos + fila de revisão reduzem duplicidade, mas exigem curadoria do usuário na importação; monitorar itens pendentes na fila.
