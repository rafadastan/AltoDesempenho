# Pendências e Dúvidas

**Sistema:** Alto Desempenho Concursos (`StudySystem`)  
**Fonte:** `docs/PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx` (SHA-256 `9B04EFADB6C4049B21CAD2C91B28BAAF13430CE34B1D14127500B6D83598FDCD`)  
**Documentos relacionados:** `ANALISE-COMPLETA-EXCEL.md`, `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `ROADMAP-IMPLEMENTACAO.md`, `CONTRATOS-API-AUTH.md`  
**Total de pendências:** 30 (`PD-001` a `PD-030`). Status na linha de base de **21/12/2026**: **13 Decididas** (as 12 Bloqueantes + `PD-029`) e **17 Abertas** (não bloqueantes, a decidir até a fase indicada).
**Fase 0:** concluída em 21/12/2026 — as 13 decisões estão registradas em §6 e propagadas pelos documentos; as pendências abertas permanecem com o dado/fórmula original preservado e alerta quando aplicável.

> **Atualização de 22/12/2026 — PD-031 (prevalece sobre importação de Excel):** o Excel é apenas base/referência; **não haverá importação de Excel no produto**. Todas as regras exclusivas de importação (`PD-030`, fila de aliases de importação de `PD-027`, baseline de cache, alertas de importação, exceções/grafias históricas da planilha) ficam **revogadas/ignoradas**. Ver `AGENTS.md` na raiz do projeto.

---

## 1. Como usar este documento

As pendências registram **ambiguidades, conflitos, defeitos e decisões de negócio** identificados na planilha. Nenhuma delas foi resolvida silenciosamente nesta etapa de documentação.

> **Atualização de 21/12/2026 (Fase 0 concluída):** as 13 decisões registradas em §6 foram tomadas pelo responsável do produto e propagadas para os documentos impactados. Os blocos “Opções” e “Recomendação técnica” de cada pendência decidida foram mantidos como registro histórico; prevalece o campo **Decisão adotada**. As 17 pendências restantes continuam **Abertas**.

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

**Distribuição por prioridade:** 12 Bloqueantes (`PD-006`, `PD-007`, `PD-008`, `PD-009`, `PD-012`, `PD-017`, `PD-018`, `PD-023`, `PD-025`, `PD-027`, `PD-028`, `PD-030`), 6 Altas (`PD-014`, `PD-016`, `PD-020`, `PD-022`, `PD-024`, `PD-029`), 7 Médias (`PD-001`, `PD-004`, `PD-005`, `PD-010`, `PD-013`, `PD-015`, `PD-021`) e 5 Baixas (`PD-002`, `PD-003`, `PD-011`, `PD-019`, `PD-026`). A classificação detalhada de cada item prevalece sobre este resumo. **Status:** 13 **Decididas** (`PD-006`, `PD-007`, `PD-008`, `PD-009`, `PD-012`, `PD-017`, `PD-018`, `PD-023`, `PD-025`, `PD-027`, `PD-028`, `PD-029`, `PD-030`) e 17 **Abertas** (`PD-001`..`PD-005`, `PD-010`, `PD-011`, `PD-013`..`PD-016`, `PD-019`..`PD-022`, `PD-024`, `PD-026`).

### 2.1 Decisões bloqueantes da Fase 0 — resolvidas (espelho da Especificação Funcional §16)

Todas as 12 pendências **Bloqueantes** foram decididas em 21/12/2026. Nenhuma pendência aberta restante é bloqueante de Fase 0; cada uma continua com prazo indicado na fase correspondente.

| Bloqueio original | Pendências | Decisão (resumo) | Módulo afetado | Status |
|---|---|---|---|---|
| Metas de horas e carga semanal | PD-006 | Opção (C) — novos planos com meta própria; histórico preserva 42h com alerta para 67h | M03, M04, M10 | **Decidida** |
| Metas de horas e carga semanal | PD-007 | Opções (A)+(B) — consistência em novos planos; histórico preserva 50h com alerta frente a 42h | M04, M10 | **Decidida** |
| Estratégia de questões vigente | PD-008 | Opção (C) — estratégias versionadas, 1 ativa; `image2` (120q) e `image3` (108q) importadas e rotuladas | M03 | **Decidida** |
| Estratégia de questões vigente | PD-009 | Opção (C) — blocos de foco como N itens independentes | M03 | **Decidida** |
| Taxonomia de status | PD-012 | Opção (A) evoluível — `status_texto` livre validado com sugestões | M02 | **Decidida** |
| KPI de PDFs e `D13` | PD-017 | Opção (A) + métrica complementar — KPI legado 56,94% + Pendentes reais 102/147 (69,39%) como principal | M08, M10 | **Decidida** |
| KPI de PDFs e `D13` | PD-018 | Opção (C) — preserva `pendentes_importado = 0`; calcula `pendentes = 11` e alerta divergência | M08, M10 | **Decidida** |
| Fórmula de Pontos Líquidos | PD-023 | Opção (A) — `Pontos Liquidos` manual opcional (`0` automático só se `questoes = 0`) | M09 | **Decidida** |
| Taxonomia de status | PD-025 | Opções (A)+(C) — preserva as 13 grafias originais; novos registros com texto livre + sugestões | M06 | **Decidida** |
| Catálogo canônico de disciplinas | PD-027 | Opção (A) — 10 disciplinas canônicas + tabela explícita de aliases + fila de revisão | M01 e todos | **Decidida** |
| Autenticação/escopo de uso | PD-028 | Opções (B)+(C) — SaaS multiusuário, `usuario_id` em todas as tabelas, login local + OTP 6 dígitos + Google/Apple | transversal | **Decidida** |
| Política de importação | PD-030 | Opção (A) — cache como baseline + recálculo validado + alerta; idempotência por SHA-256 | M01 | **Decidida** |

**Decisão de arquitetura correlata:** `PD-029` (PWA instalável, sem escrita offline no MVP) foi decidida em 21/12/2026 e completa o conjunto de decisões da Fase 0.

### 2.2 Pendências abertas e prazo de decisão

| Pendência | Prioridade | Módulo / fase | Decisão necessária até |
|---|---|---|---|
| PD-001, PD-002, PD-003, PD-004, PD-005 | Média/Baixa | M05 / Fase 4 | Fase 4 (antes de M05) |
| PD-010, PD-011 | Média/Baixa | M03 / Fase 5 | Fase 5 (M03) |
| PD-013, PD-014, PD-015 | Média/Alta | M02 / Fase 3 | Fase 3 (M02) |
| PD-016 | Alta | M04 / Fase 3 | Fase 3 (M04) |
| PD-019, PD-020 | Baixa/Alta | M08, M03 / Fase 6 | Fase 6 (escopo pode ser antecipado) |
| PD-021, PD-022 | Média/Alta | M07 / Fase 2 | Fase 2 (M07) |
| PD-024 | Alta | M09 / Fase 6 | Fase 6 (M09) |
| PD-026 | Baixa | M06 / Fase 4 | Fase 4 (M06) |

---

## 3. Detalhamento das pendências

### PD-001 — Legenda dos níveis `"1"`, `"2"`, `"3"`
- **Status:** Aberta · **Prioridade:** Média · **Origem:** aba 1 (`AFERIÇÃO DE RENDIMENTO`), coluna `H`.
- **Evidência:** `H = IF(G>=80%,"3",IF(G<50%,"1","2"))` (566 células) e 17 totais de blocos preenchidos com níveis `"1"`, `"2"` e `"3"`. Não há legenda, comentário ou nota explicando o significado dos códigos.
- **Descrição:** a regra numérica está confirmada (`>=80% → "3"`; `<50% → "1"`; caso contrário `"2"`), mas não há definição textual do que cada nível representa.
- **Impacto:** rótulos de UI, relatórios e dashboard. Não altera o cálculo.
- **Opções:** (A) adotar legenda proposta `1 = baixo`, `2 = médio`, `3 = alto` (ou equivalente) após confirmação; (B) exibir apenas os códigos `"1"`, `"2"`, `"3"` sem interpretação; (C) usar legenda personalizada informada pelo usuário/parametrização.
- **Recomendação técnica (não vinculante):** (A) com legenda configurável no sistema; até a decisão, exibir o código e um tooltip “legenda pendente (PD-001)”.
- **Decisão necessária até:** Fase 4 (M05).
- **Regras afetadas:** `RN-AF-04`; testes `TE-01`, `TE-03`.
- **Pergunta objetiva:** qual é a legenda oficial dos níveis e ela deve ser fixa ou configurável?

### PD-002 — Limite 50% × 51% em `H11`
- **Status:** Aberta · **Prioridade:** Baixa · **Origem:** aba 1, `H11`.
- **Evidência:** 566 células usam `<50%`; apenas `H11` (bloco 1, linha 11 — `Raciocínio Logico `, `G11 = 5/12 = 41,67%`) usa `=IF(G11>=80%,"3",IF(G11<51%,"1","2"))`.
- **Descrição:** exceção isolada no limite inferior do nível. O valor atual (41,67%) é `"1"` nas duas fórmulas; o efeito surgiria apenas na faixa `50% ≤ G < 51%`, onde `H11` daria `"1"` e a regra geral daria `"2"`.
- **Impacto:** apenas esse resultado histórico e novos simulados se a exceção for generalizada. Não altera totais.
- **Opções:** (A) regra geral `<50%` para todos, preservando `H11` apenas como snapshot importado; (B) manter a exceção de 51% no resultado específico importado (atributo de exceção), sem aplicar a novos simulados; (C) aplicar 51% a todos (não recomendado: contraria 566 células).
- **Recomendação técnica:** (B) — armazenar o limite excepcional (`0,51`) no resultado importado do bloco 1 (`limite_inferior_nivel`) e usar `0,50` em novos simulados.
- **Decisão necessária até:** Fase 4 (M05).
- **Regras afetadas:** `RN-AF-04`; testes `TE-03`.
- **Pergunta objetiva:** a exceção de 51% deve ser preservada somente no dado histórico ou eliminada?

### PD-003 — `F3:F17` constantes `0` no bloco 1
- **Status:** Aberta · **Prioridade:** Baixa · **Origem:** aba 1, `F3:F17`.
- **Evidência:** nas demais linhas `F = C-D-E` (547 fórmulas); no bloco 1 (`SIMULADO INICIAL`), `F3:F17` são constantes `0`. Conferência: em todas as 15 linhas `C = D + E`, logo `C-D-E = 0`, coincidindo com o valor gravado.
- **Descrição:** a ausência de fórmula é uma inconsistência de manutenção, sem efeito numérico nos dados atuais.
- **Impacto:** nenhum no resultado atual; relevante se o bloco 1 for editado (em branco não seria recalculado se o sistema mantivesse o literal).
- **Opções:** (A) importar como qualquer outra linha, recalculando `em branco = C-D-E` (= 0); (B) preservar o valor 0 importado e registrar alerta de “célula constante no legado”.
- **Recomendação técnica:** (A) no domínio + alerta de importação; a decisão não altera os valores atuais.
- **Decisão necessária até:** Fase 4 (M05).
- **Regras afetadas:** `RN-AF-02`; testes `TE-02`.
- **Pergunta objetiva:** confirmar que o recálculo de `em branco` prevalece também para o bloco 1.

### PD-004 — Gráficos 3–7 e 17–27 com referências erradas
- **Status:** Aberta · **Prioridade:** Média · **Origem:** aba 1, `xl/drawings/drawing1.xml` (27 `BarChart`).
- **Evidência:** gráficos 1–2 e 8–16 estão corretos; gráficos 3–7 têm referência de valores deslocada uma linha e incluem a linha `TOTAL`; gráficos 17–27 apontam todos para `G363:G383` / `B363:B383` (bloco 16). Títulos de série `RENDIMENTO` ausentes nos gráficos 3–7.
- **Descrição:** defeito de referência no Excel, não regra de negócio.
- **Impacto:** visualização histórica por simulado; não afeta cálculos.
- **Opções:** (A) sistema gera gráfico próprio por simulado, por disciplina, excluindo a linha de total (recomendado); (B) reproduzir os gráficos como estão (não recomendado); (C) exibir apenas tabela sem gráfico.
- **Recomendação técnica:** (A) — gráfico de barras por disciplina para cada simulado, a partir dos resultados persistidos; histórico comparativo usa rendimento total por simulado.
- **Decisão necessária até:** Fase 4 (M05).
- **Regras afetadas:** `RN-AF-07`; testes `TE-05`.
- **Pergunta objetiva:** confirmar que os gráficos do sistema serão gerados por simulado (sem reproduzir as referências quebradas).

### PD-005 — Numeração e títulos dos simulados
- **Status:** Aberta · **Prioridade:** Média · **Origem:** aba 1, colunas `A` (número) e `B` (título).
- **Evidência:** a numeração da coluna A está deslocada a partir do bloco 4 (`A73=3` com `SIMULADO 4`, `A97=4` com `SIMULADO 5`, …, `A386=16` com `17° Simulado Missão Papa Fox(v14)`). Títulos misturam `SIMULADO 2`, `Simulado 7`, `2° Simulado Missão Papa Fox (v14)`, `4°…`, `6°…`, `8°…`, `10°…`, `12°…`, `14°…`, `16°…`, `17°…`, com espaçamentos irregulares; não há simulados ímpares `Missão Papa Fox` (1°, 3°, 5°…).
- **Descrição:** a coluna A não é chave confiável; os títulos não têm padrão único.
- **Impacto:** ordenação, identificação e exibição do histórico.
- **Opções:** (A) usar ID interno como chave; exibir o título original e uma ordem cronológica/sequencial calculada (1..17 pela posição do bloco); (B) preservar o número original da coluna A como `numero_original` para auditoria e usar ordem do bloco; (C) renomear títulos para padronizar (perde fidelidade).
- **Recomendação técnica:** (A)+(B) — `id` interno, `titulo` original sem alterações, `ordem` = posição do bloco (1..17) e `numero_original` opcional para rastreabilidade.
- **Decisão necessária até:** Fase 4 (M05).
- **Regras afetadas:** `RN-AF-01`; testes `TE-04`.
- **Pergunta objetiva:** manter os títulos originais e ordenar pela posição do bloco, ou padronizar a nomenclatura?

### PD-006 — Meta 6h/dia e 42h/semana × grade de 67h
- **Status:** **Decidida** (21/12/2026) · **Prioridade:** Bloqueante · **Origem:** aba 2 (`PLANO DE ESTUDO`).
- **Decisão adotada:** **Opção (C):** novos planos definem meta própria alinhada à grade; semanas históricas importadas preservam o snapshot de **42h** com alerta informativo da divergência para **67h** (sem recalcular o histórico).
- **Evidência:** `B24:N24 = 06:00:00`; `N25 = B24+D24+F24+H24+J24+L24+N24 = 42h`. A grade preenchida (`B5:N16`) soma 10h/dia de segunda a sábado (60h) + 7h no domingo (Simulado 4h + Correção 3h), excluindo o almoço de 2h/dia: **67h/semana**.
- **Descrição:** a “meta” (linha 24/25) e a carga efetiva da grade divergem em 25h/semana. O `image1.png` fala em revisão semanal no sábado, mas a grade de sábado tem 10h (incluindo 3h de Redação), não um bloco de revisão dedicado além de 1h diária.
- **Impacto:** M03 (plano), M04 (controle de horas), M10 (dashboard), relatórios de aderência. Se a meta virar 67h, o percentual de cumprimento histórico muda (ex.: `K > 100%` em 13 semanas passaria a ser sempre < 100%).
- **Opções:**
  - (A) manter **42h** como meta oficial (como `N25`) e exibir a carga da grade (67h) apenas como informação/alerta de divergência;
  - (B) mudar a meta oficial para **67h** (carga da grade, excluindo almoço) e recalcular percentuais;
  - (C) permitir que cada plano defina sua própria meta e a grade seja ajustada para coincidir (ex.: 6h/dia), com dados históricos preservando o snapshot de 42h;
  - (D) tratar a grade como sugestão de horários e a meta como compromisso independente, exibindo ambos sem alerta.
- **Recomendação técnica (não vinculante):** (C) para novos planos, mantendo **snapshot de 42h** nas semanas históricas e exibindo alerta 42h × 67h no plano importado; não recalcular o histórico.
- **Decisão necessária até:** Fase 0 (gate de decisão) / Fase 5 (M03), com impacto em Fase 3 (M04) e Fase 7 (M10).
- **Regras afetadas:** `RN-PE-02`, `RN-PE-03`, `RN-CH-01`, `RN-CH-02`; testes `TE-06`, `TE-11`.
- **Pergunta objetiva:** qual é a meta oficial de horas semanais (42h, 67h ou derivada de cada plano) e qual o papel da grade?
### PD-007 — Metas diárias 6h/8h (50h) × meta semanal 42h
- **Status:** **Decidida** (21/12/2026) · **Prioridade:** Bloqueante · **Origem:** aba 4 (`CONTROLE DE HORAS`), linha 2.
- **Decisão adotada:** **Opções (A) + (B):** novos planos mantêm consistência estrutural (`meta semanal = soma das diárias`); na importação histórica, preserva-se o snapshot de **50h** exibido (`B2:I2`) com alerta de divergência frente a `I2` (42h).
- **Evidência:** `B2='PLANO DE ESTUDO'!B24` (6h); `C2:F2=08:00` (constantes, terça a sexta); `G2='PLANO DE ESTUDO'!L24` (6h); `H2='PLANO DE ESTUDO'!N24` (6h); `I2='PLANO DE ESTUDO'!N25` (42h). Soma das metas diárias exibidas = `6 + 4×8 + 6 + 6 = 50h`, divergente de `I2 = 42h` e das 6h/dia do plano.
- **Descrição:** a linha 2 foi parcialmente alterada (8h em `C2:F2` como constante) sem atualizar `I2`/plano. O percentual (`K=J/I`) usa 42h; as metas diárias são apenas exibição, mas induzem a leitura errada.
- **Impacto:** M04 (exibição das metas diárias e do alerta de 90%), M10 (dashboard).
- **Opções:**
  - (A) corrigir a exibição para 06:00 em todos os dias (alinhando ao plano de 42h), mantendo 42h em `I2` — afeta só a apresentação;
  - (B) manter as metas exibidas (50h) como snapshot importado e exibir alerta de divergência com `I2`;
  - (C) adotar 50h como meta semanal (soma das metas diárias) — altera todos os percentuais históricos;
  - (D) permitir meta diária por dia no plano e calcular a meta semanal como soma (alinhando estrutura).
- **Recomendação técnica:** (A) para novos planos (consistência estrutural) + (B) na importação histórica, preservando o snapshot e alerta; a escolha da meta oficial depende de `PD-006`.
- **Decisão necessária até:** Fase 0 / Fase 3 (M04).
- **Regras afetadas:** `RN-CH-01`, `RN-CH-02`, `RN-PE-02`; testes `TE-11`, `TE-12`.
- **Pergunta objetiva:** as metas diárias de 8h em `C2:F2` foram intencionais? Qual meta semanal deve valer?
### PD-008 — Estratégia 120 questões (10 disciplinas) × 108 questões (5 disciplinas)
- **Status:** **Decidida** (21/12/2026) · **Prioridade:** Bloqueante · **Origem:** aba 2, `image2.png` (ESTRATÉGIA DE ESTUDO PF), `image3.jpg`, `S33:S34`.
- **Decisão adotada:** **Opção (C):** estratégias de questões versionadas, apenas uma ativa por vez; ambas (`image2` 120q/10 disciplinas e `image3` 108q/5 disciplinas) importadas e rotuladas sem mesclagem.
- **Evidência:**
  - `image2`: 3 grupos, 10 disciplinas, ordem global 1–10: Grupo 1 — Português 24, Informática 36, Contabilidade 24, RAC. LÓGICO 10 (total 94); Grupo 2 — Estatística 10, Constitucional 4, Administrativo 4 (total 18); Grupo 3 — Penal 2, Proc. Penal 3, Leg. Especial 3 (total 8). **Total 120 questões.**
  - `image3`: Informática 36 (dificuldade I), Português 24 (II), Contabilidade 24 (III), Estatística 12 (III), RLM 12 (I); ciclo `Contabilidade → Estatística → Português → Informática → RLM → Contabilidade`; legenda `I Fácil / II Médio / III Difícil`. **Total 108 questões em 5 disciplinas.**
  - `S33 = 'OBS:. Estatística 12 Questões'` e `S34 = 'OBS:. RLM 12 Questões'` reforçam 12/12 para Estatística e RLM (não 10/10).
- **Descrição:** duas versões incompatíveis da estratégia de questões; a segunda não cobre Direito (Constitucional, Administrativo, Penal, Proc. Penal, Leg. Especial) e muda RLM e Estatística de 10 para 12.
- **Impacto:** M03 (estratégia), dashboard, possíveis metas de questões dos simulados.
- **Opções:** (A) `image2` (120 questões/10 disciplinas) é a vigente; (B) `image3` (108 questões/5 disciplinas, com ciclo e dificuldade) é a vigente; (C) ambas são versões históricas e o sistema permite cadastrar múltiplas versões, com apenas uma ativa; (D) mesclar (ex.: 120 questões com RLM/Estatística = 12) — **não recomendado**, pois totalizaria 124 e não corresponde a nenhuma evidência.
- **Recomendação técnica:** (C) com versionamento; a versão ativa precisa ser escolhida pelo usuário; ambas importadas e rotuladas (`PLANO_ESTUDO_IMAGE2`, `PLANO_ESTUDO_IMAGE3`), sem mesclagem.
- **Decisão necessária até:** Fase 0 / Fase 5 (M03).
- **Regras afetadas:** `RN-PE-06`, `RN-PE-07`; testes `TE-07`.
- **Pergunta objetiva:** qual estratégia está vigente e o sistema deve suportar mais de uma versão?
### PD-009 — Blocos de foco: 3 matérias × 4 disciplinas listadas
- **Status:** **Decidida** (21/12/2026) · **Prioridade:** Bloqueante · **Origem:** aba 2, `H26:N28` e `H30:J33`.
- **Decisão adotada:** **Opção (C):** blocos de foco como N itens independentes (`DisciplinaTexto`, `Carga`, `Blocos`, `DuracaoBloco`, `Ordem`), preservando as 4 disciplinas importadas sem vínculo obrigatório à grade (histórico: 7 registros = 3 `POSICAO` + 4 `DISCIPLINA_PRIORIZADA`; manter coerência com `H26:J33`).
- **Evidência:** `H26:N28` define `1° Matéria | 2h30 | 3 Blocos | 50 min`, `2° Matéria | 2h | 3 Blocos | 40 min`, `3° Matéria | 1h30 | 3 Blocos | 30 min`. `H30:J33` lista 4 disciplinas/cargas: Contabilidade 2h30, Português 2h, Informática 1h30, RLM 1h30. Nenhum vínculo com a grade de `B5:N16`.
- **Descrição:** a estrutura prevê 3 posições de matéria, mas há 4 disciplinas com cargas; possível que a 4ª posição seja a de 1h30 (duas disciplinas empatadas) ou que uma delas seja um bloco extra fora da estrutura. A grade diária também não corresponde (ex.: 2h de Português, 2h de Informática).
- **Impacto:** modelagem da estratégia/plano e exibição dos blocos de foco.
- **Opções:** (A) `H30:J33` é apenas lista informativa/legada e não deve ser carregada como regra; (B) os blocos são 3 posições e a 4ª disciplina é uma alternativa de mesma carga (ex.: 1h30 para Informática ou RLM); (C) permitir N blocos configuráveis (1..n), sendo as 4 disciplinas registros independentes da posição; (D) usar as cargas de `H30:J33` para substituir as posições da grade.
- **Recomendação técnica:** (C) — representar como itens independentes `DisciplinaTexto`, `Carga`, `Blocos`, `DuracaoBloco`, `Ordem`; sem vínculo obrigatório com a grade; exibir os dados exatamente como na planilha.
- **Decisão necessária até:** Fase 0 / Fase 5 (M03).
- **Regras afetadas:** `RN-PE-05`; testes `TE-06`.
- **Pergunta objetiva:** como interpretar as 4 disciplinas de `H30:J33` frente às 3 posições de `H26:N28`?
### PD-010 — Imagens da aba 8 sem dados estruturados
- **Status:** Aberta · **Prioridade:** Média · **Origem:** aba 8 (`PLANEJAMENTO DAS MATERIAS`), `image4.jpg` e `image5.png`.
- **Evidência:** a aba não tem células preenchidas. `image4` mostra 3 faixas de disciplinas de segunda a sábado (faixa 1: Português, Informática, Contabilidade, Português, Informática, Contabilidade; faixa 2: RLM, Estatística, Informática, RLM, Estatística, Informática; faixa 3: Constitucional, Administrativo, Constitucional, Administrativo, Constitucional, Administrativo). `image5` mostra apenas as 2 primeiras faixas. Sem horários, dias da semana formais ou quantidades.
- **Descrição:** planejamento visual sem estrutura, sem vínculo com a grade de `PLANO DE ESTUDO` e sem indicação de qual imagem é a vigente.
- **Impacto:** M03; risco de baixo valor e alto esforço de modelagem.
- **Opções:** (A) não implementar no MVP (apenas manter as imagens como anexo/observação documental); (B) modelar um planejamento visual simples (3 faixas × 6 dias) como rascunho do plano semanal; (C) transformar em grade completa com horários definidos pelo usuário.
- **Recomendação técnica:** (A) no MVP; registrar as imagens em `docs` e no máximo exibir como referência.
- **Decisão necessária até:** Fase 0 / Fase 5 (M03).
- **Regras afetadas:** `RN-PE-09`; testes `TE-07`.
- **Pergunta objetiva:** o planejamento visual das imagens deve virar funcionalidade ou ficar fora do escopo?

### PD-011 — Formatação condicional quebrada do Plano de Estudo
- **Status:** Aberta · **Prioridade:** Baixa · **Origem:** aba 2 (`PLANO DE ESTUDO`), 20 regras `cellIs equal` com literais `"C1"`, `"C2"`, `"C3"`, `"C4"` e preenchimentos laranja/theme.
- **Evidência:** intervalos como `A1:Z3`, `A4`, `B4:B6`, `C4:M1000`, `N4:N25`, `O4:O1000`, `A6:A1000`, `B8:B20`, `B22:B1000`, `N27:N1000`, `A5`, `B7:D7`, `L7`, `B21`; a regra compara o valor da célula com os literais `"C1"`..`"C4"` — provavelmente restos de uma legenda de classificação (`C1`–`C4`) removida. Não têm efeito útil aparente.
- **Descrição:** legado quebrado; não é regra de negócio.
- **Impacto:** apenas visual no Excel; não afeta cálculos.
- **Opções:** (A) descartar na importação; (B) reinterpretar `C1..C4` como prioridade/classificação de disciplina (sem evidência do significado).
- **Recomendação técnica:** (A) — descartar e registrar alerta de importação.
- **Decisão necessária até:** Fase 5 (M03).
- **Regras afetadas:** `RN-PE-01` (registro de legado em `ANALISE-COMPLETA-EXCEL.md` §4.5).
- **Pergunta objetiva:** confirmar que a formatação condicional `"C1".."C4"` pode ser descartada.

### PD-012 — Status dos tópicos em `GERENCIAMENTO` sem domínio
- **Status:** **Decidida** (21/12/2026) · **Prioridade:** Bloqueante · **Origem:** aba 3 (`GERENCIAMENTO`), coluna `C STATUS`.
- **Decisão adotada:** **Opção (A) evoluível:** `status_texto` como texto livre com tamanho validado e sugestões na UI; evolução futura para enum configurável por usuário no SaaS.
- **Evidência:** coluna `C` existe nos 21 blocos, mas está vazia em toda a aba; não há validação de dados, lista ou formatação condicional associada; os tópicos ativos são 77 (blocos 1–10).
- **Descrição:** não há definição de status (ex.: não iniciado, estudando, revisar, concluído), nem transições. O status é texto livre no Excel.
- **Impacto:** modelo (`DesempenhoTopico.StatusTexto`), filtros, possíveis alertas/regras e UI de gerenciamento.
- **Opções:** (A) manter texto livre (fiel ao legado) e evoluir depois; (B) definir lista fechada de status com transições (precisa de uma decisão de negócio); (C) não expor status no MVP.
- **Recomendação técnica:** iniciar com texto livre validado por tamanho; opcionalmente oferecer sugestões de valores; converter para enum somente após definição formal. A modelagem em `MODELO-DE-DADOS.md` já usa `status_texto`.
- **Decisão necessária até:** Fase 3 (M02).
- **Regras afetadas:** `RN-GE-05`; testes `TE-08`.
- **Pergunta objetiva:** quais são os status válidos para um tópico e há transições/obrigatoriedades?
### PD-013 — Formatação condicional inválida `se+$H$4<50%`
- **Status:** Aberta · **Prioridade:** Média · **Origem:** aba 3 (`GERENCIAMENTO`), 21 regras `expression`.
- **Evidência:** fórmula literal `se+$H$4<50%` (texto em português dentro de fórmula), preenchimento vermelho `FFFF0000`, aplicada em `B4:B11` … `B431:B462`; referência fixa `$H$4` para todos os blocos. A fórmula é inválida no Excel e não produz efeito.
- **Descrição:** a intenção aparente é destacar tópicos com rendimento abaixo de 50%, mas não há evidência de que o limite seja 50% para tópicos (o 50% aparece na aba 1 para nível; na aba 3 não há outro registro).
- **Impacto:** visual/alerta em M02; não afeta cálculo de rendimento.
- **Opções:** (A) implementar alerta de rendimento `< 50%` por tópico (com limiar configurável) como funcionalidade; (B) não implementar; (C) adotar outro limiar (ex.: `< 60%`).
- **Recomendação técnica:** (A) com limiar configurável (padrão 50%) e destaque visual discreto, registrando que a origem é uma intenção não funcional do legado; se o usuário não confirmar, (B).
- **Decisão necessária até:** Fase 3 (M02).
- **Regras afetadas:** `RN-GE-06`; testes `TE-09`.
- **Pergunta objetiva:** o sistema deve destacar tópicos com rendimento abaixo de 50%?

### PD-014 — Semântica das revisões 1ª–5ª
- **Status:** Aberta · **Prioridade:** Alta · **Origem:** aba 3 (`GERENCIAMENTO`), colunas `I:M` (`1ª`..`5ª`).
- **Evidência:** cabeçalhos `1ª`, `2ª`, `3ª`, `4ª`, `5ª` nas colunas `I:M`; mesclas `I{total}:M{total}` nas linhas de total; nenhuma célula preenchida em `I:M`; nenhuma fórmula, validação ou CF; não há coluna de data.
- **Descrição:** não é possível saber se cada coluna representa uma revisão concluída (flag), uma data planejada/realizada, um contador ou uma anotação.
- **Impacto:** modelo (`topicos_revisoes` com `concluida` + `data` opcional), UI e possíveis automações futuras.
- **Opções:** (A) marcas booleanas “revisão n realizada” (1..5); (B) data de realização por revisão (com flag implícita quando preenchida); (C) ambas: flag + data opcional; (D) contador de revisões (0..5).
- **Recomendação técnica:** (C) — suportar `concluida` e `data` opcional, sem cálculo automático de atraso/agendamento nem progressão obrigatória; UI com 5 posições.
- **Decisão necessária até:** Fase 3 (M02).
- **Regras afetadas:** `RN-GE-04`; testes `TE-10`.
- **Pergunta objetiva:** o que cada uma das 5 colunas de revisão registra — marca, data ou contador?

### PD-015 — Blocos vazios, `MATÉRIA 1` e `SELA`
- **Status:** Aberta · **Prioridade:** Média · **Origem:** aba 3 (`GERENCIAMENTO`), blocos 11–21 (linhas 120–463).
- **Evidência:** blocos 11–17: sem matéria no cabeçalho e sem tópicos (linhas de total 149, 180, 211, 242, 273, 304, 335); blocos 18–20: `B='MATÉRIA 1'` sem tópicos (totais 366, 397, 428); bloco 21: `B='MATÉRIA 1'`, único tópico `B457='SELA'` (só `B` e `H457`), total 463. Todos os dados `C:G`/`I:M` vazios e `H` com `#DIV/0!`.
- **Descrição:** blocos-modelo vazios e um resquício `SELA` sem significado evidenciado (não há relação com disciplinas da área).
- **Impacto:** importação (não criar disciplinas/tópicos falsos) e limpeza de legado.
- **Opções:** (A) ignorar blocos 11–20 e importar `SELA` como tópico da disciplina “MATÉRIA 1” apenas para fidelidade, marcado como “provável resíduo”; (B) ignorar todos os blocos 11–21 (inclusive `SELA`) e registrar alerta; (C) importar todos os blocos como disciplinas “MATÉRIA 1” etc.
- **Recomendação técnica:** (B) — importar somente os 10 blocos nomeados (77 tópicos) e gerar alerta `PD-015` com a lista dos blocos ignorados, citando `SELA` como resíduo. (Se o usuário quiser 100% de fidelidade de dados, a opção (A) pode ser ativada.)
- **Decisão necessária até:** Fase 3 (M02).
- **Regras afetadas:** `RN-GE-01`; testes `TE-08`.
- **Pergunta objetiva:** os blocos vazios e o tópico `SELA` devem ser ignorados na importação?

