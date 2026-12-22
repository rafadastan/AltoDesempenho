# Regras de Negócio

**Fonte:** `docs/PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx`  
**Documento de apoio:** `ANALISE-COMPLETA-EXCEL.md`  
**Escopo:** catálogo canônico das regras identificadas na planilha, com evidência, fórmula, exceções e pendências. Nenhuma regra foi inventada ou simplificada.  
**Fase 0 (21/12/2026):** as 13 decisões registradas em `PENDENCIAS-E-DUVIDAS.md` §6 estão refletidas neste catálogo; as regras com pendência decidida trazem a linha **Decisão (PD-xxx)**, que prevalece sobre a descrição original da ambiguidade/conflito.

---

## 1. Como ler este catálogo

Cada regra possui:

- **ID:** `RN-<domínio>-<nn>`.
- **Status:**
  - `Confirmada` — extraída diretamente de fórmula/estrutura/dado da planilha.
  - `Confirmada com exceção` — regra confirmada, mas com exceção localizada.
  - `Inferida` — relação consistente em 100% dos registros, porém sem fórmula explícita.
  - `Parcial` — parte do comportamento é conhecida, parte depende de decisão (`PD`).
  - `Em conflito` — existem duas evidências incompatíveis na planilha.
  - `Defeito/legado` — comportamento técnico quebrado ou resíduo, documentado para não ser confundido com regra de negócio.
  - `Anomalia` — inconsistência de dados que não deve orientar cálculo.
- **Evidência:** aba, célula/intervalo ou fórmula.
- **Pendência:** `PD-xxx` correspondente em `PENDENCIAS-E-DUVIDAS.md`.

**Resumo:** 49 regras catalogadas.

| Grupo | Domínio | Regras | Confirmadas | C/ exceção | Inferidas | Parciais | Conflito | Defeito/legado | Anomalia |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| AF | Aferição de Rendimento | 7 | 3 | 2 | 0 | 0 | 0 | 2 | 0 |
| PE | Plano de Estudo e Estratégia | 9 | 6 | 0 | 0 | 2 | 1 | 0 | 0 |
| GE | Gerenciamento de Tópicos | 6 | 5 | 0 | 0 | 0 | 0 | 1 | 0 |
| CH | Controle de Horas | 5 | 4 | 0 | 0 | 0 | 1 | 0 | 0 |
| RP | Revisão PDF Projeto Missão | 3 | 2 | 1 | 0 | 0 | 0 | 0 | 0 |
| ME | Material de Estudo | 1 | 1 | 0 | 0 | 0 | 0 | 0 | 0 |
| AM | Análise de Matérias | 1 | 1 | 0 | 0 | 0 | 0 | 0 | 0 |
| RX | Raio X PF | 4 | 4 | 0 | 0 | 0 | 0 | 0 | 0 |
| AA | Aulas (`FINAL`) | 6 | 2 | 0 | 2 | 1 | 0 | 0 | 1 |
| AS | Revisão de Simulados | 3 | 2 | 0 | 0 | 1 | 0 | 0 | 0 |
| CT | Transversais | 4 | 4 | 0 | 0 | 0 | 0 | 0 | 0 |
| **Total** | | **49** | **34** | **3** | **2** | **4** | **2** | **3** | **1** |

Legenda de totais por status: 34 confirmadas + 3 confirmadas com exceção = 37; + 2 inferidas = 39; + 4 parciais = 43; + 2 em conflito = 45; + 3 defeitos/legado = 48; + 1 anomalia = 49.

> **Nota de decisões (21/12/2026):** a coluna de status acima classifica a **evidência original da planilha** e é mantida como registro histórico. As pendências decididas na Fase 0 encerram a ambiguidade das regras afetadas, que passam a valer com a regra decidida indicada em cada seção (PE-02/03/05/06/07, GE-05, CH-01/02, RP-01/03, AA-04, AS-02, CT-01..04). Permanecem abertas apenas as regras ligadas a `PD-001`..`PD-005`, `PD-010`, `PD-011`, `PD-013`..`PD-016`, `PD-019`..`PD-022`, `PD-024` e `PD-026`.

---

## 2. Aferição de Rendimento (AF)

### RN-AF-01 — Estrutura de bloco de simulado
- **Status:** Confirmada.
- **Evidência:** aba 1; títulos em `1, 25, 49, …, 640`; totais em `23, 47, 71, …, 662`; 27 blocos.
- **Regra:** cada simulado é um bloco com título, cabeçalho de 7 colunas (`MATÉRIAS`, `Nº DE QUESTÕES`, `CERTAS`, `ERRADAS`, `EM BRANCO`, `RENDIMENTO`, `NÍVEL`), até 20 linhas de disciplinas e uma linha `TOTAL`.
- **Uso no sistema:** um simulado possui N resultados de disciplina (1 a 20 no layout original) e totais calculados; a chave do simulado não pode ser a coluna A (ver `PD-005`).

