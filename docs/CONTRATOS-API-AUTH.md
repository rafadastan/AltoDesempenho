# Contratos de API — Autenticação SaaS (`M00 / Auth`)

**Sistema:** Alto Desempenho Concursos (`StudySystem`)  
**Backend:** ASP.NET Core / .NET 10 LTS  
**Base URL:** `/api/v1/auth`  
**Fase:** Fase 1 — Fundação técnica (`PD-028`, decidida em 21/12/2026)  
**Documentos relacionados:** `CONTRATOS-API.md`, `ESPECIFICACAO-FUNCIONAL.md` (§2 e §14), `MODELO-DE-DADOS.md`, `ARQUITETURA-TECNICA.md`, `CASOS-DE-USO.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md`, `PENDENCIAS-E-DUVIDAS.md`  
**Status:** contrato-alvo documentado; nenhum endpoint foi implementado nesta etapa. Este documento é a versão canônica do contrato de autenticação SaaS referido por `CONTRATOS-API.md` §1.3.

---

## 1. Escopo e decisão (`PD-028`)

O sistema é um **SaaS multiusuário**: cada conta é um tenant isolado e todos os dados de domínio pertencem a exatamente um `usuario_id`. Não existe modo single-user nem dados globais compartilhados entre contas (o catálogo canônico de disciplinas/aliases é copiado/gerido por usuário).

Métodos de acesso decididos:

| Método | Descrição | Confirmação de e-mail |
|---|---|---|
| Login local | `userName` ou `email` + senha | Obrigatória via OTP de 6 dígitos no cadastro local |
| Google | OAuth 2.0 / OIDC (`idToken`) | Considerada confirmada pelo provedor (`email_verified = true`) |
| Apple | Sign in with Apple (`identityToken`) | Considerada confirmada pelo provedor (inclui e-mails *private relay*) |

**Princípios:**

1. **Sem estado de sessão no servidor:** a API é *stateless*; a autenticação usa `Authorization: Bearer <accessToken>` (JWT) e renovação explícita via refresh token rotativo persistido apenas como hash.
2. **Isolamento estrito por usuário:** `usuario_id` é obtido sempre do token (`sub`), nunca de parâmetro enviado pelo cliente. Todas as consultas de domínio aplicam Global Query Filter no EF Core + Row-Level Security (RLS) no PostgreSQL (`MODELO-DE-DADOS.md` §1).
3. **Fidelidade e segurança:** senhas, códigos OTP e refresh tokens nunca são gravados em texto puro, logs ou respostas. Senhas usam hash do ASP.NET Core Identity (PBKDF2) ou Argon2id; OTP e refresh tokens usam hash criptográfico.
4. **ProblemDetails (RFC 7807):** todos os erros seguem o formato de `CONTRATOS-API.md` §1.6, com `code`, `errors[]` e `traceId`; o cabeçalho `X-Correlation-Id` é aceito/ecoado como nos demais recursos.
5. **Contrato JSON:** campos em `camelCase`, pt-BR nas mensagens, códigos estáveis em `UPPER_SNAKE_CASE`.
6. **LGPD:** dados pessoais mínimos (nome, `userName`, e-mail), registro de consentimento no cadastro, direito de exclusão/anonimização da conta e logs sem PII (`ARQUITETURA-TECNICA.md`).

---

## 2. Modelo de dados (referência a `MODELO-DE-DADOS.md`)

As tabelas abaixo são normativas para este contrato; tipos completos, índices e constraints estão em `MODELO-DE-DADOS.md` §4.0.

### 2.1 `usuarios`