### PD-016 — Lacuna de ~31 semanas, rótulos e resíduos no Controle de Horas
- **Status:** Aberta · **Prioridade:** Alta · **Origem:** aba 4 (`CONTROLE DE HORAS`).
- **Evidência:**
  - linha 45 `17/06 - 23/06` (2024) salta para a linha 46 `29/01 - 02/02` (2025) — cerca de 31 semanas ausentes (o ano 2024 tem 25 semanas registradas e 2025 tem 26);
  - rótulos com erros: linha 27 `12/02 - 17/02` (6 dias), linha 32 `'18/03 -24/03'` (sem espaço), linha 46 `29/01 - 02/02` (5 dias), espaços finais nas linhas 15, 28 e 72; ausência de ano no rótulo;
  - `H71='PROVA FINAL'` (texto no lugar de duração) e `A72='FIM '`;
  - linhas 73–200: resíduos `A73:A200` com textos `'69'`..`'196'`; `I5:I157` com `=$I$2`, `J5:J200` e `K5:K200` geram `#DIV/0!` a partir da linha 158.
- **Descrição:** o histórico tem lacuna temporal, rótulos inconsistentes e resíduos de fórmula; os valores de horas das 67 semanas são válidos, mas o período não é contíguo.
- **Impacto:** importação, séries temporais/dashboard, total por ano.
- **Opções:** (A) importar as 67 semanas como estão, preservando o rótulo bruto e o ano, com alertas e sem preencher a lacuna; (B) tentar reconstruir datas e criar semanas faltantes com zero; (C) corrigir rótulos automaticamente.
- **Recomendação técnica:** (A) — preservar os 67 registros; armazenar `rotulo_periodo` bruto + `data_inicio`/`data_fim` quando o rótulo for válido (e alerta quando não for); ignorar linhas 73–200 e o texto `'PROVA FINAL'`; opcionalmente exibir “lacuna de ~31 semanas entre 23/06/2024 e 29/01/2025” no dashboard. Não inventar semanas.
- **Decisão necessária até:** Fase 3 (M04).
- **Regras afetadas:** `RN-CH-03`, `RN-CH-05`; testes `TE-13`, `TE-14`.
- **Pergunta objetiva:** confirmar que a lacuna e os rótulos inválidos devem ser preservados com alertas, sem reconstrução automática.