### RN-AF-02 — Questões em branco
- **Status:** Confirmada com exceção.
- **Evidência:** `F=C-D-E` em 547 células; `F3:F17` constantes `0` no bloco 1.
- **Regra:** `Em Branco = Nº de Questões − Certas − Erradas`.
- **Exceção:** no `SIMULADO INICIAL`, as 15 linhas têm `F=0` fixo; os valores coincidem com `C-D-E` porque todas as linhas têm `C = D + E`, mas não há fórmula. Ver `PD-003`.
- **Observação:** o total do bloco também usa `F = C − D − E`, não `SUM(F)`.

### RN-AF-03 — Rendimento do simulado
- **Status:** Confirmada.
- **Evidência:** `G=D/C` em 567 células; formato percentual.
- **Regra:** `Rendimento = Certas ÷ Nº de Questões`, por linha de disciplina e no total.
- **Divisão por zero:** quando `C = 0` (modelos vazios), o Excel produz `#DIV/0!`. No sistema, o resultado deve ser tratado como ausência de rendimento (`null`), sem erro 500; ver `PLANO-DE-TESTES-EQUIVALENCIA.md`.

### RN-AF-04 — Nível do simulado
- **Status:** Confirmada com exceção.
- **Evidência:** `H = IF(G>=80%,"3",IF(G<50%,"1","2"))` em 566 células; `H11 = IF(G11>=80%,"3",IF(G11<51%,"1","2"))`.
- **Regra:** `Nível = "3"` se `Rendimento >= 80%`; `"1"` se `Rendimento < 50%`; `"2"` caso contrário.
- **Exceção:** `H11` (bloco 1, Raciocínio Lógico) usa `< 51%`. O valor atual `G11 = 5/12 = 41,67%` não é afetado pela diferença; o efeito só ocorreria entre 50% e 51%. Ver `PD-002`.
- **Legenda:** os códigos `"1"`, `"2"`, `"3"` não têm legenda na planilha; ver `PD-001`.

### RN-AF-05 — Totais do bloco de simulado
- **Status:** Confirmada.
- **Evidência:** linhas de total; `SUM(C)`, `SUM(D)`, `SUM(E)` (27 cada), `F=C-D-E`, `G=D/C`, `H` pela regra de nível.
- **Regra:** os totais de questões, certas e erradas são somas das linhas de disciplina; em branco, rendimento e nível são recalculados a partir dos totais.
- **Consequência:** o rendimento total é ponderado pelas questões (`ΣCertas / ΣQuestões`), não a média dos rendimentos por disciplina.

### RN-AF-06 — Blocos-modelo não são dados
- **Status:** Defeito/legado.
- **Evidência:** blocos 18–27 (linhas 412–662): título `NOME DA MATÉRIA OU SIMULADO`, totais `0`, `G/H = #DIV/0!`.
- **Regra de tratamento:** não importar/criar simulados para blocos vazios; o sistema deve representar “sem dados” sem propagar erros.

### RN-AF-07 — Visualização histórica dos gráficos
- **Status:** Defeito/legado.
- **Evidência:** 27 `BarChart` em `drawing1`; gráficos 1–2 e 8–16 com referências corretas; 3–7 deslocados em uma linha e incluindo `TOTAL`; 17–27 com referência fixa `G363:G383` e `B363:B383`.
- **Regra de tratamento:** no sistema, cada simulado deve gerar sua própria série por disciplina; os gráficos quebrados não devem ser reproduzidos. Ver `PD-004`.

---

## 3. Plano de Estudo e Estratégia (PE)

### RN-PE-01 — Estrutura da grade semanal
- **Status:** Confirmada.
- **Evidência:** aba 2, `A4:A23`, colunas `B, D, F, H, J, L, N`; linhas 5–16 preenchidas.
- **Regra:** a grade possui 7 dias (segunda a domingo) e faixas horárias de 1 hora, das 04:00 às 24:00; cada célula de dia/hora contém uma atividade textual (disciplina, revisão, almoço, simulado, correção, redação) ou fica vazia.

### RN-PE-02 — Meta diária e meta semanal
- **Status:** Confirmada.
- **Evidência:** `B24:N24 = 06:00:00`; `N25 = B24+D24+F24+H24+J24+L24+N24` → `42h` (`1 day, 18:00:00`).
- **Regra:** `metaSemanal = Σ horas/dia dos 7 dias`, considerando apenas as colunas de dias (pares). A fórmula original soma as metas diárias, não a carga da grade.
- **Decisão (21/12/2026, PD-006 e PD-007):** em **novos planos**, a meta semanal é a soma das metas diárias (consistência estrutural: 6h/dia × 7 = 42h se mantidas as 6h, ou outro valor coerente definido no plano) e deve estar alinhada à grade quando o plano for publicado. Em **planos históricos importados**, preserva-se o snapshot exibido (`42h` em `N25`; `50h` na linha de metas diárias da aba 4) com **alerta informativo** da divergência frente à carga da grade (`67h`) e à meta `I2` (`42h`), sem recalcular o histórico.