| Coluna | Tipo | Restrições | Descrição |
|---|---|---|---|
| `id` | `uuid` | PK | Identificador único do usuário (tenant) |
| `nome` | `varchar(120)` | NOT NULL | Nome de exibição |
| `user_name` | `varchar(60)` | UNIQUE, NOT NULL | Login local (comparação case-insensitive) |
| `email` | `varchar(180)` | UNIQUE, NOT NULL | E-mail principal (comparação case-insensitive) |
| `email_confirmed` | `boolean` | NOT NULL, default `false` | Status de validação do e-mail |
| `password_hash` | `text` | NULL | Hash seguro (nulo para contas exclusivamente sociais) |
| `created_at` | `timestamptz` | NOT NULL, default `now()` | Data de criação (UTC) |
| `updated_at` | `timestamptz` | NOT NULL, default `now()` | Última atualização (UTC) |
| `status` | `varchar(20)` | NOT NULL, default `'PENDENTE'` | `ATIVO`, `PENDENTE`, `BLOQUEADO` |
| `consentimento_lgpd_em` | `timestamptz` | NULL | Data/hora do aceite da política de privacidade no cadastro |

**Transições de status:** cadastro local cria `PENDENTE`; confirmação do OTP promove para `ATIVO`; login social cria diretamente `ATIVO` com `email_confirmed = true`; `BLOQUEADO` é atribuído por administração/segurança e bloqueia login e refresh.

### 2.2 `email_verification_codes`

| Coluna | Tipo | Restrições | Descrição |
|---|---|---|---|
| `id` | `uuid` | PK | Identificador do código |
| `usuario_id` | `uuid` | FK → `usuarios.id` ON DELETE CASCADE, NOT NULL | Usuário dono do código |
| `codigo_hash` | `varchar(128)` | NOT NULL | Hash do código OTP de 6 dígitos |
| `expira_em` | `timestamptz` | NOT NULL | Validade: 15 minutos após a emissão |
| `tentativas` | `int` | NOT NULL, default `0` | Máximo de 5 tentativas antes de invalidar |
| `usado_em` | `timestamptz` | NULL | Preenchido quando validado com sucesso |
| `criado_em` | `timestamptz` | NOT NULL, default `now()` | Emissão do código |

**Regras do OTP:** 6 dígitos numéricos gerados com RNG criptográfico; armazenado apenas como hash; validade **15 min**; máximo **5 tentativas** por código; uso único; cooldown de **60 s** entre reenvios por e-mail; novo reenvio invalida códigos anteriores não usados do mesmo usuário. O código nunca é retornado pela API (apenas enviado por e-mail transacional).

### 2.3 `refresh_tokens`

| Coluna | Tipo | Restrições | Descrição |
|---|---|---|---|
| `id` | `uuid` | PK | Identificador |
| `usuario_id` | `uuid` | FK → `usuarios.id` ON DELETE CASCADE, NOT NULL | Usuário |
| `token_hash` | `varchar(128)` | UNIQUE, NOT NULL | Hash do refresh token (SHA-256) |
| `expira_em` | `timestamptz` | NOT NULL | Expiração (30 dias propostos) |
| `revogado_em` | `timestamptz` | NULL | Preenchido no logout, rotação ou bloqueio |
| `substituido_por_id` | `uuid` | FK → `refresh_tokens.id`, NULL | Encadeia rotação; reutilização de token revogado invalida a família |
| `criado_em` | `timestamptz` | NOT NULL, default `now()` | Emissão (UTC) |

### 2.4 `usuarios_logins_externos`

| Coluna | Tipo | Restrições | Descrição |
|---|---|---|---|
| `id` | `uuid` | PK | Identificador |
| `usuario_id` | `uuid` | FK → `usuarios.id` ON DELETE CASCADE, NOT NULL | Usuário vinculado |
| `provedor` | `varchar(20)` | NOT NULL | `GOOGLE` ou `APPLE` |
| `provedor_user_id` | `varchar(255)` | NOT NULL | `sub` do provedor (Apple ou Google) |
| `email_provedor` | `varchar(180)` | NULL | E-mail retornado pelo provedor (pode ser *private relay* no Apple) |
| `criado_em` | `timestamptz` | NOT NULL, default `now()` | Data do vínculo |
| — | — | UNIQUE (`provedor`, `provedor_user_id`) | Um vínculo por identidade externa |
| — | — | UNIQUE (`usuario_id`, `provedor`) | No máximo um vínculo por provedor por usuário |