### PD-017 — Semântica de `TOTAL QUE FALTAM`
- **Status:** **Decidida** (21/12/2026) · **Prioridade:** Bloqueante · **Origem:** aba 5 (`REVISÃO PDF PROJETO MISSÃO`), `G2`.
- **Decisão adotada:** **Opção (A) + métrica complementar:** mantém a fórmula legada `1 − média(progressos)` = **56,94%** como KPI legado rotulado e exibe **Pendentes reais: 102/147 (69,39%)** como indicador principal/ponderado.
- **Evidência:** `G2 = 1-(SUM(F2:F13)/COUNTA(F2:F13))` → `0,5693945503` (56,94%). `F = Lidos/TotalPDFs`. Resultado é `1 − média aritmética simples dos 12 percentuais`. Valores de referência: total de PDFs `B = 147`, lidos `C = 45`, pendentes reais `B−C = 102` (**69,39%**); soma da coluna `D` = **91** por causa de `D13=0` (**61,90%**). O rótulo “TOTAL QUE FALTAM” está na coluna `G` acima de `G2`, sem unidade explícita.
- **Descrição:** o indicador original mistura “falta” (percentual) com média simples (não ponderada), dando peso igual a disciplinas com 1 PDF e com 31 PDFs. Há três leituras possíveis: 56,94% (fórmula original), 69,39% (ponderado real) ou 61,90% (ponderado com D).
- **Impacto:** KPI da tela de PDFs e dashboard; relatórios de progresso.
- **Opções:** (A) manter a fórmula original `1 − média(progressos)` como KPI oficial “Total que faltam”, exibindo o rótulo explícito e a pendência ponderada como indicador secundário; (B) substituir por `pendentes reais / total de PDFs` = `Σ(B−C)/ΣB` (69,39%), tratando o original como defeito; (C) usar `1 − ΣLidos/ΣTotal` (equivalente a B); (D) exibir os três valores com rótulos distintos.
- **Recomendação técnica:** (A) para fidelidade ao legado + exibir `Pendentes reais: 102 de 147 (69,39%)` como métrica complementar; a versão (D) é aceitável se o usuário preferir transparência total.
- **Decisão necessária até:** Fase 0 / Fase 6 (M08), com impacto em Fase 7 (M10).
- **Regras afetadas:** `RN-RP-03`; testes `TE-15`, `TE-16`, `TE-17`.
- **Pergunta objetiva:** qual indicador deve ser o oficial para “TOTAL QUE FALTAM” e como rotular os demais?
### PD-018 — `D13 = 0` constante (Arquivologia)
- **Status:** **Decidida** (21/12/2026) · **Prioridade:** Bloqueante (com PD-017) · **Origem:** aba 5, `D13`.
- **Decisão adotada:** **Opção (C):** preserva `pendentes_importado = 0` em Arquivologia (`D13`) para auditoria/fidelidade, mas calcula `pendentes = B − C = 11` na leitura e exibe alerta de divergência.
- **Evidência:** `D2:D12 = B-C`; `D13` é a constante `0.0`, mas `B13=11` e `C13=0` (Arquivologia). Pela regra, `D13` deveria ser 11; a soma de `D` (91) fica 11 abaixo da pendência real (102).
- **Descrição:** célula hardcoded que não segue a fórmula das outras 11 linhas.
- **Impacto:** totais de pendências, KPI, importação.
- **Opções:** (A) corrigir na importação para `D = B−C = 11` (total 102), registrando alerta de divergência; (B) preservar o valor importado `0` (total 91) como snapshot fiel, exibindo alerta; (C) preservar `0` como `pendentes_importado` e calcular `pendentes` = 11 na leitura.
- **Recomendação técnica:** (C) — armazenar `pendentes_importado = 0` (se divergente) e calcular pendentes pela regra `B−C = 11`; o KPI original de D pode ser reproduzido com o valor importado. Confirmar se o total exibido deve ser 102 ou 91.
- **Decisão necessária até:** Fase 0 / Fase 6 (M08).
- **Regras afetadas:** `RN-RP-01`; testes `TE-16`.
- **Pergunta objetiva:** o valor `D13=0` era um erro a corrigir (pendentes de Arquivologia = 11) ou deve ser mantido como está?
### PD-019 — Validação de dados obscura e não bloqueante
- **Status:** Aberta · **Prioridade:** Baixa · **Origem:** aba 5, validação customizada em `B2:D13` e `F2:G13`.
- **Evidência:** fórmula `AND(ISNUMBER(B2),(NOT(OR(NOT(ISERROR(DATEVALUE(B2))), AND(ISNUMBER(B2), LEFT(CELL("format", B2))="D")))))`; `showErrorMessage=False`, `allowBlank=1`, `showDropDown=1`. Na prática aceita qualquer entrada; tenta (de forma confusa) rejeitar textos que pareçam datas.
- **Descrição:** a DV não bloqueia nada e não representa uma regra de negócio clara.
- **Impacto:** entrada de dados em M08; não é regra confirmada.
- **Opções:** (A) descartar e aplicar validações propostas da especificação (`B ≥ 0`, `0 ≤ C ≤ B`, datas válidas); (B) manter regra exótica sem efeito; (C) investigar intenção original (não há documentação).
- **Recomendação técnica:** (A); registrar em importação como alerta de legado.
- **Decisão necessária até:** Fase 6 (M08).
- **Regras afetadas:** `RN-CT-04`, `RN-RP-01`, `RN-RP-02`.
- **Pergunta objetiva:** confirmar o descarte da validação legada e a adoção das validações propostas.