### RN-PE-03 — Grade semanal preenchida
- **Status:** Confirmada.
- **Evidência:** `B5:N16` e imagem `image1.png`.
- **Regra:** segunda a sábado têm a mesma base: 05:00 Revisão; 06:00–08:00 Contabilidade; 08:00–10:00 Português; 10:00–12:00 Informática; 12:00–14:00 Almoço; 14:00–17:00 rotação da tarde; sábado à tarde Redação (3h). Domingo: 08:00–12:00 Simulado, 12:00–14:00 Almoço, 14:00–17:00 Correção.
- **Carga efetiva da grade:** 10h/dia de segunda a sábado e 7h no domingo = **67h/semana** (almoço excluído).
- **Conflito (histórico preservado, PD-006/PD-007 decididas em 21/12/2026):** a grade soma 67h/semana e difere de `HORAS/DIA = 6h` e `N25 = 42h`. Decisão: novos planos definem meta própria alinhada à grade (`PD-006`, opção C); o histórico importado mantém o snapshot de 42h com alerta informativo da divergência para 67h, sem recálculo.

### RN-PE-04 — Ordem e siglas das disciplinas
- **Status:** Confirmada.
- **Evidência:** `Q3:S13`.
- **Regra:** ordem 1–10: LP, NDA, NDC, NDP, NDPP, LE, EST, RLM, INF, CG, conforme tabela em `ANALISE-COMPLETA-EXCEL.md` §4.3.

### RN-PE-05 — Blocos de foco e observações de questões
- **Status:** Parcial (ambuiguidade resolvida por `PD-009` em 21/12/2026).
- **Evidência:** `H26:N28`, `H30:J33`, `S33:S35`.
- **Regra:** 1ª matéria = 2h30 em 3 blocos de 50 min; 2ª = 2h em 3 blocos de 40 min; 3ª = 1h30 em 3 blocos de 30 min. Disciplinas/cargas listadas: Contabilidade 2h30, Português 2h, Informática 1h30, RLM 1h30. Observações: `Estatística 12 Questões`, `RLM 12 Questões`, `REVISÃO SEMANAL**`.
- **Ambiguidade original:** a estrutura fala em 3 matérias, mas são listadas 4 disciplinas; não há vínculo com a grade. Ver `PD-009`.
- **Decisão (21/12/2026, PD-009 — opção C):** os blocos de foco são modelados como **N itens independentes** (`DisciplinaTexto`, `Carga`, `Blocos`, `DuracaoBloco`, `Ordem`), preservando as 4 disciplinas importadas sem vínculo obrigatório à grade. No histórico, `H26:J33` produz 7 registros = 3 `POSICAO` + 4 `DISCIPLINA_PRIORIZADA`, mantendo coerência com `H26:J33`.

### RN-PE-06 — Estratégia PF por grupos (imagem 2)
- **Status:** Confirmada.
- **Evidência:** `image2.png` (“ESTRATÉGIA DE ESTUDO PF”).
- **Regra:** distribuição de 120 questões em 3 grupos e ordem global 1–10:
  - Grupo 1: Português 1/24; Informática 2/36; Contabilidade 3/24; RAC. LÓGICO 4/10 — total 94.
  - Grupo 2: Estatística 5/10; Constitucional 6/4; Administrativo 8/4 — total 18.
  - Grupo 3: Penal 7/2; Proc. Penal 9/3; Leg. Especial 10/3 — total 8.
- **Conflito (resolvido por `PD-008`):** ver `RN-PE-07`. Decisão (21/12/2026, `PD-008` — opção C): esta estratégia (`image2`, 120 questões em 10 disciplinas) e a estratégia da imagem 3 (`image3`, 108 questões em 5 disciplinas) são **versionadas separadamente**, importadas e rotuladas sem mesclagem; apenas uma versão pode estar **ativa** por usuário a cada momento.

### RN-PE-07 — Estratégia por dificuldade e ciclo de estudo (imagem 3)
- **Status:** Em conflito (resolvido por `PD-008` em 21/12/2026 — histórico preservado em versões separadas).
- **Evidência:** `image3.jpg`.
- **Regra:** Informática 36 (dificuldade I); Português 24 (II); Contabilidade 24 (III); Estatística 12 (III); RLM 12 (I); ciclo `Contabilidade → Estatística → Português → Informática → RLM → Contabilidade`; legenda `I. Fácil`, `II. Médio`, `III. Difícil`.
- **Conflito original:** RLM 10 e Estatística 10 na imagem 2 vs 12 e 12 aqui e em `S33/S34`; a imagem 3 totaliza 108 questões em 5 disciplinas, contra 120 em 10 disciplinas da imagem 2. Ver `PD-008`.
- **Decisão (21/12/2026, PD-008 — opção C):** estratégias de questões são versionadas (apenas uma ativa por vez); a versão da imagem 2 (120q/10 disciplinas) e a versão da imagem 3 (108q/5 disciplinas) são importadas e rotuladas separadamente, **sem mesclagem** e sem escolher uma como “correta”.