**Vínculo de conta:** se já existir usuário com o mesmo e-mail (confirmado) e sem vínculo com o provedor, o login social vincula automaticamente o provedor à conta existente e emite tokens; se o e-mail não existir, cria usuário `ATIVO` com `email_confirmed = true` e `password_hash = NULL`.

---

## 3. Tokens e cabeçalhos

| Item | Contrato |
|---|---|
| `accessToken` | JWT assinado (RS256 ou HS256 com chave gerenciada por ambiente), `exp` = 1h (`expiresIn: 3600`), claims mínimas: `sub` (`usuario_id`), `email`, `userName`, `name`, `email_confirmed`, `jti`, `iss`, `aud`. |
| `refreshToken` | Token opaco aleatório (≥ 256 bits, base64url), entregue uma única vez; o banco guarda apenas `token_hash`. Validade proposta: 30 dias, com **rotação** a cada `POST /refresh`. |
| `Authorization` | `Bearer <accessToken>` obrigatório em todos os endpoints de negócio (`/api/v1/*`, exceto `/health/*` e `/api/v1/auth/*` públicos). |
| `X-Correlation-Id` | Opcional na requisição; ecoado na resposta e presente em logs/`traceId`. |
| `Retry-After` | Presente em `429 RATE_LIMIT_EXCEEDED` (ex.: reenvio de OTP antes do cooldown). |
| Rate limit | `POST /auth/login`, `/auth/register`, `/auth/verify-email`, `/auth/resend-verification-code` e `/auth/external/*` têm limite por IP/e-mail/conta (valores configuráveis; resposta `429 RATE_LIMIT_EXCEEDED`). |

### 3.1 Códigos de erro específicos

| HTTP | `code` | Quando |
|---:|---|---|
| 400 | `VALIDACAO_INVALIDA` | Campos ausentes/malformados, senha fora da política, e-mail inválido |
| 401 | `NAO_AUTENTICADO` | Token ausente, expirado, assinatura inválida ou refresh token inválido/expirado/revogado |
| 401 | `CREDENCIAIS_INVALIDAS` | Login local com usuário/e-mail ou senha incorretos (mensagem genérica, sem revelar qual campo) |
| 401 | `TOKEN_EXTERNO_INVALIDO` | `idToken`/`identityToken` inválido, expirado ou com audiência incorreta |
| 403 | `EMAIL_NOT_CONFIRMED` | Login local com `email_confirmed = false`; o frontend redireciona para a tela de OTP |
| 403 | `CONTA_BLOQUEADA` | Usuário com `status = BLOQUEADO` |
| 404 | `RECURSO_NAO_ENCONTRADO` | Identificador inexistente ou pertencente a outro usuário (nunca revelar existência) |
| 409 | `EMAIL_JA_CADASTRADO` | `email` já utilizado (inclui parâmetro `errors`) |
| 409 | `USERNAME_JA_UTILIZADO` | `userName` já utilizado |
| 409 | `CODIGO_OTP_INVALIDO` | Código incorreto (incrementa `tentativas`; consome tentativa também para código expirado/usado) |
| 409 | `CODIGO_OTP_EXPIRADO` | Código com `expira_em` no passado |
| 409 | `CODIGO_OTP_TENTATIVAS_EXCEDIDAS` | `tentativas >= 5`; exige novo reenvio |
| 429 | `RATE_LIMIT_EXCEEDED` | Reenvio de OTP antes de 60 s ou excesso de tentativas de login |
| 503 | `ENVIO_EMAIL_INDISPONIVEL` | Falha no provedor de e-mail transacional (cadastro mantido; usuário pode solicitar reenvio) |

Formato de erro (exemplo):

```json
{
  "type": "https://studysystem.local/problems/email-nao-confirmado",
  "title": "E-mail não confirmado",
  "status": 403,
  "detail": "Confirme o código de 6 dígitos enviado para o seu e-mail.",
  "instance": "/api/v1/auth/login",
  "code": "EMAIL_NOT_CONFIRMED",
  "errors": [],
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
}
```

---

## 4. Endpoints

Resumo (8 endpoints públicos; nenhum exige `Authorization`):