### PD-020 — Escopo/baixa evidência de Materiais, Análise de Matérias e Planejamento das Matérias
- **Status:** Aberta · **Prioridade:** Alta · **Origem:** abas 6 (`MATERIAL DE ESTUDO`), 7 (`ANÁLISE DE MATÉRIAS`) e 8 (`PLANEJAMENTO DAS MATERIAS`).
- **Evidência:**
  - aba 6: 1 registro (`A2` com quebra de linha `"Português\nVariados: Domínio Da Estrutura Diafórica"`, `B2='PDF'`, `C2='Aula 1 – Compreensão e Interpretação de Textos Gêneros'`; D:F vazias); sem fórmulas/validações;
  - aba 7: 3 linhas (A2:A4 = temas de Contabilidade; `B='Contabilidade '`; `E='concluido'`); datas/revisão/observações vazias; sem fórmulas/validações; status livre;
  - aba 8: sem células; apenas 2 imagens (ver `PD-010`).
- **Descrição:** abas com pouquíssimos dados e nenhuma regra explícita; não há vínculo com disciplinas das demais abas. A planilha não permite inferir comportamento (cálculos, status, agregações).
- **Impacto:** definição de escopo do MVP (M08/M03) e esforço de desenvolvimento.
- **Opções:** (A) incluir as três funcionalidades com cadastro livre + validações propostas (esforço moderado, baixo risco de regra); (B) incluir apenas `MATERIAL DE ESTUDO` + `ANÁLISE DE MATÉRIAS` e deixar o planejamento visual fora; (C) deixar as abas 6–7 fora do MVP (apenas importar/exibir histórico em modo leitura).
- **Recomendação técnica:** (A) para cadastro simples de materiais e análise (sem regras inventadas) e manter planejamento visual fora (PD-010); se o escopo precisar ser reduzido, (B).
- **Decisão necessária até:** Fase 6 (M08), com decisão de escopo preferencialmente na Fase 0.
- **Regras afetadas:** `RN-ME-01`, `RN-AM-01`, `RN-PE-09`; testes `TE-26`, `TE-27`.
- **Pergunta objetiva:** quais dessas abas entram no MVP e quais campos/validações devem existir?