### RN-PE-08 — Observações de revisão semanal e alternância
- **Status:** Confirmada.
- **Evidência:** `image1.png`.
- **Regra:** o sábado é reservado para revisão semanal de todos os tópicos estudados na semana, com foco em questões e consolidação; o cronograma alterna disciplinas, priorizando as mais importantes e mantendo revisões constantes.

### RN-PE-09 — Planejamento visual por faixas
- **Status:** Parcial.
- **Evidência:** aba 8, `image4.jpg` e `image5.png`.
- **Regra:** a imagem 4 mostra 3 faixas de disciplinas ao longo de segunda a sábado; a imagem 5 mostra apenas as 2 primeiras faixas. Não há dados em células nem correspondência com horários.
- **Ambiguidade:** não é possível derivar uma grade automática; ver `PD-010`.

---

## 4. Gerenciamento de Tópicos (GE)

### RN-GE-01 — Estrutura de bloco de tópicos
- **Status:** Confirmada.
- **Evidência:** 21 blocos com cabeçalho `TÓPICO` em `A`; colunas `A–M`.
- **Regra:** cada bloco pertence a uma matéria (célula B do cabeçalho) e possui linhas de tópicos numeradas em `A`, com `B` = nome do tópico, `C` = status, `D` = total de questões, `E` = certas, `F` = erradas, `G` = brancas, `H` = rendimento e `I:M` = 1ª a 5ª revisão; o total fica na linha `TOTAL`, com `I:M` mescladas.
- **Conteúdo ativo:** 10 matérias nomeadas com 77 tópicos; blocos 11–20 vazios; bloco 21 tem `SELA` (ver `PD-015`).

### RN-GE-02 — Rendimento por tópico
- **Status:** Confirmada.
- **Evidência:** `H=E/D` em linhas de tópicos (420 células no total, incluindo totais).
- **Regra:** `Rendimento = Certas ÷ Total de Questões` para cada tópico; sem dados, `#DIV/0!` no Excel (tratar como `null` no sistema).

### RN-GE-03 — Totais do bloco de tópicos
- **Status:** Confirmada.
- **Evidência:** `SUM(C..G)` em 21 blocos; `H` do total `=E/D`.
- **Regra:** `D`, `E`, `F`, `G` são somas dos tópicos; o rendimento total é `ΣCertas / ΣTotal` (ponderado), não média dos rendimentos.

### RN-GE-04 — Revisões 1ª a 5ª
- **Status:** Confirmada.
- **Evidência:** colunas `I:M`, mesclas `I{total}:M{total}`; nenhum dado preenchido.
- **Regra:** cada tópico possui até 5 marcas de revisão; não há cálculo de data, atraso ou soma nas células. O significado (flag, data ou contador) está pendente em `PD-014`.

### RN-GE-05 — Status do tópico é livre
- **Status:** Confirmada (decisão de modelagem em `PD-012`).
- **Evidência:** coluna `C`; sem validação, sem lista, sem CF; todos os blocos ativos vazios.
- **Regra:** a planilha não define domínio de status nem transição.
- **Decisão (21/12/2026, PD-012 — opção A evoluível):** o status do tópico é armazenado como `status_texto` (texto livre com tamanho validado, ex.: até 60 caracteres) com **sugestões na UI** (datalist); não há enum fechado no MVP. A evolução para enum configurável por usuário no SaaS fica prevista, sem quebra de contrato.

### RN-GE-06 — Intenção de alerta de rendimento < 50%
- **Status:** Defeito/legado.
- **Evidência:** 21 regras CF `expression` com fórmula literal `se+$H$4<50%`, vermelho em `B...` (21 intervalos).
- **Regra de tratamento:** a intenção aparente é destacar rendimento abaixo de 50%, mas a fórmula é inválida, referencia `$H$4` fixo para todos os blocos e não funciona. Não implementar como regra até decisão em `PD-013`.

---

## 5. Controle de Horas (CH)

### RN-CH-01 — Meta semanal referenciada
- **Status:** Confirmada.
- **Evidência:** `I2 = 'PLANO DE ESTUDO'!N25` (42h); `I5:I157 = $I$2`.
- **Regra:** cada semana usa a meta semanal de 42h da aba `PLANO DE ESTUDO` para calcular o percentual.
- **Decisão (21/12/2026, PD-006):** no histórico importado, cada semana mantém o snapshot de 42h como denominador do percentual (`J/I`) e recebe alerta informativo quando a grade do plano somar 67h; em novos registros, o denominador é a meta semanal do plano vigente do usuário.

