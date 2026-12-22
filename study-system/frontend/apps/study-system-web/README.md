# Alto Desempenho Concursos — Frontend (Angular 22 + PWA)

Aplicação web do sistema de estudos para concursos públicos, consumindo a API `/api/v1` (`StudySystem.API`).

## Como rodar

Pré-requisitos: Node.js 24+, npm 11+ e a API rodando em `http://localhost:5080`.

```bash
npm install
npm start
```

Acesse `http://localhost:4200`. O dev server usa `proxy.conf.json`: requisições para `/api` são encaminhadas para `http://localhost:5080`, evitando CORS em desenvolvimento.

## Scripts

| Comando | Descrição |
| --- | --- |
| `npm start` | Servidor de desenvolvimento com proxy para a API |
| `npm run build` | Build de produção em `dist/study-system-web` |
| `npx ng test --watch=false` | Testes unitários com Vitest |

## Estrutura

- `src/app/core/` — modelos, `AuthService` (login, cadastro, confirmação OTP, refresh rotativo), interceptor JWT com renovação automática, guard de rota, `StudyApiService` e utilitários de formatação.
- `src/app/layout/` — shell autenticado com navegação lateral e barra superior.
- `src/app/pages/` — telas por contexto:
  - Autenticação: `auth/login`
  - Visão geral: `dashboard`
  - Conteúdo programático: `disciplinas`, `topicos`, `raio-x`
  - Planejamento: `plano`, `estrategias`
  - Acompanhamento: `horas`, `desempenho`, `aulas`
  - Avaliação: `simulados`, `checklists`
  - Materiais e leitura: `materiais`, `progresso-pdfs`, `analises`

## PWA e offline (PD-029)

- `@angular/pwa` configurado em produção (`serviceWorker: ngsw-config.json`).
- `provideServiceWorker` está habilitado apenas fora do modo de desenvolvimento (`enabled: !isDevMode()`).
- `ngsw-config.json` faz cache somente do shell e de estáticos (JS, CSS, ícones e imagens). **Não há `dataGroups` nem cache de `/api/v1/*`**, e `navigationUrls` exclui `!/api/**`.
- Não há escrita offline: todas as alterações exigem conexão com a API. O app é instalável e o shell carrega offline, exibindo erros de conexão amigáveis.

## Build de produção e integração

O build de produção usa `src/environments/environment.prod.ts` com `apiUrl: '/api/v1'`, assumindo que o frontend e a API são servidos na mesma origem (ou atrás de um proxy reverso que encaminhe `/api/v1`).