### PD-021 — Raio X: linha LP 74 sem B/D e revisões mistas
- **Status:** Aberta · **Prioridade:** Média · **Origem:** aba 9 (`RAIO X PF`).
- **Evidência:**
  - linha 74 `Classes de palavras `: `C74=0.13`, mas `B74` e `D74` vazios; a soma de `C` da disciplina Língua Portuguesa sobe para 1,11;
  - coluna `E REVISÃO`: 20 datas entre 2024 e 2025, 1 texto `E61='Data mining 30/05'` e 10 cabeçalhos; as datas não cobrem todos os tópicos;
  - títulos com espaços à esquerda/direita (`' Língua Portuguesa '`, `'Noções de Direito Constitucional '`, `' Noções de Direito Processual Penal '`).
- **Descrição:** exceção de dado sem quantidade correspondente, campo de revisão heterogêneo e inconsistências de formatação.
- **Impacto:** importação, recálculo (se adotado) e exibição do snapshot.
- **Opções:** (A) importar `quantidade = null`, preservar `percentual = 0,13`, `acumulado = null` e exibir alerta (fiel); (B) descartar a linha 74; (C) inferir quantidade 13% de 1.970 = 256,1 (não recomendado, valor não inteiro e inventado).
- **Recomendação técnica:** (A); normalizar apenas espaços nos nomes canônicos (guardando o texto original) e tratar `E61` como texto de revisão preservado; não alterar arredondamentos (soma de C ≠ 1,00 é esperada).
- **Decisão necessária até:** Fase 2 (M07).
- **Regras afetadas:** `RN-RX-02`, `RN-RX-03`, `RN-RX-04`; testes `TE-18`..`TE-21`.
- **Pergunta objetiva:** confirmar a preservação da linha 74 com alerta e do texto `Data mining 30/05` como revisão textual.

### PD-022 — Raio X como snapshot histórico ou previsão
- **Status:** Aberta · **Prioridade:** Alta · **Origem:** aba 9 (`RAIO X PF`).
- **Evidência:** 0 fórmulas; 174 tópicos; 173 com quantidade (total 6.350); percentuais/acumulados estáticos arredondados a 2 casas; 10 blocos de disciplinas (inclui Redação Oficial, que não aparece na aba 3/2); títulos e revisões sem data de referência da prova.
- **Descrição:** a planilha não informa a fonte do Raio X (edital? provas anteriores? estimativa?). Usá-lo como previsão para prova futura não é suportado pelos dados.
- **Impacto:** modelagem (snapshot versionado), UI (rótulos “Snapshot”, “histórico”), recálculo.
- **Opções:** (A) tratar como snapshot histórico imutável e permitir novos snapshots (recomendado); (B) permitir edição e recálculo dinâmico dos percentuais/acumulados; (C) tratar como meta de estudo (pesos para planejamento).
- **Recomendação técnica:** (A) com criação de novos snapshots; se o usuário optar por (B), recalcular com arredondamento half-up a partir das quantidades, mantendo o snapshot original intacto.
- **Decisão necessária até:** Fase 2 (M07).
- **Regras afetadas:** `RN-RX-04`; testes `TE-20`, `TE-21`.
- **Pergunta objetiva:** o Raio X PF é um retrato histórico fixo ou deve ser editável/recalculado?