### RN-CH-02 — Metas diárias divergentes
- **Status:** Em conflito.
- **Evidência:** `B2='PLANO DE ESTUDO'!B24` (6h); `C2:F2 = 08:00` (constantes); `G2='PLANO DE ESTUDO'!L24` (6h); `H2='PLANO DE ESTUDO'!N24` (6h); `I2=42h`.
- **Regra:** a linha 2 exibe metas diárias; a soma das metas exibidas é 50h (6 + 4×8 + 6 + 6), divergindo da meta semanal 42h e das 6h/dia do plano. Ver `PD-007`; a divergência principal está em `PD-006`.
- **Decisão (21/12/2026, PD-007 — opções A + B):** em **novos planos** vale a consistência estrutural (`meta semanal = soma das diárias`); na **importação histórica**, preserva-se o snapshot de **50h** exibido em `B2:I2` com **alerta de divergência** frente a `I2` (42h), sem recalcular os registros semanais.

### RN-CH-03 — Horas cumpridas e total geral
- **Status:** Confirmada.
- **Evidência:** `J=SUM(B#:H#)` (196 células); `M5=SUM(J5:J71)` → 1.633,45h.
- **Regra:** horas da semana = soma das horas diárias de segunda a domingo; total geral = soma das 67 semanas históricas.
- **Marcador:** `H71='PROVA FINAL'` é texto e não entra no `SUM`; `A72='FIM '` é apenas marcador de encerramento.

### RN-CH-04 — Percentual e alerta de 90%
- **Status:** Confirmada.
- **Evidência:** `K=J/I` (196 células; formato `0%`); CF `K5:K200` `cellIs lessThan 90%` vermelho.
- **Regra:** `Percentual de cumprimento = Horas cumpridas ÷ Meta semanal`; valores abaixo de 90% são sinalizados visualmente.

### RN-CH-05 — Semanas, ano e histórico
- **Status:** Confirmada.
- **Evidência:** linhas 5–71; coluna `L` com 2023 (16), 2024 (25), 2025 (26); `A` no formato `dd/mm - dd/mm`.
- **Regra:** cada registro semanal tem rótulo de período, ano e sete valores diários. O histórico contém lacunas e rótulos inválidos (`PD-016`); o ano é atributo do registro, não derivado do rótulo.

---

## 6. Revisão PDF Projeto Missão (RP)

### RN-RP-01 — PDFs pendentes
- **Status:** Confirmada com exceção (tratamento decidido em `PD-018`).
- **Evidência:** `D2:D12 = B-C`; `D13 = 0.0` constante; `B13=11`, `C13=0`.
- **Regra:** `Pendentes = Total de PDFs − Lidos`.
- **Exceção:** a linha 13 (Arquivologia) tem `D13=0` hardcoded; pela regra seria 11. A soma de D (91) difere da pendência real por `B−C` (102). Ver `PD-018`.
- **Decisão (21/12/2026, PD-018 — opção C):** o campo importado `pendentes_importado` preserva `0` para Arquivologia (`D13`) para auditoria/fidelidade; a leitura calcula `pendentes = B − C = 11` e exibe **alerta de divergência** (`D13=0` importado × 11 calculado). O total de pendências reais passa a ser `102` (soma de `B − C`).

### RN-RP-02 — Progresso de leitura
- **Status:** Confirmada.
- **Evidência:** `F2:F13 = C/B` (formato `0.00%`); `F13 = 0/11 = 0%`.
- **Regra:** `Progresso = Lidos ÷ Total de PDFs` por linha, em percentual.

### RN-RP-03 — Indicador “TOTAL QUE FALTAM”
- **Status:** Confirmada (interpretação decidida em `PD-017`).
- **Evidência:** `G2 = 1-(SUM(F2:F13)/COUNTA(F2:F13))` → 56,94%; apenas `G2`.
- **Regra:** `Indicador = 1 − média aritmética simples dos progressos das 12 linhas` (não ponderada por PDFs).
- **Divergência semântica:** o rótulo sugere pendência total; a pendência ponderada real é `102/147 = 69,39%` (ou `91/147 = 61,90%` usando D). Ver `PD-017`.
- **Decisão (21/12/2026, PD-017 — opção A + métrica complementar):** o sistema expõe **dois indicadores**: (1) **KPI legado** = `1 − média(progressos)` = **56,94%**, rotulado como “TOTAL QUE FALTAM (fórmula legada)”; e (2) **indicador principal/ponderado** = **Pendentes reais: 102/147 (69,39%)** = `Σ(B − C) / ΣB` (ou `102/147` em fração `0.6939`). O dashboard e a API usam o indicador principal em destaque, mantendo o legado visível e identificado.

---