| Método | Rota | Sucesso | Erros principais |
|---|---|---|---|
| POST | `/api/v1/auth/register` | `201 Created` | 400, 409, 429, 503 |
| POST | `/api/v1/auth/verify-email` | `200 OK` | 400, 409 |
| POST | `/api/v1/auth/resend-verification-code` | `204 No Content` | 400, 429, 503 |
| POST | `/api/v1/auth/login` | `200 OK` | 400, 401, 403, 429 |
| POST | `/api/v1/auth/external/google` | `200 OK` | 400, 401 |
| POST | `/api/v1/auth/external/apple` | `200 OK` | 400, 401 |
| POST | `/api/v1/auth/refresh` | `200 OK` | 401 |
| POST | `/api/v1/auth/logout` | `204 No Content` | 400, 401 |

### 4.1 Cadastro local — `POST /api/v1/auth/register`

- **Autenticação:** anônima.
- **Requisição:**

```json
{
  "nome": "João Silva",
  "userName": "joaosilva",
  "email": "joao@exemplo.com",
  "password": "SenhaForte@2026",
  "aceiteLgpd": true
}
```

- **Validações:** `nome` 1..120; `userName` 3..60 (`[A-Za-z0-9._-]`); `email` válido até 180; `password` 8..128 com letras, número e símbolo (política configurável); `aceiteLgpd` obrigatório.
- **Regras:** valida unicidade de `email` e `userName` (case-insensitive); cria o usuário com `status = PENDENTE` e `email_confirmed = false`; gera OTP de **6 dígitos**, salva o hash em `email_verification_codes` (expiração de **15 min**, `tentativas = 0`) e envia por e-mail transacional; registra `consentimento_lgpd_em`.
- **Resposta (`201 Created`):**

```json
{
  "usuarioId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "userName": "joaosilva",
  "email": "joao@exemplo.com",
  "emailConfirmed": false,
  "status": "PENDENTE",
  "mensagem": "Conta criada. Informe o código de 6 dígitos enviado para o seu e-mail."
}
```

### 4.2 Confirmação de e-mail (OTP) — `POST /api/v1/auth/verify-email`

- **Autenticação:** anônima.
- **Requisição:**

```json
{
  "email": "joao@exemplo.com",
  "codigo": "482910"
}
```

- **Regras:** localiza o código vigente do usuário pelo e-mail; se `tentativas >= 5` → `409 CODIGO_OTP_TENTATIVAS_EXCEDIDAS`; se `expira_em < now()` → `409 CODIGO_OTP_EXPIRADO`; se `usado_em` preenchido ou hash divergente → incrementa `tentativas` e retorna `409 CODIGO_OTP_INVALIDO`; no sucesso, marca `usado_em`, `email_confirmed = true`, `status = ATIVO` (se `PENDENTE`) e retorna tokens (usuário já autenticado).
- **Resposta (`200 OK`):**

```json
{
  "accessToken": "eyJhbGciOi...",
  "refreshToken": "def50200...",
  "tokenType": "Bearer",
  "expiresIn": 3600,
  "usuario": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "nome": "João Silva",
    "userName": "joaosilva",
    "email": "joao@exemplo.com",
    "emailConfirmed": true,
    "status": "ATIVO"
  }
}
```

### 4.3 Reenvio de código OTP — `POST /api/v1/auth/resend-verification-code`

- **Autenticação:** anônima.
- **Requisição:** `{ "email": "joao@exemplo.com" }`
- **Regras:** *rate limit*/cooldown de **60 s** por e-mail (`429 RATE_LIMIT_EXCEEDED` com `Retry-After`); invalida códigos anteriores não utilizados do usuário; gera novo OTP de 6 dígitos (15 min, 5 tentativas) e envia por e-mail. Para e-mail inexistente ou já confirmado, responde `204` sem revelar existência (anti-enumeração), sem enviar e-mail.
- **Resposta:** `204 No Content`.

### 4.4 Login local — `POST /api/v1/auth/login`

- **Autenticação:** anônima.
- **Requisição:**

```json
{
  "login": "joaosilva",
  "password": "SenhaForte@2026"
}
```