### PD-023 — Fórmula de `Pontos Liquidos` para `F > 0`
- **Status:** **Decidida** (21/12/2026) · **Prioridade:** Bloqueante (para cálculo automático) · **Origem:** aba 10 (`FINAL`), `G5:G38`.
- **Decisão adotada:** **Opção (A):** `Pontos Liquidos` como campo manual opcional (`G = 0` automático apenas quando `questoes = 0`), preservando os 18 pares históricos (`F > 0`).
- **Evidência:** `F` (Questões) e `G` (Pontos Liquidos) preenchidos somente nas linhas 5–38 (34 linhas): 16 com `F=0` e `G=0`; 18 com `F>0` e `G` variado. Pares (`A` videoaula, `F`, `G`): `(7,5,4)`, `(10,20,14)`, `(1,11,7)`, `(15,10,6)`, `(4,10,6)`, `(11,15,5)`, `(7,20,2)`, `(10,20,-4)`, `(13,22,2)`, `(11,39,17)`, `(6,46,18)`, `(7,22,-6)`, `(10,40,14)`, `(12,58,0)`, `(24,33,5)`, `(5,5,1)`, `(10,41,7)`, `(4,1,1)`. Há valores negativos (`-4`, `-6`) e `G=0` com `F=58`; não há fórmula nem coluna de acertos/erros.
- **Descrição:** não é possível derivar `G` de `A`, `F` ou `H`: mesmos `A=10, F=20` produzem `G=14` e `G=-4`. A regra só é conhecida para `F=0 → G=0` (16/16).
- **Impacto:** M09 (diário de aulas), M10 (totais de pontos líquidos), importação.
- **Opções:** (A) manter `pontosLiquidos` como entrada manual (o sistema só força `0` quando `questoes = 0`) até que o usuário forneça a fórmula/regra; (B) o usuário informa a fórmula (ex.: `certas − k×erradas`, penalização de erradas, etc.) e o sistema calcula; (C) remover os campos do MVP.
- **Recomendação técnica:** (A) no MVP — campo manual opcional, com validação numérica; `G=0` automático apenas quando `F=0`. Se a fórmula for informada, implementar em fase posterior com testes de equivalência sobre os 18 pares.
- **Decisão necessária até:** Fase 6 (M09).
- **Regras afetadas:** `RN-AA-04`; testes `TE-28`, `TE-29`.
- **Pergunta objetiva:** existe uma fórmula para `Pontos Liquidos` (e qual)? Ou o campo deve continuar manual?
### PD-024 — Campos I/J vazios, F/G até linha 38, H até 52, salto do dia 55
- **Status:** Aberta · **Prioridade:** Alta · **Origem:** aba 10 (`FINAL`).
- **Evidência:**
  - `I` (Horas Líquidas) e `J` (Horas estudadas) nunca preenchidas (apenas `J86=' '`);
  - `F` e `G` param na linha 38 (data 2024-03-08), enquanto `A`–`E` seguem até a linha 88;
  - `H` (Repo Aula) preenchido só nas linhas 5–52, sempre `A−D`;
  - `C` (dia): sequência 1..85 com salto em `C59=56` (falta o dia 55; `C58=54`); a linha 59 corresponde a 2024-03-29 e as datas seguem contíguas, então a partir daí o dia está 1 à frente da data-base 04/02/2024.
- **Descrição:** campos estruturais nunca usados; preenchimento descontinuado sem justificativa; numeração do dia com lacuna.
- **Impacto:** M09, importação, indicadores de horas e consistência temporal.
- **Opções:**
  - (A) manter `horas_liquidas` e `horas_estudadas` como campos opcionais sem cálculo; importar `F/G`/`H` somente onde preenchidos e gerar alerta de descontinuidade; usar `data` como chave temporal e preservar `dia_original` (sem criar dia 55);
  - (B) preencher automaticamente os campos faltantes (ex.: `H=A−D` para linhas 53–88, `I/J` com alguma regra) — **não recomendado sem regra**;
  - (C) descartar as colunas `I/J` do MVP.
- **Recomendação técnica:** (A); documentar em UI que `I/J` são opcionais e sem regra definida; `dia_original` fica como rótulo de importação.
- **Decisão necessária até:** Fase 6 (M09).
- **Regras afetadas:** `RN-AA-03`, `RN-AA-05`, `RN-AA-06`; testes `TE-28`..`TE-30`.
- **Pergunta objetiva:** qual o significado/destino de `Horas Líquidas`, `Horas estudadas` e do preenchimento parcial de `F/G/H`? Confirmar que o dia 55 não deve ser recriado.

### PD-025 — Taxonomia dos status livres de `Revisão Simulados`
- **Status:** **Decidida** (21/12/2026) · **Prioridade:** Bloqueante · **Origem:** aba 11 (`Revisão Simulados`), colunas `B`, `D`, `F`, `H`.
- **Decisão adotada:** **Opções (A) + (C):** preserva exatamente as 13 grafias originais na importação (incluindo `CPC 16`) sem normalização forçada; novos registros usam texto livre com sugestões (datalist).
- **Evidência:** 43 status preenchidos com 13 grafias distintas: `Ok` 15, `Revisar` 6, `ESTUDAR**` 5, `OK` 4, `ok` 2, `Estudar` 2, `Terminar` 2, `Revisar > 100` 2, `Revisar > 50` 1, `Estudar**` 1, `estudar hj` 1, `Estudar 10x mais` 1, `CPC 16` 1. Sem validação, lista, CF ou fórmulas.
- **Descrição:** mistura caixa/acentos, ênfase (`**`), anotações (`estudar hj`, `Estudar 10x mais`), possíveis metas de questões (`Revisar > 100`, `Revisar > 50`) e referência de conteúdo (`CPC 16` aparece na linha do tópico `Comitê de Pronunciamentos Contábeis (CPC 00 ok, 01, 04, 12, 16, ...)`). O sistema não pode inferir equivalências sem decisão.
- **Impacto:** M06 (modelo, filtros, indicadores), importação.
- **Opções:**
  - (A) manter texto livre no MVP, preservando exatamente as 13 grafias, sem normalizar nem contar “concluídos”;
  - (B) definir taxonomia canônica (ex.: `PENDENTE`, `ESTUDAR`, `REVISAR`, `REVISADO`, `CONCLUIDO`) com mapeamento aprovado das 13 grafias e tratamento de `CPC 16` como observação;
  - (C) texto livre + sugestões de padronização (datalist) sem bloquear.
- **Recomendação técnica:** (A) para importação fiel e (C) para novos registros; somente migrar para enum após o usuário aprovar o mapeamento (B). `CPC 16` nunca deve ser contado como status concluído sem decisão.
- **Decisão necessária até:** Fase 4 (M06).
- **Regras afetadas:** `RN-AS-02`; testes `TE-31`.
- **Pergunta objetiva:** quais são os status canônicos e como mapear as 13 grafias (incluindo `CPC 16`)?
### PD-026 — Alcance da observação `20 Questões de cada assunto`
- **Status:** Aberta · **Prioridade:** Baixa · **Origem:** aba 11, `G23='OBS: 20 Questões de cada assunto'`.
- **Evidência:** anotação isolada na coluna `G` (faixa 2, entre blocos), sem célula associada, sem fórmula, sem abrangência.
- **Descrição:** pode ser meta de revisão para um bloco específico (ex.: RLM/Português), para todos os tópicos do checklist ou apenas um lembrete.
- **Impacto:** se virar meta, pode gerar cálculo de questões necessárias (20 × nº de tópicos); não há base para isso.
- **Opções:** (A) exibir como observação geral do checklist, sem cálculo; (B) associar a um bloco/tópico específico (a definir); (C) transformar em meta de questões por tópico (definir regra de contagem).
- **Recomendação técnica:** (A).
- **Decisão necessária até:** Fase 4 (M06).
- **Regras afetadas:** `RN-AS-03`; testes `TE-31`.
- **Pergunta objetiva:** a observação é apenas informativa ou deve gerar alguma meta/cálculo?

### PD-027 — Normalização de disciplinas/tópicos entre abas
- **Status:** **Decidida** (21/12/2026) · **Prioridade:** Bloqueante · **Origem:** todas as abas.
- **Decisão adotada:** **Opção (A):** catálogo canônico com 10 disciplinas + tabela de aliases explícita (`LP`, `NDA`, `NDC`, `NDP`, `NDPP`, `LE`, `EST`, `RLM`, `INF`, `CG`) e normalização de caixa/acento/espaço; divergências vão para fila de revisão na importação.
- **Evidência (exemplos):** `Lingua portuguesa` (aba 1) × `Língua Portuguesa` (aba 2) × `LÍNGUA PORTUGUESA` (aba 3) × `Português` (abas 2, 4, 5, 11) × ` Língua Portuguesa ` (aba 9); `Estatítisca` (abas 1) × `Estatística` × `ESTATÍSTICA`; `Raciocínio Logico ` (espaço final) × `RACIOCÍNIO LÓGICO` × `RLM`; `Leis dos Orgãos` × `Legislação Especial` × `Leis Especiais`; `Direito Administrativo` × `Direto Administrativo` (grafia divergente) × `NOÇÕES DE DIREITO ADMINISTRATIVO`; `Noções de Direto Constitucional` [sic] (aba 11) × `Noções de Direito Constitucional`; `Contabilidade` × `Contabilidade Geral`; `Direito Proc Penal` × `NOÇÕES DE DIREITO PROCESSUAL PENAL`; `Redação Oficial` aparece na aba 9 mas não na aba 3; `Tecnologia da Informação`/`Sistema de informação`/`Informática` na aba 1 etc.
- **Descrição:** não há integridade referencial; o mesmo nome pode designar entidades distintas ou a mesma entidade com grafias diferentes. O catálogo canônico e os critérios de correspondência são decisão de negócio (aliases, normalização de caixa/acentos/espaços, siglas).
- **Impacto:** importação (mapeamento de todas as abas), catálogo, consolidação de tópicos, filtros e dashboards.
- **Opções:**
  - (A) catálogo canônico com 10 disciplinas (lista de `GERENCIAMENTO`/`PLANO DE ESTUDO Q3:S13`) + tabela de aliases aprovada pelo usuário; normalização automática apenas de caixa/acentos/espaços e correspondência exata por nome/alias; divergências geram alerta e fila de resolução;
  - (B) manter nomes originais por aba, sem unificar (relatórios fragmentados);
  - (C) normalização automática agressiva por similaridade (risco de associações erradas).