## 7. Material de Estudo (ME)

### RN-ME-01 — Cadastro livre de material
- **Status:** Confirmada.
- **Evidência:** aba 6, cabeçalhos `A1:F1`, único registro `A2:C2`.
- **Regra:** material possui disciplina, tipo, título, autor/professor, editora, ano; não há fórmulas, validações, status ou vínculo com outras abas. A disciplina pode vir misturada com assunto no mesmo campo (`Português\nVariados: ...`), o que exige decisão de modelagem (`PD-020`).

---

## 8. Análise de Matérias (AM)

### RN-AM-01 — Registro de análise por tema
- **Status:** Confirmada.
- **Evidência:** aba 7, 3 registros em `A2:A4`; `B='Contabilidade '`; `E='concluido'`.
- **Regra:** cada análise registra PDF/tema, disciplina, data de início, data de término, status, última revisão e observações; status é texto livre, sem acento ou validação (`concluido`); campos estão vazios nos 3 registros. Ver `PD-020`.

---

## 9. Raio X PF (RX)

### RN-RX-01 — Estrutura da distribuição
- **Status:** Confirmada.
- **Evidência:** 10 blocos; 174 tópicos; colunas `Tópico | Quantidade | Porcentagem | Porcentagem acumulada | REVISÃO`.
- **Regra:** cada disciplina possui uma lista ordenada de tópicos com quantidade de questões, percentual simples, percentual acumulado e campo de revisão.

### RN-RX-02 — Percentual por tópico
- **Status:** Confirmada.
- **Evidência:** 173 tópicos com quantidade; reconferência `quantidade / total da disciplina` arredondada a 2 casas = valor da coluna C em todos.
- **Regra:** `Porcentagem = Quantidade do tópico ÷ Soma das quantidades da disciplina`, arredondada a 2 casas.
- **Exceção de dado:** LP linha 74 tem `C=0,13` sem `B` e sem `D`; ver `PD-021`.

### RN-RX-03 — Percentual acumulado
- **Status:** Confirmada.
- **Evidência:** coluna D; reconferência com soma bruta das quantidades dividida pelo total, arredondada a 2 casas, em todos os tópicos com quantidade.
- **Regra:** `Acumulado = Σ quantidades até a linha ÷ total da disciplina`, arredondado a 2 casas; não é a soma dos percentuais já arredondados.

### RN-RX-04 — Snapshot estático e histórico
- **Status:** Confirmada.
- **Evidência:** 0 fórmulas na aba; totais por disciplina na tabela de análise; 20 datas e 1 texto em E.
- **Regra:** os valores são um retrato estático (não recalculado por fórmula). Revisões misturam datas e texto (`E61='Data mining 30/05'`). O uso como previsão de prova futura não é suportado; ver `PD-022`.

---

## 10. Aulas — aba `FINAL` (AA)

### RN-AA-01 — Registro diário de aula
- **Status:** Confirmada.
- **Evidência:** linhas 5–88; 84 registros; colunas A–J; datas contíguas de 04/02/2024 a 27/04/2024; `D=10` em 84/84.
- **Regra:** cada linha representa um dia de aula com videoaula (horas), conclusão, número do dia, total de horas, data, questões, pontos líquidos, repo aula, horas líquidas e horas estudadas.

### RN-AA-02 — Concluído
- **Status:** Inferida.
- **Evidência:** 84/84 linhas: `B='sim'` sse `A>=10`; `B='não'` para `A` entre 0 e 9; não há fórmula.
- **Regra:** `Concluído = (Video Aula >= total)`; na amostra, `total = 10`. A relação é consistente, mas a ausência de fórmula impede confirmar se era regra ou preenchimento manual.

### RN-AA-03 — Repo Aula
- **Status:** Inferida.
- **Evidência:** `H=A-D` em 48/48 linhas preenchidas (5–52); sem fórmula; após a linha 52, H fica vazio.
- **Regra:** `Repo Aula = Video Aula − total`; valores negativos indicam déficit de horas em relação à meta de 10h. O preenchimento descontinuado é tratado em `PD-024`.

### RN-AA-04 — Pontos Líquidos
- **Status:** Parcial (modelagem decidida em `PD-023`).
- **Evidência:** linhas 5–38; 16 linhas com `F=0` e `G=0`; 18 linhas com `F>0` e `G` variado, incluindo negativos (`-4`, `-6`).
- **Regra:** quando `Questões = 0`, `Pontos Líquidos = 0` (16/16). Quando `Questões > 0`, **não há fórmula derivável** de `A`, `F`, `H`; exemplos contraditórios: `A=10, F=20 → G=14` e `A=10, F=20 → G=-4`; `F=58 → G=0`. Ver `PD-023`.
- **Decisão (21/12/2026, PD-023 — opção A):** `Pontos Liquidos` é campo **manual opcional** (`F > 0`), podendo ser negativo, zero ou positivo; `G = 0` é automático **apenas** quando `questoes = 0` (e o campo não pode ser informado nesse caso). Os 18 pares históricos (`F > 0`) são preservados exatamente como importados; não há fórmula automática para `F > 0` no MVP.