- **Regras:** `login` aceita `userName` ou `email`; verifica senha com hash; usuário inexistente ou senha incorreta → `401 CREDENCIAIS_INVALIDAS` (mensagem genérica); `status = BLOQUEADO` → `403 CONTA_BLOQUEADA`; `email_confirmed = false` → `403 EMAIL_NOT_CONFIRMED` (frontend redireciona ao fluxo de OTP, com ação de reenvio); no sucesso, emite `accessToken` + `refreshToken` persistido como hash.
- **Resposta (`200 OK`):**

```json
{
  "accessToken": "eyJhbGciOi...",
  "refreshToken": "def50200...",
  "tokenType": "Bearer",
  "expiresIn": 3600,
  "usuario": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "nome": "João Silva",
    "userName": "joaosilva",
    "email": "joao@exemplo.com",
    "emailConfirmed": true,
    "status": "ATIVO"
  }
}
```

### 4.5 Login social — Google — `POST /api/v1/auth/external/google`

- **Autenticação:** anônima.
- **Requisição:** `{ "idToken": "<google_id_token>" }`
- **Fluxo:** valida assinatura, audiência, emissor e expiração do token com as chaves públicas do Google (`Google.Apis.Auth`); exige `email_verified = true`; extrai `sub`, `email` e `name`. Cria a conta (`ATIVO`, `emailConfirmed = true`, `passwordHash = null`) ou vincula a conta existente de mesmo e-mail; registra vínculo em `usuarios_logins_externos` (`provedor = GOOGLE`); emite `accessToken` + `refreshToken`.
- **Resposta (`200 OK`):** mesmo envelope de sessão de §4.4.
- **Erros:** `401 TOKEN_EXTERNO_INVALIDO`; `403 CONTA_BLOQUEADA`; `409 EMAIL_JA_CADASTRADO` somente quando o vínculo conflitar com outra identidade e não for possível vincular.

### 4.6 Login social — Apple — `POST /api/v1/auth/external/apple`

- **Autenticação:** anônima.
- **Requisição:** `{ "identityToken": "<apple_identity_token>", "nome": "João Silva" }` (o `nome` só é usado na criação da conta; a Apple só o envia no primeiro login).
- **Fluxo:** valida o JWT contra o JWKS da Apple (`https://appleid.apple.com/auth/keys`), conferindo `iss`, `aud`, `exp` e `nonce` quando enviado; trata e-mails *private relay* (`@privaterelay.appleid.com`) como identidade válida sem exigir e-mail real; cria ou vincula a conta pelo `sub`/e-mail; registra vínculo (`provedor = APPLE`); emite `accessToken` + `refreshToken`.
- **Resposta (`200 OK`):** mesmo envelope de sessão de §4.4.
- **Erros:** `401 TOKEN_EXTERNO_INVALIDO`; `403 CONTA_BLOQUEADA`.

### 4.7 Renovação de sessão — `POST /api/v1/auth/refresh`

- **Autenticação:** anônima (recebe o refresh token no corpo).
- **Requisição:** `{ "refreshToken": "def50200..." }`
- **Regras:** busca o token pelo hash; se inexistente, expirado (`expira_em < now()`) ou revogado → `401 NAO_AUTENTICADO`; se o token já foi rotacionado (`substituido_por_id` preenchido) e está sendo reutilizado, revoga toda a família de tokens do usuário e retorna `401`; se o usuário estiver `BLOQUEADO` → `403 CONTA_BLOQUEADA`; senão marca `revogado_em`, cria novo refresh token (encadeado em `substituido_por_id`) e emite novo `accessToken`.
- **Resposta (`200 OK`):**

```json
{
  "accessToken": "eyJhbGciOi...",
  "refreshToken": "novoRefreshToken...",
  "tokenType": "Bearer",
  "expiresIn": 3600
}
```

### 4.8 Logout — `POST /api/v1/auth/logout`

- **Autenticação:** requer `Authorization: Bearer <accessToken>` válido; corpo opcional com `{ "refreshToken": "..." }`.
- **Regras:** revoga o refresh token informado (se pertencer ao usuário autenticado) e/ou todos os refresh tokens ativos do usuário quando o corpo é omitido; o `accessToken` expira naturalmente em até 1h (jti pode ser incluído em denylist curta até `exp`).
- **Resposta:** `204 No Content`.

