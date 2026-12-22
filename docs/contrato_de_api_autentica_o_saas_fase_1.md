# Contratos de API — Autenticação SaaS (`M00 / Auth`)

**Sistema:** Alto Desempenho Concursos (`StudySystem`)  
**Fase:** Fase 1 — Fundação técnica (`PD-028`)  
**Base URL:** `/api/v1/auth`

---

## 1. Modelo de Dados (PostgreSQL + EF Core / ASP.NET Core Identity)

### `usuarios`
| Coluna | Tipo | Restrições | Descrição |
|---|---|---|---|
| `id` | `uuid` | PK | Identificador único do usuário (tenant) |
| `nome` | `varchar(120)` | NOT NULL | Nome de exibição |
| `user_name` | `varchar(60)` | UNIQUE, NOT NULL | Nome de usuário para login local |
| `email` | `varchar(180)` | UNIQUE, NOT NULL | E-mail principal |
| `email_confirmed` | `boolean` | NOT NULL, default `false` | Status de validação do e-mail |
| `password_hash` | `text` | NULL | Hash seguro (nulo para contas exclusivamente sociais) |
| `created_at` | `timestamptz` | NOT NULL | Data de criação |
| `status` | `varchar(20)` | NOT NULL | `ATIVO`, `PENDENTE`, `BLOQUEADO` |

### `email_verification_codes`
| Coluna | Tipo | Restrições | Descrição |
|---|---|---|---|
| `id` | `uuid` | PK | Identificador do código |
| `usuario_id` | `uuid` | FK -> `usuarios.id` | Usuário dono do código |
| `codigo_hash` | `varchar(128)` | NOT NULL | Hash do código OTP de 6 dígitos |
| `expira_em` | `timestamptz` | NOT NULL | Validade (15 minutos após emissão) |
| `tentativas` | `int` | NOT NULL, default `0` | Máximo de 5 tentativas antes de invalidar |
| `usado_em` | `timestamptz` | NULL | Preenchido quando validado com sucesso |

### `refresh_tokens`
| Coluna | Tipo | Restrições | Descrição |
|---|---|---|---|
| `id` | `uuid` | PK | Identificador |
| `usuario_id` | `uuid` | FK -> `usuarios.id` | Usuário |
| `token_hash` | `varchar(128)` | NOT NULL | Hash do refresh token |
| `expira_em` | `timestamptz` | NOT NULL | Expiração |
| `revogado_em` | `timestamptz` | NULL | Preenchido no logout/rotação |

---

## 2. Endpoints

### 2.1 Cadastro Local (Usuário, E-mail e Senha)
- **Endpoint:** `POST /api/v1/auth/register`
- **Request:**
```json
{
  "nome": "João Silva",
  "userName": "joaosilva",
  "email": "joao@exemplo.com",
  "password": "SenhaForte@2026"
}
```
- **Regras:**
  - Valida unicidade de `email` e `userName`.
  - Cria o usuário com `emailConfirmed: false`.
  - Gera código OTP de **6 dígitos**, salva o hash em `email_verification_codes` (expiração de **15 min**) e envia via e-mail transacional.
- **Response (`201 Created`):**
```json
{
  "usuarioId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "email": "joao@exemplo.com",
  "emailConfirmed": false,
  "mensagem": "Conta criada. Informe o código de 6 dígitos enviado para o seu e-mail."
}
```

### 2.2 Confirmação de E-mail (Código OTP)
- **Endpoint:** `POST /api/v1/auth/verify-email`
- **Request:**
```json
{
  "email": "joao@exemplo.com",
  "codigo": "482910"
}
```
- **Regras:**
  - Valida se o código confere, não expirou e não foi usado.
  - Limite de **5 tentativas** por código.
  - Marca `email_confirmed = true` e `usado_em = UTC_NOW`.
- **Response (`200 OK`):** retorna `accessToken`, `refreshToken` e dados do usuário (já autenticado).

### 2.3 Reenvio de Código OTP
- **Endpoint:** `POST /api/v1/auth/resend-verification-code`
- **Request:** `{ "email": "joao@exemplo.com" }`
- **Regra:** *rate limit* / cooldown de **60 segundos** por e-mail; invalida códigos anteriores não utilizados.

### 2.4 Login Local (Usuário ou E-mail + Senha)
- **Endpoint:** `POST /api/v1/auth/login`
- **Request:**
```json
{
  "login": "joaosilva",
  "password": "SenhaForte@2026"
}
```
- **Regras:**
  - Campo `login` aceita `userName` ou `email`.
  - Se `emailConfirmed == false`, retorna `403 Forbidden` com `code: "EMAIL_NOT_CONFIRMED"` para o frontend redirecionar à tela de OTP.
- **Response (`200 OK`):**
```json
{
  "accessToken": "eyJhbGciOi...",
  "refreshToken": "def50200...",
  "expiresIn": 3600,
  "usuario": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "nome": "João Silva",
    "userName": "joaosilva",
    "email": "joao@exemplo.com"
  }
}
```

### 2.5 Login Social — Google
- **Endpoint:** `POST /api/v1/auth/external/google`
- **Request:** `{ "idToken": "<google_id_token>" }`
- **Fluxo:** valida assinatura do token com as chaves públicas do Google (`Google.Apis.Auth`), extrai `sub`, `email` e `name`. Cria ou vincula a conta existente com `emailConfirmed = true` e emite `accessToken` + `refreshToken`.

### 2.6 Login Social — Apple (Sign in with Apple)
- **Endpoint:** `POST /api/v1/auth/external/apple`
- **Request:** `{ "identityToken": "<apple_identity_token>", "nome": "João Silva" }`
- **Fluxo:** valida JWT contra o JWKS da Apple (`https://appleid.apple.com/auth/keys`), trata e-mails *private relay* (`@privaterelay.appleid.com`), cria ou vincula a conta e emite `accessToken` + `refreshToken`.

### 2.7 Sessão
- `POST /api/v1/auth/refresh` — recebe `{ "refreshToken": "..." }` e rotaciona os tokens.
- `POST /api/v1/auth/logout` — revoga o refresh token atual no PostgreSQL.