### RN-AA-05 — Horas Líquidas e Horas estudadas
- **Status:** Confirmada.
- **Evidência:** `I5:I88` e `J5:J88` vazias (apenas `J86=' '`).
- **Regra:** não existe cálculo ou dado preenchido; as colunas são apenas estruturais e dependem de `PD-024`.

### RN-AA-06 — Descontinuidade do dia 55
- **Status:** Anomalia.
- **Evidência:** `C58=54`, `C59=56`; datas contíguas; 30 linhas de 59–88 têm defasagem de 1 dia em relação à data-base 04/02/2024.
- **Regra de tratamento:** não usar o número do dia como chave temporal; usar a data. O dia 55 não existe na planilha.

---

## 11. Revisão de Simulados (AS)

### RN-AS-01 — Checklist por disciplina
- **Status:** Confirmada.
- **Evidência:** 10 blocos em 3 faixas × 4 pares de colunas; 107 tópicos; 43 status preenchidos.
- **Regra:** cada bloco tem um título de disciplina e linhas de tópicos com status opcional na coluna ao lado. Não há cálculo, total ou percentual.

### RN-AS-02 — Status livre
- **Status:** Confirmada.
- **Evidência:** 13 grafias: `Ok` (15), `Revisar` (6), `ESTUDAR**` (5), `OK` (4), `ok` (2), `Estudar` (2), `Terminar` (2), `Revisar > 100` (2), `Revisar > 50` (1), `Estudar**` (1), `estudar hj` (1), `Estudar 10x mais` (1), `CPC 16` (1).
- **Regra:** não há lista, validação ou normalização; `CPC 16` parece conteúdo, não status. Ver `PD-025`.
- **Decisão (21/12/2026, PD-025 — opções A + C):** na **importação**, as 13 grafias originais são preservadas exatamente (incluindo `CPC 16`), sem normalização forçada; em **novos registros/edições**, o status é texto livre com sugestões (datalist) das grafias conhecidas, sem bloqueio de valor novo.

### RN-AS-03 — Observação “20 Questões de cada assunto”
- **Status:** Parcial.
- **Evidência:** `G23='OBS: 20 Questões de cada assunto'`.
- **Regra:** anotação isolada, sem fórmula, sem abrangência definida. Pode ser meta de revisão ou apenas lembrete; ver `PD-026`.

---

## 12. Regras transversais (CT)

### RN-CT-01 — Dependência única entre abas
- **Status:** Confirmada.
- **Evidência:** 4 fórmulas em `CONTROLE DE HORAS` (`B2`, `G2`, `H2`, `I2`) referenciando `PLANO DE ESTUDO` (`B24`, `L24`, `N24`, `N25`).
- **Regra:** a meta semanal de horas é derivada do plano de estudo; as demais relações são manuais.
- **Decisão (21/12/2026, PD-006/PD-007):** novos planos mantêm a meta semanal coerente com a soma das diárias e alinhada à grade; o histórico importado preserva os snapshots de 42h/50h com alertas informativos de divergência (67h/42h).

### RN-CT-02 — Sem integridade referencial entre abas
- **Status:** Confirmada.
- **Evidência:** nenhuma outra fórmula cruzada; disciplinas e tópicos aparecem com grafias divergentes.
- **Regra:** a planilha não garante que o mesmo nome em abas diferentes represente a mesma entidade; o sistema deve usar um catálogo canônico e aliases (`PD-027`).
- **Decisão (21/12/2026, PD-027 — opção A):** catálogo canônico com as **10 disciplinas** (`LP`, `NDA`, `NDC`, `NDP`, `NDPP`, `LE`, `EST`, `RLM`, `INF`, `CG`) + tabela explícita de aliases, com normalização de caixa/acento/espaço para comparação; os textos originais importados são preservados e divergências vão para a **fila de revisão** de aliases na importação.

### RN-CT-03 — Unidades e formatos
- **Status:** Confirmada.
- **Evidência:** horas em `time`/`h:mm` e `[h]:mm:ss`; rendimentos em `0.0%`/`0.00%`/`0%`; datas em `dd/MM/yyyy` ou `d-mmm`; `Raio X PF` com percentuais decimais estáticos de 2 casas.
- **Regra:** durações devem ser tratadas como quantidade de tempo (não como hora do relógio) e percentuais como razões; arredondamento é de exibição, exceto nos valores estáticos do Raio X PF.
- **Decisão (21/12/2026, PD-030 — opção A):** a importação usa o **cache da planilha como baseline histórico** e recalcula derivados no domínio; quando o recálculo divergir do cache, o valor em cache é preservado como histórico e um **alerta de divergência** é registrado (ex.: `D13 = 0` × `pendentes = 11` em `PD-018`).