---

## 5. Proteção dos endpoints de negócio e isolamento multi-tenant

- Todos os recursos de `/api/v1/*` (exceto `/api/v1/auth/*` públicos e `/health/*`) exigem `Authorization: Bearer <accessToken>` válido; sem token ou com token inválido/expirado → `401 NAO_AUTENTICADO`.
- O `usuario_id` usado em leitura/escrita vem exclusivamente da claim `sub`; payloads nunca aceitam `usuarioId` como campo de entrada.
- **Isolamento:** Global Query Filter (`HasQueryFilter(e => e.UsuarioId == _currentUser.UsuarioId)`) em todas as entidades de domínio + políticas de RLS no PostgreSQL com `SET LOCAL app.usuario_id` por transação (`ARQUITETURA-TECNICA.md`). Registro de outro usuário é tratado como inexistente: `404 RECURSO_NAO_ENCONTRADO` (nunca `403`, para não revelar existência).
- **Unicidades por usuário:** índices únicos de domínio incluem `usuario_id` (ex.: `ux_importacoes_hash` em `(usuario_id, hash_sha256)`; `disciplinas` únicas por usuário; mesmo arquivo pode ser importado por usuários diferentes).
- **Importação e idempotência (`PD-030`):** o hash SHA-256 é calculado por usuário; se o mesmo usuário enviar o mesmo arquivo, a API retorna o job existente (`200 OK` com `id`/`status` da importação existente) sem duplicar dados (`CONTRATOS-API.md` §3.2).
- **Catálogo canônico (`PD-027`):** cada usuário recebe o catálogo canônico inicial (10 disciplinas + aliases) na confirmação da importação, dentro da mesma transação; não há seed global compartilhado entre contas.
- **PWA (`PD-029`):** o service worker só faz cache de shell e estáticos; nenhuma escrita é enfileirada offline. Operações de escrita exigem conexão e token válidos; falha de rede resulta em erro de UI, não em fila local.
- **E-mail transacional:** envio de OTP e eventos de conta (boas-vindas, alteração de e-mail/senha, exclusão/LGPD) por provedor configurável (SMTP ou API transacional), com remetente verificado e registro de tentativa sem armazenar o código.

---

## 6. Matriz endpoint → caso de uso → testes

| Endpoint | UC / fluxo | Casos de teste planejados |
|---|---|---|
| `POST /api/v1/auth/register` | UC-01 (pré-requisito), fluxo de cadastro | TE-33, TE-34 |
| `POST /api/v1/auth/verify-email` | Confirmação OTP | TE-33 |
| `POST /api/v1/auth/resend-verification-code` | Reenvio OTP | TE-33 |
| `POST /api/v1/auth/login` | Login local | TE-34 |
| `POST /api/v1/auth/external/google` | Login social Google | TE-35 |
| `POST /api/v1/auth/external/apple` | Login social Apple | TE-35 |
| `POST /api/v1/auth/refresh` | Renovação/rotação | TE-36 |
| `POST /api/v1/auth/logout` | Encerramento de sessão | TE-36 |
| Todos os endpoints `/api/v1/*` | Isolamento por `usuario_id` | TE-37 |
| Service worker / shell PWA | Uso offline sem escrita | TE-38 |

**Observações finais:**

- Os códigos `EMAIL_NOT_CONFIRMED`, `CONTA_BLOQUEADA`, `CREDENCIAIS_INVALIDAS` e `TOKEN_EXTERNO_INVALIDO` são adicionais ao catálogo de `CONTRATOS-API.md` §1.6 e prevalecem para o namespace `/api/v1/auth/*`.
- O cadastro/reenvio nunca revela se um e-mail existe (respostas idênticas para contas existentes e inexistentes no reenvio; login com mensagem genérica para credenciais inválidas).
- Este documento substitui a versão inicial `contrato_de_api_autentica_o_saas_fase_1.md` (mantida apenas como registro no diretório `docs/`).