- **Recomendação técnica:** (A) — normalizar para comparação (minúsculas, sem acento, espaços colapsados, `\n` → espaço); mapear aliases explícitos (inclusive siglas `LP`, `NDA`, `NDC`, `NDP`, `NDPP`, `LE`, `EST`, `RLM`, `INF`, `CG`); nunca unir automaticamente por similaridade sem registro de alias; `Disciplina` adicional `Redação Oficial` e temas de `RAIO X`/`Revisão Simulados` podem ser disciplinas canônicas adicionais ou aliases (decidir).
- **Decisão necessária até:** Fase 0 (lista inicial de aliases) / Fase 2 (M01).
- **Regras afetadas:** `RN-CT-02`; testes `TE-08`, `TE-22`, `TE-23`.
- **Pergunta objetiva:** qual é a lista canônica de disciplinas e quais aliases/mapeamentos devem ser usados?
### PD-028 — Usuários, autenticação e multiusuário (SaaS)
- **Status:** **Decidida** (21/12/2026) · **Prioridade:** Bloqueante · **Origem:** transversal (não existe na planilha).
- **Evidência:** a planilha original era um arquivo local pessoal, sujeito a corrupção e lentidão na abertura. O sistema será evoluído para um produto **SaaS multiusuário**.
- **Descrição:** requisito de segurança, propriedade e isolamento completo dos dados por usuário/tenant (`usuario_id`), com múltiplos métodos de acesso e verificação de conta.
- **Decisão adotada:** **Opções (B) + (C) combinadas — Modelo SaaS multiusuário com isolamento estrito por `usuario_id` em todas as tabelas de domínio**, contemplando:
  1. **Cadastro e login local:** `userName` ou e-mail + senha (hash via ASP.NET Core Identity / Argon2 ou PBKDF2);
  2. **Confirmação de e-mail por OTP de 6 dígitos:** envio por e-mail transacional, expiração em **15 min**, máximo de **5 tentativas**, cooldown de **60 s** para reenvio; conta fica `PENDENTE` até a confirmação;
  3. **Login social / OIDC:** **Google** e **Apple** (OAuth 2.0/OIDC), com criação ou vínculo de conta existente;
  4. **Isolamento de dados:** isolamento estrito por `usuario_id` em todas as tabelas de domínio (`usuario_id` obrigatório, Global Query Filter no EF Core e Row-Level Security no PostgreSQL); nenhuma consulta ou operação pode cruzar dados entre usuários;
  5. **Conformidade:** e-mail transacional e requisitos de LGPD (base legal, minimização, exclusão/anonimização e registro de consentimento).
- **Contrato:** tabelas `usuarios`, `email_verification_codes`, `refresh_tokens` (e `usuarios_logins_externos` para provedores sociais) e endpoints em `/api/v1/auth/*` documentados em `CONTRATOS-API-AUTH.md`.
- **Impacto:** modelo de dados (`usuario_id` em todas as tabelas de domínio), API (`POST /api/v1/auth/register`, `/verify-email`, `/resend-verification-code`, `/login`, `/external/google`, `/external/apple`, `/refresh`, `/logout`), frontend Angular 22 (login, cadastro, OTP, botões sociais, recuperação e logout), infraestrutura de e-mail transacional.
- **Regras afetadas:** `RN-CT-04`; todos os `CA-M*` e testes de identidade/isolamento multi-tenant.

### PD-029 — Offline/PWA/WebView e sincronização
- **Status:** **Decidida** (21/12/2026) · **Prioridade:** Alta · **Origem:** transversal (não existe na planilha).
- **Decisão adotada:** **Opção (A):** PWA instalável com shell/estáticos em cache, **sem escrita offline** no MVP (operações exigem conexão com a API SaaS); implementação completa na Fase 7.
- **Evidência:** nenhuma referência a offline, PWA ou app móvel; a planilha era local (Excel desktop).
- **Descrição:** a stack pede PWA e preparação para WebView/Capacitor, mas não há requisito de uso offline nem de sincronização. Escrita offline exige outbox, idempotência e resolução de conflitos — esforço alto e risco de dados inconsistentes.
- **Impacto:** arquitetura frontend, cache, service worker, estratégia mobile, testes e prazo.
- **Opções:**
  - (A) PWA instalável com shell/estáticos em cache e **sem escrita offline** no MVP; consultas exigem conexão; WebView/Capacitor apenas preparado (sem app nativo no MVP);
  - (B) PWA com cache de leitura offline dos últimos dados (somente leitura);
  - (C) escrita offline com fila de sincronização (outbox) e resolução de conflitos;
  - (D) app nativo/WebView empacotado já no MVP.
- **Recomendação técnica:** (A) no MVP; decidir (B)/(C) apenas se houver necessidade real de uso sem internet (ex.: estudo em local sem sinal). Registrado como decisão de arquitetura (ADR-09/ADR-10 em `ARQUITETURA-TECNICA.md`).
- **Decisão necessária até:** Fase 1 (arquitetura) / Fase 7 (implementação PWA).
- **Regras afetadas:** `RN-CT-04`; requisitos não funcionais da especificação §14.
- **Pergunta objetiva:** qual o escopo offline desejado e quando (se algum dia) haverá app nativo/WebView?
### PD-030 — Estratégia de importação e baseline cache × recálculo
- **Status:** **Decidida** (21/12/2026) · **Prioridade:** Bloqueante · **Origem:** transversal; `xl/workbook.xml` (`calcId=124519`, `fullCalcOnLoad=True`), valores em cache das fórmulas.
- **Decisão adotada:** **Opção (A):** importação via pipeline staging/preview/alertas usando **cache como baseline histórico** + recálculo validado no domínio (alertas de divergência); idempotência por hash SHA-256 do arquivo (mesmo hash retorna o job existente, sem duplicar).
- **Evidência:** o arquivo tem `fullCalcOnLoad=True`: ao reabrir no Excel, as fórmulas podem ser recalculadas e os caches mudariam; os valores usados como linha de base foram lidos do cache gravado. Fórmulas como `G2` (aba 5) e os totais da aba 1/4 têm caches presentes. A planilha contém erros `#DIV/0!`, referências quebradas, resíduos e regras não bloqueantes.
- **Descrição:** decisões necessárias: (1) importar somente os valores em cache ou recalcular na importação; (2) importação idempotente por hash SHA-256?; (3) comportamento em reimportação com o mesmo arquivo; (4) como tratar divergências entre valor em cache e valor recalculado; (5) se o arquivo original deve ser armazenado ou apenas o hash.
- **Impacto:** M01, confiabilidade dos dados históricos, testes de equivalência, reprodução de resultados.
- **Opções:**
  - (A) importar valores em cache como baseline histórico, recalcular derivados no domínio e registrar alerta quando o recálculo divergir do cache (ex.: `D13=0` diverge de `B−C`; `F3:F17` constante 0 coincide); idempotência por hash (mesmo hash retorna o job existente, sem duplicar);
  - (B) importar valores em cache sem recalcular (snapshot congelado) — menor fidelidade às fórmulas;
  - (C) recalcular tudo na importação e usar o recálculo como verdade — pode divergir do cache em `D13` e células vazias;
  - (D) permitir reimportação forçada do mesmo hash (com confirmação), criando nova versão dos dados;
  - (E) não importar o arquivo; cadastrar dados manualmente (não recomendado).
- **Recomendação técnica:** (A) + opção futura (D) controlada por versão; preservar o arquivo original intocado em `docs/` (o upload é opcional e deve ser tratado como dado sensível); congelar os valores em cache em fixtures versionadas de teste antes de qualquer recálculo.
- **Decisão necessária até:** Fase 0 / Fase 2 (M01).
- **Regras afetadas:** `RN-CT-01`, `RN-CT-03`; testes `TE-22`..`TE-25`.
- **Pergunta objetiva:** a importação deve usar o cache como baseline com recálculo validado, e a reimportação do mesmo arquivo deve ser idempotente?
---

## 4. Matriz pendência → documentos/artefatos impactados