### RN-CT-04 — Ausência de validação bloqueante
- **Status:** Confirmada.
- **Evidência:** 0 validações nas abas 1–4 e 6–11; única DV na aba 5 com `showErrorMessage=False`.
- **Regra:** a planilha aceita valores livres, vazios e inconsistentes; o sistema deverá definir validações de entrada (proposta na especificação funcional) sem alterar as regras de cálculo confirmadas.

### Decisões transversais da Fase 0 (PD-028, PD-029 e PD-030)

- **PD-028 (SaaS multiusuário — opções B + C):** todas as tabelas de domínio pertencem a um `usuario_id` (tenant); o isolamento é obrigatório em leitura e escrita (Global Query Filter no EF Core + RLS no PostgreSQL); unicidades de domínio incluem `usuario_id`. Autenticação: login local (`userName` ou e-mail + senha com hash forte), confirmação de e-mail por OTP de 6 dígitos (15 min, 5 tentativas, cooldown de 60 s) e login social Google/Apple (OAuth 2.0/OIDC), com refresh token rotativo; requisitos de LGPD aplicáveis. Contrato em `CONTRATOS-API-AUTH.md`.
- **PD-029 (PWA — opção A):** PWA instalável com shell e estáticos em cache, **sem escrita offline** no MVP; operações de escrita exigem conexão com a API SaaS e token válido; WebView/Capacitor apenas preparados.
- **PD-030 (importação — opção A):** pipeline de importação em staging → pré-visualização → confirmação, com alertas tipados (`tipo` + `severidade`), cache como baseline histórico, recálculo validado e idempotência por hash SHA-256 do arquivo **por usuário** (mesmo hash retorna o job existente sem duplicar dados).
- **Vigência:** estas decisões valem como regras transversais do sistema a partir de 21/12/2026 e não alteram os valores/fórmulas da planilha original.
- **PD-031 (22/12/2026 — prevalece sobre importação de Excel):** o Excel é apenas base/referência; **não haverá importação de Excel no produto**. `PD-030` e as partes de `PD-027`/`PD-018`/`PD-025` que existiam apenas para importar/preservar a planilha ficam revogadas ou ignoradas. Ver `AGENTS.md`.

---

## 13. Matriz de rastreabilidade regra → pendência → documento

| Regra(s) | Pendência principal | Status da pendência (21/12/2026) | Onde aparece |
|---|---|---|---|
| AF-02, AF-04 | PD-001, PD-002, PD-003 | Aberta | Análise §3; Testes TE-01–TE-05 |
| AF-06, AF-07 | PD-004, PD-005 | Aberta | Análise §3.4; Especificação M05 |
| PE-02, PE-03 | PD-006, PD-007 | **Decidida** (opção C; A+B) | Análise §4; Especificação M03; Modelo de Dados; Testes TE-06/11 |
| PE-05 | PD-009 | **Decidida** (opção C) | Especificação M03; Casos UC-16; Modelo de Dados; Testes TE-07 |
| PE-06, PE-07 | PD-008 | **Decidida** (opção C) | Especificação M03; Modelo de Dados; Testes TE-07 |
| PE-09 | PD-010 | Aberta | Análise §10; Roadmap decisão |
| GE-05, GE-06 | PD-012, PD-013 | PD-012 **Decidida** (A); PD-013 Aberta | Especificação M02; Dados; Testes TE-08..TE-10 |
| GE-04 | PD-014 | Aberta | Modelo de Dados; Especificação M02 |
| CH-01, CH-02 | PD-006, PD-007 | **Decididas** | Especificação M04; Testes TE-11..TE-14 |
| CH-03, CH-05 | PD-016 | Aberta | Testes TE-12–TE-14 |
| RP-01, RP-03 | PD-017, PD-018 | **Decididas** (A + métrica; C) | Testes TE-15–TE-17; API; Especificação M08 |
| ME-01, AM-01 | PD-020 | Aberta | Especificação M07/M08 |
| RX-02, RX-04 | PD-021, PD-022 | Aberta | Testes TE-20–TE-21 |
| AA-02..AA-04, AA-06 | PD-023, PD-024 | PD-023 **Decidida** (A); PD-024 Aberta | Especificação M09; Dados; API; Testes TE-28..TE-30 |
| AS-02, AS-03 | PD-025, PD-026 | PD-025 **Decidida** (A+C); PD-026 Aberta | Especificação M06; Dados; Testes TE-31 |
| CT-01..CT-04 | PD-027 a PD-030 | **Todas decididas** (PD-027 A; PD-028 B+C; PD-029 A; PD-030 A) | Arquitetura; Importação; `CONTRATOS-API-AUTH.md`; Testes TE-22..TE-25, TE-33..TE-38 |
