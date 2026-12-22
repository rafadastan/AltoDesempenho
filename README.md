# Alto Desempenho Concursos (`StudySystem`)

Sistema web de estudos para concursos públicos em DDD + Clean Architecture.

- **Backend:** .NET 10 (`net10.0`), ASP.NET Core Web API, EF Core 9, PostgreSQL, FluentValidation, JWT, Swagger, xUnit + FluentAssertions.
- **Frontend:** Angular 22 + PWA em `study-system/frontend/apps/study-system-web`.
- **Documentação:** `docs/` (regras de negócio, arquitetura, contratos de API, roadmap e decisões). O arquivo `docs/PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx` é apenas referência histórica e não é importado pelo sistema (PD-031).

## Estrutura

```
study-system/
  backend/
    StudySystem.sln
    src/
      StudySystem.Domain/          # entidades, VOs, enums, eventos, serviços de domínio
      StudySystem.Application/     # DTOs, validadores, casos de uso
      StudySystem.Infrastructure/  # AppDbContext, mapeamentos, repositórios, migrations, RLS
      StudySystem.CrossCutting/    # JWT, hashing, tenant, middleware de exceção, DI
      StudySystem.API/             # controllers /api/v1, Swagger, Program.cs
      StudySystem.Tests/           # testes unitários e de integração (xUnit)
  frontend/
    apps/study-system-web/         # Angular 22 + PWA
```

## Como rodar

### 1. Segredos e configuração local

O repositório **não** versiona senhas, connection strings nem chaves JWT. Em Development, os segredos ficam no .NET User Secrets (fora do repositório, em `%APPDATA%\Microsoft\UserSecrets\8c1e5a2f-4b7d-4e9a-9c3f-2d6b7a1e5f90\secrets.json`). Configure-os uma vez:

```powershell
cd study-system\backend\src\StudySystem.API
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=studysystem_dev;Username=postgres;Password=SUA_SENHA"
dotnet user-secrets set "Jwt:Key" "<chave-aleatoria-com-no-minimo-32-caracteres>"
```

Em produção/homologação, use as variáveis de ambiente `ConnectionStrings__DefaultConnection` e `Jwt__Key`. O `.gitignore` bloqueia `.env`, arquivos `*.local.json`, `appsettings.*.local.json`, certificados, chaves privadas, `secrets.json` e outras credenciais.

### 2. Banco de dados (PostgreSQL)

Com os segredos configurados, aplique as migrations:

```powershell
cd study-system\backend
dotnet ef database update --project src\StudySystem.Infrastructure --startup-project src\StudySystem.API
```

A migration `InitialCreate` cria as tabelas e as políticas de RLS multi-tenant.

### 3. API

```powershell
cd study-system\backend
dotnet run --project src\StudySystem.API --launch-profile http
```

- API: `http://localhost:5080`
- Swagger: `http://localhost:5080/swagger`
- Health: `http://localhost:5080/health`

### 4. Frontend

```powershell
cd study-system\frontend\apps\study-system-web
npm install
npm start
```

Acesse `http://localhost:4200`.

### 5. Testes

```powershell
cd study-system\backend
dotnet test StudySystem.sln

cd ..\..\study-system\frontend\apps\study-system-web
npx ng test --watch=false
```

## Visual Studio

O projeto tem como alvo `net10.0`. Abrir e compilar a solução no Visual Studio requer **Visual Studio 2026 (18.0+)** com o SDK .NET 10 — o Visual Studio 2022 (17.14) não carrega projetos `net10.0` (`NETSDK1045`). Alternativamente, compile e execute pela CLI com `dotnet build` / `dotnet run`, que usam o SDK .NET 10 instalado.
