# Pendências e Dúvidas

**Sistema:** Alto Desempenho Concursos (`StudySystem`)  
**Fonte:** `docs/PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx` (SHA-256 `9B04EFADB6C4049B21CAD2C91B28BAAF13430CE34B1D14127500B6D83598FDCD`)  
**Documentos relacionados:** `ANALISE-COMPLETA-EXCEL.md`, `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `ROADMAP-IMPLEMENTACAO.md`, `CONTRATOS-API-AUTH.md`  
**Total de pendências:** 30 (`PD-001` a `PD-030`). Status na linha de base de **21/12/2026**: **13 Decididas** (todas as 12 Bloqueantes + `PD-029`) e **17 Abertas** (não bloqueantes, a decidir nas fases correspondentes).

---

## 1. Como usar este documento

As pendências registram **ambiguidades, conflitos, defeitos e decisões de negócio** identificados na planilha. Nenhuma delas foi resolvida silenciosamente nesta etapa de documentação.

- **Status:** `Aberta` → `Em análise` → `Decidida` / `Descartada`. Este documento deve ser atualizado a cada decisão, com data, responsável, opção escolhida e documentos impactados.
- **Prioridade:**
  - `Bloqueante` — impede iniciar ou concluir o módulo/fase indicada sem a decisão (ou sem aprovação explícita de uma alternativa provisória).
  - `Alta` — impacta regra de cálculo, escopo ou modelo; decidir antes da fase indicada.
  - `Média` — impacta UX, nomenclatura ou importação; pode ser tratada com parâmetro/alerta provisório aprovado.
  - `Baixa` — defeito de legado ou detalhe de exibição; não altera cálculos.
- **Recomendação técnica:** é uma proposta para acelerar a decisão, **não** uma decisão tomada. Só passa a valer após registro no histórico de decisões (§6).
- **Princípio de fidelidade:** enquanto uma pendência não for decidida, o sistema deve preservar o dado/fórmula original e sinalizar a divergência, nunca “corrigir” o legado por conta própria.

---

## 2. Painel resumido

| ID | Título | Origem (aba / célula) | Prioridade | Status | Bloqueia? | Módulo / fase | Decisão necessária |
|---|---|---|---|---|---|---|---|
| PD-001 | Legenda dos níveis `"1"`, `"2"`, `"3"` | Aba 1 (`H`, totais) | Média | Aberta | Não (parametrizável) | M05 / Fase 4 | Rótulos/descrição dos níveis e se são fixos |
| PD-002 | Limite 50% × 51% em `H11` | Aba 1 (`H11`) | Baixa | Aberta | Não (parametrizável) | M05 / Fase 4 | Padronizar `<50%` ou manter exceção histórica |
| PD-003 | `F3:F17` constantes `0` no bloco 1 | Aba 1 (`F3:F17`) | Baixa | Aberta | Não | M05 / Fase 4 | Tratar como exceção de importação ou recalcular |
| PD-004 | Gráficos 3–7 e 17–27 com referências erradas | Aba 1 (`drawing1`) | Média | Aberta | Não | M05 / Fase 4 | Comportamento dos gráficos no sistema |
| PD-005 | Numeração e títulos dos simulados | Aba 1 (`A`, `B`, blocos) | Média | Aberta | Não | M05 / Fase 4 | Ordenação, título e numeração dos simulados |
| PD-006 | Meta 6h/dia e 42h/semana × grade de 67h | Abas 2 e 4 (`B24:N24`, `N25`, grade) | **Bloqueante** | **Decidida** | Não (resolvida) | M03, M04, M10 / Fase 5 | Opção (C) — meta por plano; snapshot 42h no legado |
| PD-007 | Metas diárias 6h/8h (50h) × meta semanal 42h | Aba 4 (`B2:I2`) | **Bloqueante** | **Decidida** | Não (resolvida) | M04, M10 / Fase 3 | Opções (A)+(B) — consistência nova; snapshot 50h no legado |
| PD-008 | Estratégia 120 questões (10 disc.) × 108 questões (5 disc.) | Aba 2 (`image2`, `image3`, `S33:S34`) | **Bloqueante** | **Decidida** | Não (resolvida) | M03 / Fase 5 | Opção (C) — estratégias versionadas, 1 ativa |
| PD-009 | Blocos de foco: 3 matérias × 4 disciplinas listadas | Aba 2 (`H26:J33`) | **Bloqueante** | **Decidida** | Não (resolvida) | M03 / Fase 5 | Opção (C) — N itens independentes |
| PD-010 | Imagens da aba 8 sem dados estruturados | Aba 8 (`image4`, `image5`) | Média | Aberta | Não | M03 / Fase 5 | Se o planejamento visual vira funcionalidade |
| PD-011 | Formatação condicional quebrada do Plano de Estudo | Aba 2 (20 regras `cellIs equal` `"C1".."C4"`) | Baixa | Aberta | Não | M03 / Fase 5 | Descartar ou reinterpretar |
| PD-012 | Status dos tópicos em `GERENCIAMENTO` sem domínio | Aba 3 (`C`) | **Bloqueante** | **Decidida** | Não (resolvida) | M02 / Fase 3 | Opção (A) — texto livre validado evoluível |
| PD-013 | CF inválida `se+$H$4<50%` | Aba 3 (21 regras `expression`) | Média | Aberta | Não (parametrizável) | M02 / Fase 3 | Se o alerta `<50%` deve existir |
| PD-014 | Semântica das revisões 1ª–5ª | Aba 3 (`I:M`) | Alta | Aberta | Não (só persistir) | M02 / Fase 3 | Marca, data ou contador; automação |
| PD-015 | Blocos vazios, `MATÉRIA 1` e `SELA` | Aba 3 (blocos 11–21) | Média | Aberta | Não | M02 / Fase 3 | O que importar dos blocos-modelo |
| PD-016 | Lacuna de ~31 semanas, rótulos e resíduos | Aba 4 (`A45:A46`, linhas 72–200) | Alta | Aberta | Não (preservar + alertar) | M04 / Fase 3 | Como representar lacunas e rótulos inválidos |
| PD-017 | Semântica de `TOTAL QUE FALTAM` | Aba 5 (`G2`) | **Bloqueante** | **Decidida** | Não (resolvida) | M08, M10 / Fase 6 | Opção (A) + pendentes reais (69,39%) como principal |
| PD-018 | `D13 = 0` constante (Arquivologia) | Aba 5 (`D13`, `B13`, `C13`) | **Bloqueante** | **Decidida** | Não (resolvida) | M08, M10 / Fase 6 | Opção (C) — preserva `0` importado; calcula `11` |
| PD-019 | Validação de dados obscura e não bloqueante | Aba 5 (DV em `B2:D13`, `F2:G13`) | Baixa | Aberta | Não | M08 / Fase 6 | Descartar e definir validações reais |
| PD-020 | Escopo/baixa evidência de Materiais, Análise e Planejamento | Abas 6, 7 e 8 | Alta | Aberta | Não (escopo do MVP) | M08, M03 / Fase 6 | Escopo funcional e campos derivados |
| PD-021 | Raio X: linha LP 74 sem B/D e revisões mistas | Aba 9 (`B74`, `C74`, `D74`, `E61`) | Média | Aberta | Não | M07 / Fase 2 | Tratamento da exceção e do campo revisão |
| PD-022 | Raio X como snapshot histórico ou previsão | Aba 9 (0 fórmulas, valores estáticos) | Alta | Aberta | Não (recomenda-se snapshot) | M07 / Fase 2 | Natureza e manutenção do Raio X |
| PD-023 | Fórmula de `Pontos Liquidos` para `F > 0` | Aba 10 (`G5:G38`) | **Bloqueante** | **Decidida** | Não (resolvida) | M09 / Fase 6 | Opção (A) — manual (`0` se `F=0`) |
| PD-024 | Campos I/J vazios, F/G até linha 38, H até 52, salto do dia 55 | Aba 10 (`I:J`, `F:G`, `H`, `C59`) | Alta | Aberta | Não (campos opcionais) | M09 / Fase 6 | Escopo dos campos e tratamento do dia 55 |
| PD-025 | Taxonomia dos status livres de `Revisão Simulados` | Aba 11 (`B/D/F/H`) | **Bloqueante** | **Decidida** | Não (resolvida) | M06 / Fase 4 | Opções (A)+(C) — preserva 13 grafias + sugestões |
| PD-026 | Alcance da observação `20 Questões de cada assunto` | Aba 11 (`G23`) | Baixa | Aberta | Não | M06 / Fase 4 | Se a observação vira meta/regra |
| PD-027 | Normalização de disciplinas/tópicos entre abas | Todas as abas (grafias divergentes) | **Bloqueante** | **Decidida** | Não (resolvida) | M01 e todos / Fase 2 | Opção (A) — catálogo canônico (10 disc.) + aliases |
| PD-028 | Usuários, autenticação e multiusuário (SaaS) | Transversal (não existe na planilha) | **Bloqueante** | **Decidida** | Não (resolvida) | Todos / Fase 1 | Opções (B)+(C) — SaaS, local+OTP, Google e Apple |
| PD-029 | Offline/PWA/WebView e sincronização | Transversal (não existe na planilha) | Alta | **Decidida** | Não (resolvida) | Frontend / Fase 7 | Opção (A) — PWA instalável, sem escrita offline |
| PD-030 | Importação e baseline cache × recálculo | Transversal (`fullCalcOnLoad`, todas as abas) | **Bloqueante** | **Decidida** | Não (resolvida) | M01 / Fase 2 | Opção (A) — cache baseline + recálculo + SHA-256 |

---

## 3. Detalhamento da `PD-028` Atualizada (SaaS & Autenticação)

### PD-028 — Usuários, autenticação e multiusuário (SaaS)
- **Status:** **Decidida** · **Prioridade:** Bloqueante · **Origem:** transversal (transição de planilha local para sistema SaaS).
- **Evidência:** a planilha original era um arquivo local pessoal, sujeito a corrupção e lentidão na abertura. O sistema passa a ser um **produto SaaS multiusuário**.
- **Descrição:** requisito de segurança, propriedade e isolamento completo dos dados por usuário/tenant (`usuario_id`), com múltiplos métodos de acesso e verificação de conta.
- **Decisão adotada:** **Opções (B) + (C) combinadas — Modelo SaaS multiusuário com isolamento estrito por `usuario_id` em todas as tabelas de domínio**, contemplando:
  1. **Cadastro e login local:** usuário/e-mail e senha (hash seguro via ASP.NET Core Identity / Argon2 ou PBKDF2);
  2. **Confirmação de e-mail por código de validação (OTP):** envio de código numérico temporário de **6 dígitos** por e-mail para ativação da conta antes do primeiro acesso completo (expiração de 15 min, limite de 5 tentativas e cooldown de 60s para reenvio);
  3. **Login Social / OIDC:** integração nativa com **Google** e **Apple** (Sign in with Apple / OAuth 2.0 + OIDC), permitindo criação ou vínculo de conta existente;
  4. **Isolamento de dados:** nenhuma consulta ou operação pode cruzar dados entre usuários diferentes (Global Query Filter no EF Core).
- **Impacto:** modelo de dados (`usuario_id` em todas as entidades de negócio), API (fluxos `/api/v1/auth/*`), frontend Angular 22 (telas de login, cadastro, validação de código OTP e botões sociais), infraestrutura de envio de e-mail transacional e conformidade com LGPD.
- **Regras afetadas:** `RN-CT-04`; todos os `CA-M*` e testes de API/E2E.

---

## 4. Histórico de decisões (§6 — Gates da Fase 0)

| ID | Data | Decisão | Responsável | Documentos atualizados |
|---|---|---|---|---|
| **PD-006** | 21/12/2026 | **Opção (C):** Novos planos definem meta própria alinhada à grade; semanas históricas importadas preservam snapshot de **42h** com alerta informativo da divergência para 67h (sem recalcular o histórico). | Usuário | `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `MODELO-DE-DADOS.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md` |
| **PD-007** | 21/12/2026 | **Opções (A) + (B):** Novos planos mantêm consistência estrutural (meta semanal = soma das diárias); na importação histórica, preserva-se o snapshot de 50h exibido com alerta de divergência frente a `I2` (42h). | Usuário | `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `MODELO-DE-DADOS.md` |
| **PD-008** | 21/12/2026 | **Opção (C):** Estratégias de questões suportam versionamento (apenas uma ativa por vez). Ambas (`image2` 120q e `image3` 108q) são importadas e rotuladas sem mesclagem. | Usuário | `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `MODELO-DE-DADOS.md` |
| **PD-009** | 21/12/2026 | **Opção (C):** Blocos de foco modelados como N itens independentes (`DisciplinaTexto`, `Carga`, `Blocos`, `DuracaoBloco`, `Ordem`), preservando as 4 disciplinas importadas sem vínculo obrigatório à grade. | Usuário | `REGRAS-DE-NEGOCIO.md`, `MODELO-DE-DADOS.md` |
| **PD-012** | 21/12/2026 | **Opção (A) evoluível:** `status_texto` inicia como texto livre com tamanho validado e sugestões na UI (permitindo evolução futura para enum configurável por usuário no SaaS). | Usuário | `REGRAS-DE-NEGOCIO.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API.md` |
| **PD-017** | 21/12/2026 | **Opção (A) + métrica complementar:** Mantém fórmula legada (`1 - média(progressos)` = 56,94%) como KPI legado rotulado e exibe **Pendentes reais: 102/147 (69,39%)** como indicador principal/ponderado. | Usuário | `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md` |
| **PD-018** | 21/12/2026 | **Opção (C):** Preserva `pendentes_importado = 0` em Arquivologia (`D13`) para auditoria/fidelidade, mas calcula `pendentes = B - C = 11` na leitura e exibe alerta de divergência. | Usuário | `REGRAS-DE-NEGOCIO.md`, `MODELO-DE-DADOS.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md` |
| **PD-023** | 21/12/2026 | **Opção (A):** `Pontos Liquidos` entra como campo manual opcional (`G = 0` automático apenas quando `questoes = 0`), preservando os 18 pares históricos até eventual definição de fórmula. | Usuário | `REGRAS-DE-NEGOCIO.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API.md` |
| **PD-025** | 21/12/2026 | **Opções (A) + (C):** Preserva exatamente as 13 grafias originais na importação (incluindo `CPC 16`) sem normalizar forçadamente; novos registros usam texto livre com sugestões (datalist). | Usuário | `REGRAS-DE-NEGOCIO.md`, `MODELO-DE-DADOS.md` |
| **PD-027** | 21/12/2026 | **Opção (A):** Catálogo canônico com as 10 disciplinas + tabela de aliases explícita (`LP`, `NDA`, `NDC`, `NDP`, `NDPP`, `LE`, `EST`, `RLM`, `INF`, `CG`) e normalização de caixa/acento/espaço; divergências vão para fila de revisão na importação. | Usuário | `REGRAS-DE-NEGOCIO.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API.md` |
| **PD-028** | 21/12/2026 | **Opções (B) + (C) — SaaS Multiusuário:** Isolamento estrito por `usuario_id`. Login local (**usuário/e-mail e senha**) com **confirmação de e-mail via código de validação (OTP de 6 dígitos)** + login social (**Google** e **Apple** via OAuth 2.0/OIDC). | Usuário | `ESPECIFICACAO-FUNCIONAL.md`, `ARQUITETURA-TECNICA.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API-AUTH.md`, `ROADMAP-IMPLEMENTACAO.md` |
| **PD-029** | 21/12/2026 | **Opção (A):** PWA instalável com shell e estáticos em cache, **sem escrita offline** no MVP (operações exigem conexão com a API SaaS). Implementação completa na Fase 7. | Usuário | `ARQUITETURA-TECNICA.md`, `ESPECIFICACAO-FUNCIONAL.md`, `ROADMAP-IMPLEMENTACAO.md` |
| **PD-030** | 21/12/2026 | **Opção (A):** Importação via pipeline com staging/preview/alertas usando **cache como baseline histórico** e recálculo validado no domínio (registrando alertas de divergência). Idempotência garantida por hash SHA-256 do arquivo. | Usuário | `REGRAS-DE-NEGOCIO.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md` |

**Status da Fase 0:** Concluída em 21/12/2026. Os 11 documentos passam a valer como contrato congelado nessa linha de base. Próximo passo: **Fase 1 — Fundação técnica** (.NET 10 + PostgreSQL/EF Core + Angular 22 PWA + Auth conforme `PD-028`).