| Pendência | `REGRAS-DE-NEGOCIO.md` | `ESPECIFICACAO-FUNCIONAL.md` | `CASOS-DE-USO.md` | `MODELAGEM-DDD.md` / `MODELO-DE-DADOS.md` | `CONTRATOS-API.md` | `PLANO-DE-TESTES-EQUIVALENCIA.md` | `ROADMAP-IMPLEMENTACAO.md` |
|---|---|---|---|---|---|---|---|
| PD-001, PD-002, PD-003 | RN-AF-02/04 | M05 | UC-07 | `simulados_resultados`.limite_excecao | DTO de resultado | TE-01..TE-03 | Fases 4 |
| PD-004, PD-005 | RN-AF-01/07 | M05 | UC-08 | `simulados.ordem`/`numero_original` | `/simulados` | TE-04, TE-05 | Fase 4 |
| PD-006, PD-011 | RN-PE-01..03 | M03 | UC-05 | `planos_*` | `/planos-estudo` | TE-06 | Fase 5 |
| PD-007, PD-016 | RN-CH-01..05 | M04 | UC-06 | `registros_horas_*` | `/controle-horas` | TE-11..TE-14 | Fase 3 |
| PD-008, PD-009, PD-010 | RN-PE-05..09 | M03 | UC-16 | `estrategias_*` | `/estrategias-questoes` | TE-07 | Fase 5 |
| PD-012, PD-013, PD-014, PD-015 | RN-GE-01..06 | M02 | UC-02..UC-04 | `desempenhos_topico`, `topicos_revisoes` | `/topicos` | TE-08..TE-10 | Fase 3 |
| PD-017, PD-018, PD-019 | RN-RP-01..03 | M08 | UC-10 | `progressos_leitura_pdf*` (`pendentes_importado` × `pendentes`) | `/progresso-pdfs` | TE-15..TE-17 | Fase 6 |
| PD-020 | RN-ME-01, RN-AM-01, RN-PE-09 | M08 | UC-09, UC-11 | `materiais_estudo`, `analises_materia` | `/materiais-estudo`, `/analises-materias` | TE-26, TE-27 | Fase 6 |
| PD-021, PD-022 | RN-RX-01..04 | M07 | UC-12 | `snapshots_raio_x`, `itens_raio_x` | `/raio-x-pf` | TE-18..TE-21 | Fase 2 |
| PD-023, PD-024 | RN-AA-01..06 | M09 | UC-13 | `registros_aula` (`pontos_liquidos` manual) | `/registros-aula` | TE-28..TE-30 | Fase 6 |
| PD-025, PD-026 | RN-AS-01..03 | M06 | UC-14 | `checklists_revisao_simulado*` | `/checklists-revisao-simulado` | TE-31 | Fase 4 |
| PD-027 | RN-CT-02 | M01 e todos | UC-01..UC-02 | `disciplinas`, `disciplinas_alias`, `usuario_id`, fila de revisão de aliases | todos | TE-08, TE-22, TE-23 | Fase 2 |
| PD-028 | RN-CT-04 | §2, §14 | todos | `usuario_id` em todas as tabelas de domínio + `usuarios`, `email_verification_codes`, `refresh_tokens`, `usuarios_logins_externos` | `CONTRATOS-API-AUTH.md` (`/api/v1/auth/*`) | testes de API/E2E de auth e isolamento | Fase 1 |
| PD-029 | RN-CT-04 | §14 | — | — | — | E2E PWA/offline (escrita bloqueada) | Fase 7 |
| PD-030 | RN-CT-01, RN-CT-03 | M01 | UC-01 | `importacoes_excel`, `importacoes_alertas`, `importacoes_staging` | `/importacoes/excel` | TE-22..TE-25 | Fase 2 |

> **Linha de base 21/12/2026:** as 13 pendências decididas já têm decisão, impacto e documentos-alvo refletidos na coluna correspondente; as linhas de pendências ainda abertas permanecem como plano de propagação até a decisão.

---

## 5. Critérios para encerrar uma pendência

Uma pendência só pode ser marcada como `Decidida` quando:

1. houver **opção escolhida** registrada (texto objetivo), com data e responsável;
2. os documentos impactados forem atualizados (`REGRAS-DE-NEGOCIO.md`, especificação, casos de uso, modelo de dados/DDD, contratos de API, plano de testes, roadmap);
3. os testes de equivalência afetados (`TE-xx`) forem ajustados ou criados;
4. se a decisão afetar arquitetura, for registrada uma ADR ou atualização em `ARQUITETURA-TECNICA.md`;
5. se a decisão alterar um cálculo/valor histórico, o baseline de fixtures for atualizado com justificativa e o arquivo original continuar intocado (SHA-256 preservado).


---

## 6. Histórico de decisões (preenchido a cada decisão)

| ID | Data | Decisão | Responsável | Documentos atualizados |
|---|---|---|---|---|
| **PD-006** | 21/12/2026 | **Opção (C):** Novos planos definem meta própria alinhada à grade; semanas históricas importadas preservam snapshot de **42h** com alerta informativo da divergência para 67h (sem recalcular o histórico). | Usuário | `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `MODELO-DE-DADOS.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md`, `ROADMAP-IMPLEMENTACAO.md` |
| **PD-007** | 21/12/2026 | **Opções (A) + (B):** Novos planos mantêm consistência estrutural (meta semanal = soma das diárias); na importação histórica, preserva-se o snapshot de 50h exibido com alerta de divergência frente a `I2` (42h). | Usuário | `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `MODELO-DE-DADOS.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md`, `ROADMAP-IMPLEMENTACAO.md` |
| **PD-008** | 21/12/2026 | **Opção (C):** Estratégias de questões versionadas, apenas uma ativa por vez. Ambas (`image2` 120q/10 disciplinas e `image3` 108q/5 disciplinas) importadas e rotuladas sem mesclagem. | Usuário | `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `MODELAGEM-DDD.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md`, `ROADMAP-IMPLEMENTACAO.md` |
| **PD-009** | 21/12/2026 | **Opção (C):** Blocos de foco como N itens independentes (`DisciplinaTexto`, `Carga`, `Blocos`, `DuracaoBloco`, `Ordem`), preservando as 4 disciplinas importadas sem vínculo obrigatório à grade. | Usuário | `REGRAS-DE-NEGOCIO.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md`, `ROADMAP-IMPLEMENTACAO.md` |
| **PD-012** | 21/12/2026 | **Opção (A) evoluível:** `status_texto` inicia como texto livre com tamanho validado e sugestões na UI; evolução futura para enum configurável por usuário no SaaS. | Usuário | `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md` |
| **PD-017** | 21/12/2026 | **Opção (A) + métrica complementar:** Mantém fórmula legada (`1 − média(progressos)` = 56,94%) como KPI legado rotulado e exibe **Pendentes reais: 102/147 (69,39%)** como indicador principal/ponderado. | Usuário | `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `CONTRATOS-API.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md` |
| **PD-018** | 21/12/2026 | **Opção (C):** Preserva `pendentes_importado = 0` em Arquivologia (`D13`) para auditoria/fidelidade, mas calcula `pendentes = B − C = 11` na leitura e exibe alerta de divergência. | Usuário | `REGRAS-DE-NEGOCIO.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md` |
| **PD-023** | 21/12/2026 | **Opção (A):** `Pontos Liquidos` como campo manual opcional (`G = 0` automático apenas quando `questoes = 0`), preservando os 18 pares históricos (`F > 0`). | Usuário | `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `MODELAGEM-DDD.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md` |
| **PD-025** | 21/12/2026 | **Opções (A) + (C):** Preserva exatamente as 13 grafias originais na importação (incluindo `CPC 16`) sem normalização forçada; novos registros usam texto livre com sugestões (datalist). | Usuário | `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md` |
| **PD-027** | 21/12/2026 | **Opção (A):** Catálogo canônico com 10 disciplinas + tabela de aliases explícita (`LP`, `NDA`, `NDC`, `NDP`, `NDPP`, `LE`, `EST`, `RLM`, `INF`, `CG`) e normalização de caixa/acento/espaço; divergências vão para fila de revisão na importação. | Usuário | `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md`, `ROADMAP-IMPLEMENTACAO.md` |
| **PD-028** | 21/12/2026 | **Opções (B) + (C) — SaaS multiusuário:** isolamento estrito por `usuario_id`; login local (`userName` ou e-mail + senha) com confirmação de e-mail via OTP de 6 dígitos (15 min, 5 tentativas, cooldown 60 s); login social Google e Apple (OAuth 2.0/OIDC); e-mail transacional; LGPD. | Usuário | `ESPECIFICACAO-FUNCIONAL.md`, `ARQUITETURA-TECNICA.md`, `MODELAGEM-DDD.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API-AUTH.md`, `CONTRATOS-API.md`, `CASOS-DE-USO.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md`, `ROADMAP-IMPLEMENTACAO.md` |
| **PD-029** | 21/12/2026 | **Opção (A):** PWA instalável com shell e estáticos em cache, **sem escrita offline** no MVP (operações exigem conexão com a API SaaS). Implementação completa na Fase 7. | Usuário | `ARQUITETURA-TECNICA.md`, `ESPECIFICACAO-FUNCIONAL.md`, `CONTRATOS-API.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md`, `ROADMAP-IMPLEMENTACAO.md` |
| **PD-030** | 21/12/2026 | **Opção (A):** Importação via pipeline com staging/preview/alertas usando cache como baseline histórico e recálculo validado no domínio (alertas de divergência). Idempotência garantida por hash SHA-256 do arquivo (mesmo hash retorna o job existente, sem duplicar). | Usuário | `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `MODELO-DE-DADOS.md`, `CONTRATOS-API.md`, `PLANO-DE-TESTES-EQUIVALENCIA.md`, `ROADMAP-IMPLEMENTACAO.md` |
| **PD-031** | 22/12/2026 | **Sem importação de Excel no produto.** O arquivo `.xlsx` é apenas base/referência histórica do que o usuário fazia; o sistema é um software web de estudos para concursos públicos. **Revogadas** todas as regras exclusivas de importação de Excel: `PD-030` (pipeline/staging/alertas/idempotência por hash/baseline de cache), `PD-027` como fila de revisão de importação, preservação de exceções e grafias históricas, `pendentes_importado` e artefatos de importação. Código de `ImportacaoExcel` removido do backend. Demais regras de domínio de estudo permanecem válidas e podem ser simplificadas para o software web. | Usuário | `AGENTS.md` (novo), `.opencode/skill/study-system-builder/SKILL.md`, `REGRAS-DE-NEGOCIO.md`, código (`Domain`, `Application`) |

**Status da Fase 0:** **Concluída em 21/12/2026**. As 13 decisões acima liberam os gates da Fase 0 e passam a valer como contrato congelado desta linha de base. As 17 pendências abertas permanecem registradas para decisão nas fases indicadas. Próximo passo: **Fase 1 — Fundação técnica** (.NET 10 + PostgreSQL/EF Core + Angular 22 PWA + M00 Auth conforme `PD-028` e `CONTRATOS-API-AUTH.md`).
