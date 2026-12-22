# Plano de Testes e Equivalência

**Sistema:** Alto Desempenho Concursos (`StudySystem`)  
**Fonte de verdade:** `docs/PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx` (SHA-256 `9B04EFADB6C4049B21CAD2C91B28BAAF13430CE34B1D14127500B6D83598FDCD`; 467.685 bytes)  
**Documentos relacionados:** `ANALISE-COMPLETA-EXCEL.md`, `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `CASOS-DE-USO.md`, `CONTRATOS-API.md`, `MODELO-DE-DADOS.md`, `PENDENCIAS-E-DUVIDAS.md`, `ROADMAP-IMPLEMENTACAO.md`  
**Status:** plano documental; nenhum teste foi implementado nesta etapa.

---

## 1. Objetivo, escopo e estratégia

### 1.1 O que significa “equivalência”

O sistema será considerado equivalente à planilha quando, para os mesmos dados de entrada:

1. **Campos calculados por fórmula** (rendimento, em branco, nível, totais, percentual, alerta de 90%, pendentes, progresso, KPI de PDFs, percentual/acumulado do Raio X, repo aula, concluído) produzirem os mesmos valores dos **caches** das fórmulas do arquivo original, dentro das tolerâncias definidas.
2. **Campos inferidos** (sem fórmula explícita: `Concluído` e `Repo Aula` da aba `FINAL`) reproduzirem a relação observada em 100% dos registros históricos, sinalizados como inferidos até confirmação do usuário.
3. **Valores estáticos e exceções históricas** (`D13 = 0`, percentual `0,13` da LP linha 74, limite `51%` em `H11`, `F3:F17` constantes, textos livres com grafia original) forem **preservados e sinalizados**, nunca “corrigidos” silenciosamente.
4. **Erros do Excel** (`#DIV/0!`, referências quebradas de gráficos, CFs inválidas) não virarem erros de servidor nem forem reproduzidos como regra de negócio; ausência de dados vira `null`/“Sem dados”.
5. **Dados não estruturados** (imagens e formatação condicional) não gerarem dados inventados.

**Fonte do baseline:** os valores em cache do `.xlsx` inspecionado (com `fullCalcOnLoad=True`; ver `PD-030`). O recálculo do Excel pode diferir do cache em casos de ponto flutuante; por isso o baseline de equivalência é o **cache lido na extração**, e qualquer divergência entre cache e fórmula é documentada como alerta de importação.

### 1.2 Estratégia em camadas

| Camada | Ferramenta prevista | O que cobre | Exemplos de TE |
|---|---|---|---|
| Domínio (unidade) | xUnit + testes puros | Fórmulas, invariantes, value objects, domain services, arredondamento half-up, divisão por zero → `null` | TE-01, TE-02, TE-09, TE-10, TE-12, TE-16, TE-19 |
| Importação (unidade + integração) | xUnit + leitor `.xlsx` + PostgreSQL real (Testcontainers) | Leitura das 11 abas, staging, alertas, promoção transacional, idempotência, baseline | TE-03, TE-13, TE-17, TE-18, TE-22..TE-25, TE-30, TE-31 |
| Aplicação/API (integração) | `WebApplicationFactory` + Testcontainers PostgreSQL | DTOs, status HTTP, `ProblemDetails`, paginação, `ETag`, transições, `avisos[]` | TE-04, TE-05, TE-06, TE-07, TE-08, TE-11, TE-14, TE-15, TE-20..TE-21, TE-26..TE-29, TE-32 |
| Contrato | Validação OpenAPI + testes de resposta | Nomes de campos, tipos, enums, códigos de erro, compatibilidade `v1` | Transversal a todos os TE de API |
| Frontend (unidade/componente) | Angular TestBed (standalone components, signals, Reactive Forms) | Formatação de segundos/percentuais, estados vazio/erro/pendência, filtros, acessibilidade básica | Transversal; fluxos de TE-32 |
| E2E | Playwright | Fluxos críticos: importar → confirmar; criar simulado → ver gráfico; registrar semana; PDFs; Raio X; aula; checklist; dashboard | TE-32 (smoke E2E) |
| Manual/aceite | Checklist de UAT | Itens visuais e decisões de UX, estados “definição pendente”, responsividade | Critérios `CA-*` |

**Princípios:**

- **Teste de domínio não depende de banco**; o domínio é a fonte das regras e deve ser testável em milissegundos.
- **Testes de importação usam cópia somente leitura** do arquivo original; o hash do original é verificado antes e depois da suíte (`G-01`).
- **Golden values versionados em JSON** (um arquivo por aba/grupo) gerados a partir do baseline documentado e revisados por revisão de código; nenhum teste ajusta golden automaticamente para “passar”.
- **Pendências abertas são testadas como comportamento explícito** (avisos `PD-xxx`, campos preservados, endpoints condicionais), não como suposições.
- **Sem testes de snapshots cegos para regras:** todo oráculo numérico é justificado por célula/fórmula da planilha ou por decisão documentada.

### 1.3 Convenções de tolerância e comparação

| Grandeza | Armazenamento/API | Comparação nos testes |
|---|---|---|
| Percentuais/rendimentos (exceto Raio X) | `numeric(9,6)`, API fração decimal | Tolerância `1e-6` para valores derivados de contagens; `1e-9` quando comparado diretamente a cache com precisão suficiente (ex.: `G11`, `G2`) |
| Raio X (`percentual`, `percentual_acumulado`) | `numeric(6,4)` (2 casas half-up) | Igualdade exata após `ROUND_HALF_UP` a 2 casas; API tolerância `1e-4` |
| Segundos | `integer` | Igualdade exata |
| Horas decimais exibidas | formatação | 2 casas half-up; ex.: `1.633,45h` = `5.880.420 s` exatos |
| Níveis | `varchar(1)` `"1"\|"2"\|"3"` ou `null` | Igualdade exata; `null` quando rendimento `null` |
| Textos importados | `varchar/text` | Igualdade exata, inclusive espaços à direita e `\n` |
| Datas | `date` | Igualdade exata (`YYYY-MM-DD`) |
| Listas paginadas | `PaginacaoDto<T>` | Verificar `itens`, `totalItens`, `totalPaginas`, ordenação e filtros |

### 1.4 Como a suíte será organizada (prevista)

```text
tests/
├── StudySystem.Domain.Tests/             # TE de domínio puro
├── StudySystem.Application.Tests/        # validadores, casos de uso com fakes
├── StudySystem.Importacao.Tests/         # leitura do xlsx, mapeadores, staging, alertas
├── StudySystem.Api.IntegrationTests/     # WebApplicationFactory + PostgreSQL (Testcontainers)
├── StudySystem.Contract.Tests/           # OpenAPI, ProblemDetails, DTOs
├── StudySystem.E2E/                      # Playwright (frontend + API)
└── fixtures/
    ├── golden/                           # G-01..G-10 em JSON
    ├── xlsx/                             # cópia do original + arquivos inválidos sintéticos
    └── builder/                          # construtores determinísticos de agregados
```

**Determinismo:** relógio injetável (`IRelogio`), IDs controlados em fixtures, cultura `pt-BR` apenas na apresentação e `InvariantCulture` nos cálculos; testes de banco usam transação/limpeza por teste; nenhum teste depende de rede externa.

---

## 2. Fixtures e valores golden

Os valores abaixo são o **oráculo canônico** para os testes `TE`. Devem ser materializados em `fixtures/golden/` como JSON (chaves em `camelCase`) e conferidos contra o `.xlsx` por script de verificação de baseline na Fase 0/1, sem modificar o arquivo.

### G-01 — Identidade do arquivo e inventário

| Item | Valor esperado |
|---|---|
| Arquivo | `PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx` |
| SHA-256 | `9B04EFADB6C4049B21CAD2C91B28BAAF13430CE34B1D14127500B6D83598FDCD` |
| Tamanho | `467.685` bytes |
| Abas | `11` (`AFERIÇÃO DE RENDIMENTO`, `PLANO DE ESTUDO`, `GERENCIAMENTO`, `CONTROLE DE HORAS`, `REVISÃO PDF PROJETO MISSÃO`, `MATERIAL DE ESTUDO`, `ANÁLISE DE MATÉRIAS`, `PLANEJAMENTO DAS MATERIAS`, `RAIO X PF`, `FINAL`, `Revisão Simulados`) |
| Fórmulas | `2.862` no total: aba 1 = `1.762`; aba 2 = `1`; aba 3 = `525`; aba 4 = `550`; aba 5 = `24`; abas 6–11 = `0` |
| Dependências entre abas | Exatamente `4`: `CONTROLE DE HORAS!B2`, `G2`, `H2`, `I2` → `PLANO DE ESTUDO!B24`, `L24`, `N24`, `N25` |
| Macros | Ausente (`vbaProject` inexistente; arquivo `.xlsx`) |

### G-02 — Aferição de Rendimento (aba 1)

**Bloco 1 — `SIMULADO INICIAL` (linhas 3–17):** 15 resultados; `F3:F17` são constantes `0`; todas as linhas têm `C = D + E`. Linha 11: `Raciocínio Logico ` (texto original), `C=12, D=5, E=7, F=0` constante, `G=0,4166666667` (`5/12`), `H="1"` por causa do limite **51%** em `H11`.

**Totais dos 17 simulados preenchidos (oráculo de totais):**

| Ordem | Título (original) | Questões | Certas | Erradas | Branco | Rendimento | Nível |
|---:|---|---:|---:|---:|---:|---:|---|
| 1 | `SIMULADO INICIAL` | 120 | 63 | 57 | 0 | 0,525 | `"2"` |
| 2 | `SIMULADO 2` | 120 | 56 | 46 | 18 | 0,466667 | `"1"` |
| 3 | `SIMULADO 3` | 120 | 88 | 32 | 0 | 0,733333 | `"2"` |
| 4 | `SIMULADO 4` | 120 | 96 | 22 | 2 | 0,80 | `"3"` |
| 5 | `SIMULADO 5` | 120 | 106 | 11 | 3 | 0,883333 | `"3"` |
| 6 | `SIMULADO 6` | 120 | 61 | 40 | 19 | 0,508333 | `"2"` |
| 7 | `Simulado 7` | 120 | 65 | 46 | 9 | 0,541667 | `"2"` |
| 8 | `Simulado 8` | 120 | 73 | 47 | 0 | 0,608333 | `"2"` |
| 9 | `2° Simulado Missão Papa Fox (v14)` | 126 | 64 | 56 | 6 | 0,507937 | `"2"` |
| 10 | `4° Simulado Missão Papa Fox (v14)` | 120 | 74 | 44 | 2 | 0,616667 | `"2"` |
| 11 | `6° Simulado Missão Papa Fox (v14)` | 126 | 64 | 39 | 23 | 0,507937 | `"2"` |
| 12 | `8° Simulado Missão Papa Fox (v14)` | 126 | 68 | 52 | 6 | 0,539683 | `"2"` |
| 13 | `10° Simulado Missão Papa Fox (v14)` | 120 | 60 | 44 | 16 | 0,50 | `"2"` |
| 14 | `12° Simulado Missão Papa Fox (v14)` | 126 | 57 | 51 | 18 | 0,452381 | `"1"` |
| 15 | `14° Simulado Missão Papa Fox (v14)` | 120 | 55 | 36 | 29 | 0,458333 | `"1"` |
| 16 | `16° Simulado Missão Papa Fox (v14)` | 120 | 71 | 41 | 8 | 0,591667 | `"2"` |
| 17 | `17° Simulado Missão Papa Fox (v14)` | 120 | 65 | 48 | 7 | 0,541667 | `"2"` |

- **Linhas de resultado:** `220` nos 17 blocos (blocos 1–7: 15 linhas cada; bloco 8: 16 linhas com `ECA`; blocos 9–14: 12 linhas; blocos 15–17: 9 linhas).
- **Blocos-modelo 18–27:** títulos `NOME DA MATÉRIA OU SIMULADO`, totais `0`, `G/H = #DIV/0!`; **não importar** (`RN-AF-06`).
- **Fórmulas:** 567 `G = D/C`; 567 `H = IF(...)` (566 com 80%/50% + `H11` com 51%); 547 `F = C-D-E` + 15 constantes `0` no bloco 1; 27 séries de `SUM(C)`, `SUM(D)`, `SUM(E)`; totais com `F = C-D-E`, `G = D/C`, `H` recalculado.
- **Gráficos (27):** 1–2 e 8–16 com referências corretas; 3–7 deslocados em uma linha e incluindo `TOTAL`; 17–27 usam `G363:G383`/`B363:B383` (bloco 16), inclusive o gráfico 17.

### G-03 — Plano de Estudo e Estratégia (aba 2 + aba 8)

| Item | Valor esperado |
|---|---|
| Grade | 7 dias (segunda a domingo), faixas horárias das 04:00 às 24:00; linhas 5–16 |
| Metas diárias | `B24:N24 = 06:00:00` (7 dias); `metaSemanal = 42h = 151.200 s` (7 × 21.600 s) |
| Carga da grade | 2ª–sáb: 10h/dia (05:00 Revisão; 06–08 Contabilidade; 08–10 Português; 10–12 Informática; 12–14 Almoço; 14–17 rotação; sáb 14–17 Redação); domingo: 08–12 Simulado, 12–14 Almoço, 14–17 Correção → **67h = 241.200 s** (37 blocos de estudo + 7 de almoço = 44 blocos) |
| Rotação da tarde | 2ª: Direitos/Direitos/Estatística; 3ª: RLM/RLM/Direitos; 4ª: Estatística/Estatística/Direitos; 5ª: Direitos/Direitos/RLM; 6ª: RLM/RLM/Direitos; sábado: Redação ×3 |
| Ordem/siglas (`Q3:S13`) | 1 LP, 2 NDA, 3 NDC, 4 NDP, 5 NDPP, 6 LE, 7 EST, 8 RLM, 9 INF, 10 CG |
| Blocos de foco (`H26:N28`) | 1ª matéria: 2h30 em 3 blocos de 50 min (`9.000 s`, 3 × `3.000 s`); 2ª: 2h em 3 × 40 min (`7.200 s`, 3 × `2.400 s`); 3ª: 1h30 em 3 × 30 min (`5.400 s`, 3 × `1.800 s`) |
| Disciplinas priorizadas (`H30:J33`) | Contabilidade 2h30 (`9.000 s`); Português 2h (`7.200 s`); Informática 1h30 (`5.400 s`); RLM 1h30 (`5.400 s`) |
| Observações (`S33:S35`) | `OBS:. Estatística 12 Questões`; `OBS:. RLM 12 Questões`; `REVISÃO SEMANAL**` |
| Estratégia imagem 2 | 3 grupos, 10 itens, 120 questões: G1 Português 1/24, Informática 2/36, Contabilidade 3/24, RAC. LÓGICO 4/10 (94); G2 Estatística 5/10, Constitucional 6/4, Administrativo 8/4 (18); G3 Penal 7/2, Proc. Penal 9/3, Leg. Especial 10/3 (8) |
| Estratégia imagem 3 | 5 itens, 108 questões: Informática 36 (I); Português 24 (II); Contabilidade 24 (III); Estatística 12 (III); RLM 12 (I); ciclo Contabilidade → Estatística → Português → Informática → RLM |
| CF da aba 2 | 20 regras com fórmulas literais quebradas `"C1"`..`"C4"` — não implementar (`PD-011`) |
| Aba 8 | 3 imagens (2 delas: `image4.jpg` com 3 faixas; `image5.png` com 2 faixas); nenhum dado em célula; sem correspondência com horários (`PD-010`) |

### G-04 — Gerenciamento de Tópicos (aba 3)

| Item | Valor esperado |
|---|---|
| Blocos | 21 (cabeçalho `TÓPICO`); 10 nomeados, 11 vazios/`MATÉRIA 1`, 1 com `SELA` (`B457`) |
| Matérias nomeadas e tópicos | `LÍNGUA PORTUGUESA` 7; `NOÇÕES DE DIREITO ADMINISTRATIVO` 8; `NOÇÕES DE DIREITO CONSTITUCIONAL` 4; `NOÇÕES DE DIREITO PENAL ` 7; `NOÇÕES DE DIREITO PROCESSUAL PENAL` 3; `LEGISLAÇÃO ESPECIAL` 10; `ESTATÍSTICA` 5; `RACIOCÍNIO LÓGICO` 7; `INFORMÁTICA` 14; `CONTABILIDADE GERAL` 12 → **77 tópicos** |
| Estrutura | `A` numeração; `B` tópico; `C` status; `D` total; `E` certas; `F` erradas; `G` brancas; `H` rendimento; `I:M` 1ª–5ª revisão; linha `TOTAL` com `I:M` mescladas |
| Fórmulas | 420 `H = E/D` + 105 `SUM(C..G)` em 21 blocos = 525; **não há fórmula para `G` (brancas é entrada independente)** |
| Dados | Colunas `C–G` e `I–M` vazias nos tópicos ativos; todos os contadores = 0 → rendimento `null` |
| CF | 21 regras inválidas com fórmula literal `se+$H$4<50%`; não implementar (`PD-013`) |
| Validação | Nenhuma DV; status é texto livre (`PD-012`) |

### G-05 — Controle de Horas (aba 4)

| Item | Valor esperado |
|---|---|
| Semanas históricas | `67` linhas (5–71): 2023 = 16, 2024 = 25, 2025 = 26; cada uma com 7 dias (total 469 registros de dia) |
| Meta semanal | `I2 = 'PLANO DE ESTUDO'!N25 = 42h = 151.200 s`; `I5:I157 = $I$2` |
| Metas diárias exibidas (linha 2) | `B2=6h`, `C2:F2=8h` (constantes), `G2=6h`, `H2=6h` → soma exibida **50h**, divergente de 42h (`PD-007`) |
| Total geral (`M5`) | cache `68 days, 1:27:00` = **1.633,45h = 5.880.420 s** |
| Totais por ano | 2023: **304,40h = 1.095.840 s** (16); 2024: **357,43h = 1.286.748 s** (25); 2025: **971,62h = 3.497.832 s** (26) |
| Média semanal | `5.880.420 / 67 = 87.767,462687 s ≈ 24,38h/semana` |
| Percentual/alerta | `K = J/I` (196 fórmulas); CF `K5:K200 < 90%` vermelho; `K < 0,9` em **52** semanas; `K ≥ 0,9` em **15**; `K > 1` em **13** |
| Extremos | máximo `K = 1,23015873` na linha 65 (`J65 = 2 days, 3:40:00 = 186.000 s = 51h40min`); mínimo `K = 0,07142857` na linha 16 (`J16 = 3:00:00 = 10.800 s`) |
| Fórmulas | 550: `B2`, `G2`, `H2`, `I2` = referências a `'PLANO DE ESTUDO'!B24/L24/N24/N25` (4); `I5:I157 = $I$2` (153); `J5:J200 = SUM(B:H)` (196); `K5:K200 = J/I` (196); `M5 = SUM(J5:J71)` (1) → 4 + 153 + 196 + 196 + 1 = 550 |
| Anomalias | lacuna linha 45 `17/06 - 23/06` (2024) → linha 46 `29/01 - 02/02` (2025) (~31 semanas); rótulos inválidos linhas 15, 25, 27, 28, 32, 46; `H71='PROVA FINAL'` (texto ignorado no `SUM`); `A72='FIM '`; resíduos `A73:A200` (69..196) e `#DIV/0!` a partir da linha 158 (`PD-016`) |

### G-06 — Revisão PDF Projeto Missão (aba 5)

| Item | Valor esperado |
|---|---|
| Linhas | 12 disciplinas (linhas 2–13) |
| Totais | `ΣB = 147`; `ΣC = 45`; `ΣD = 91` (inclui `D13 = 0` constante); pendência real `Σ(B−C) = 102` (69,39%); `Σ(B−C)/ΣB` se usados os `D` = 91/147 = 61,90% |
| Fórmulas | `D2:D12 = B-C` (11 células; `D13 = 0` é constante); `F2:F13 = C/B`; `G2 = 1-(SUM(F2:F13)/COUNTA(F2:F13)) = 0,5693945503` |
| Média dos progressos | `1 − G2 = 0,4306054497` (43,06%); soma dos percentuais exibidos `ΣF = 5,167265` (valor arredondado para conferência) |
| Arquivologia (linha 13) | `B13=11`, `C13=0`, `D13=0` constante → `pendentes` calculado `11`; `F13 = 0`; alerta `PD-018` |
| Datas | `E2:E9` = 15/07/2025 a 23/07/2025 (8 linhas); `E10:E13` vazias |
| DV | Única validação de dados da pasta, customizada e obscura, com `showErrorMessage=False` (`PD-019`) |

### G-07 — Raio X PF (aba 9)

| Disciplina (texto original) | Itens | Soma das quantidades |
|---|---:|---:|
| `CONTABILIDADE GERAL` | 11 | 187 |
| `ESTATÍSTICA` | 21 | 261 |
| `INFORMÁTICA` | 20 | 855 |
| ` Língua Portuguesa ` | 22 (21 com quantidade + linha 74 sem quantidade) | 1.970 |
| `Redação Oficial` | 14 | 183 |
| `Raciocínio Lógico` | 23 | 333 |
| `Noções de Direito Administrativo` | 12 | 793 |
| `Noções de Direito Constitucional` | 15 | 544 |
| `Noções de Direito Penal` | 31 | 806 |
| `Noções de Direito Processual Penal` | 5 | 418 |
| **Total** | **174** (173 com quantidade) | **6.350** |

- `C = ROUND_HALF_UP(quantidade / total da disciplina, 2)`; `D = ROUND_HALF_UP(Σ quantidades até a linha / total, 2)` — conferido em todos os 173 tópicos com quantidade (0 divergências).
- **LP linha 74:** `Classes de palavras ` tem `B` vazio, `C = 0,13`, `D` vazio; os totais da disciplina continuam `1.970` (soma das quantidades existentes).
- **Revisões:** 20 datas + 1 texto `E61='Data mining 30/05'`; 0 fórmulas na aba (snapshot estático).
- Somas de `C` por disciplina divergem de `1,00` por arredondamento (faixa observada `0,96`..`1,11`); não forçar fechamento em 100%.

### G-08 — Aulas — aba `FINAL` (aba 10)

| Item | Valor esperado |
|---|---|
| Registros | 84 linhas (5–88); datas contíguas de `2024-02-04` a `2024-04-27`; `D (total) = 10` em 84/84 |
| `Concluído` | `sim` 12 / `não` 72; relação `sim ⇔ A ≥ 10` em 84/84 (inferida) |
| Somas | `ΣA = 355h = 1.278.000 s` (videoaula); `ΣF = 418` (questões); `ΣG = 99` (pontos líquidos); `ΣH = −245h = −882.000 s` (repo aula) |
| `Repo Aula` | `H = A − D` em 48/48 linhas preenchidas (linhas 5–52); após a linha 52, `H` vazio; `H = A − 10` (em horas) |
| `Pontos Líquidos` | `F/G` preenchidos até a linha 38 (34 registros); 16 linhas com `F=0, G=0`; 18 com `F>0` e `G` variado (inclui `-4` na linha 20 e `-6` na linha 24); sem fórmula derivável para `F>0`; linha 28 `F=58 → G=0`; exemplos contraditórios `(A=10,F=20)→G=14` (linha 8) e `(A=10,F=20)→G=-4` (linha 20) |
| Linha 8 (exemplo) | `A=10`, `não/sim` = `sim`, `C (dia)=4`, `D=10`, `E=2024-02-07`, `F=20`, `G=14`, `H=0` |
| Linha 5 | `A=6`, `não`, dia 1, data `2024-02-04`, `F=0`, `G=0`, `H=-4` |
| Descontinuidade | `C58=54` → `C59=56` (dia 55 ausente); linha 59 = `A=1`, `não`, dia 56, data `2024-03-29`, `F/G/H` vazios |
| Colunas I/J | Vazias em todas as linhas (apenas `J86=' '`); sem cálculo |
| Fórmulas | 0 fórmulas na aba |

### G-09 — Revisão Simulados (aba 11)

| Item | Valor esperado |
|---|---|
| Blocos | 10: Informática 19 itens/11 status; Estatística 15/4; Contabilidade 14/4 (inclui 2 linhas extras); RLM 9/7; Português 16/11; Redação Oficial 4/3; Administrativo 8/0; `Noções de Direto Constitucional` 9/0 (typo preservado); Penal e Processual Penal 8/3; Leis Especiais 5/0 |
| Total | **107 tópicos**, **43 status** preenchidos |
| Observação | `G23='OBS: 20 Questões de cada assunto'` |
| 13 grafias de status | `Ok` 15; `Revisar` 6; `ESTUDAR**` 5; `OK` 4; `ok` 2; `Estudar` 2; `Terminar` 2; `Revisar > 100` 2; `Revisar > 50` 1; `Estudar**` 1; `estudar hj` 1; `Estudar 10x mais` 1; `CPC 16` 1 |
| Linha 5 da planilha (exemplo) | Tópico `Comitê de Pronunciamentos Contábeis (CPC 00 ok, 01, 04, 12, 16, 26 ok, 27, 46, 48)` (célula `E5`) com status `CPC 16` (célula `F5`, 4º item do bloco Contabilidade) — preservado como texto, não convertido |

### G-10 — Demais abas e contagens de importação

| Aba | Conteúdo esperado |
|---|---|
| 6 `MATERIAL DE ESTUDO` | 1 registro: disciplina `Português\nVariados: Domínio Da Estrutura Diafórica`; tipo `PDF`; título `Aula 1 – Compreensão e Interpretação de Textos Gêneros`; autor/editora/ano vazios |
| 7 `ANÁLISE DE MATÉRIAS` | 3 registros: temas `00 Objeto, Objetivo e Finalidade da Contabilidade`, `01 Componentes_Patrimoniais`, `02 Contas Patrimoniais Teoria das Contas_e_Plano_de_Contas`; `B = 'Contabilidade '` (espaço final); `E = 'concluido'` (sem acento); datas/observações vazias |
| 8 `PLANEJAMENTO DAS MATERIAS` | 0 células; 2 imagens (3 faixas e 2 faixas); nenhum dado importável (`PD-010`) |
| Contagens de promoção | 10 disciplinas; 77 tópicos; 77 desempenhos; 385 revisões (77 × 5); 1 plano; 7 metas; 44 blocos; 7 blocos de foco; 2 estratégias; 3 grupos; 15 itens de estratégia; 67 semanas; 469 dias; 17 simulados; 220 resultados; 1 progresso; 12 itens de PDF; 1 snapshot Raio X; 174 itens; 84 aulas; 1 checklist; 107 itens de checklist; 1 material; 3 análises → **1.785 registros de domínio** (+ 1 job em `importacoes_excel` = 1.786) |
| Cenários de falha de importação | macro (`ARQUIVO_COM_MACRO`), formato inválido (`TIPO_DE_MIDIA_NAO_SUPORTADO`), corrompido (`ARQUIVO_CORROMPIDO`), > 10 MB (`ARQUIVO_MUITO_GRANDE`), hash duplicado (`IMPORTACAO_HASH_DUPLICADO`), falha na promoção → rollback e status `FALHOU` |

---
## 3. Matriz de cenários de equivalência (`TE-01`..`TE-38`)

Cada cenário é um **teste de aceite de equivalência**: descreve o oráculo, os dados de entrada e as asserções mínimas. A coluna “Camada” indica onde o núcleo do teste vive; a verificação de API/contrato correspondente é obrigatória quando o cenário atravessa a aplicação. Os IDs `TE-xx` são os mesmos referenciados por `REGRAS-DE-NEGOCIO.md`, `PENDENCIAS-E-DUVIDAS.md`, `CASOS-DE-USO.md` e `CONTRATOS-API.md`.

### 3.1 Simulados e Aferição de Rendimento — `M05` / `UC-07`, `UC-08`

#### TE-01 — Registro de simulado e totais ponderados
- **Regras / pendências:** `RN-AF-01`, `RN-AF-05`; `PD-001` (legenda). **Camada:** domínio + API (`POST/GET /simulados`, `PUT /simulados/{id}/resultados`).
- **Dados:** simulado “SIMULADO INICIAL” com resultados sintéticos de pesos diferentes (ex.: 30 questões → 27 certas/3 erradas; 90 questões → 36 certas/54 erradas) e o bloco real 1 (`120/63/57`).
- **Asserções:**
  1. `totalQuestoes = Σ totalQuestoes`, `totalCertas = Σ certas`, `totalErradas = Σ erradas`.
  2. `totalEmBranco = totalQuestoes − totalCertas − totalErradas` (não é `Σ emBranco` das linhas, embora coincida quando não há inconsistência).
  3. `rendimentoTotal = totalCertas / totalQuestoes` ponderado: no exemplo sintético, `63/120 = 0,525`, e **não** a média simples dos rendimentos (`(27/30 + 36/90)/2 = 0,65`). No bloco 1, `0,525` e `nivelTotal = "2"`.
  4. `POST` com `resultados` vazios → totais `0`, `rendimentoTotal = null`, `nivelTotal = null`, sem `#DIV/0!`.
  5. `GET /simulados` retorna `SimuladoResumoDto` com os mesmos agregados; `nivelTotal` é apenas `"1"`, `"2"` ou `"3"` (sem rótulo textual enquanto `PD-001` estiver aberta).
- **Bordas:** `totalQuestoes = 0` em resultado; `certas = 0`/`erradas = 0`; `total = 126` (blocos 9–12, 14 → `64/126 = 0,507937`, `57/126 = 0,452381`, `68/126 = 0,539683`).

#### TE-02 — Em branco derivado e células constantes do bloco 1
- **Regras / pendências:** `RN-AF-02`; `PD-003`. **Camada:** domínio + importação + API.
- **Dados:** bloco 1 real (`F3:F17` constantes `0`; todas as linhas com `C = D + E`); resultado com `C=30, D=20, E=7`; entrada de API contendo `emBranco` (campo somente leitura).
- **Asserções:**
  1. `emBranco = total − certas − erradas` é sempre derivado; `30 − 20 − 7 = 3`.
  2. No bloco 1, `emBranco = 0` em 15/15 linhas após o recálculo (o literal `0` do Excel coincide com o derivado).
  3. A importação registra alerta `PD-003` (células constantes em vez de fórmula), sem alterar valores.
  4. `emBranco` enviado no input é rejeitado como campo desconhecido (`400`) ou ignorado explicitamente — **contrato:** `400 REQUISICAO_INVALIDA`/`VALIDACAO_INVALIDA`, nunca aceito como entrada.
  5. `certas + erradas > totalQuestoes` → `422 VALIDACAO_INVALIDA` (proposto); na importação, gera alerta `PD-003`/`PD-030` e preserva o dado histórico.
- **Bordas:** `C=D+E` → `0`; `C=0, D=0, E=0` → `0`.

#### TE-03 — Níveis (`>=80%`, `<50%`) e exceção histórica `H11` (`51%`)
- **Regras / pendências:** `RN-AF-04`; `PD-001`, `PD-002`. **Camada:** domínio + importação + API.
- **Tabela de oráculo (regra padrão, resultado novo):**

| Rendimento | Nível | Observação |
|---|---|---|
| `0` (total > 0) | `"1"` | `0 < 0,50` |
| `0,499999` | `"1"` | logo abaixo do limite |
| `0,50` | `"2"` | `50%` não é `< 50%` (ex.: bloco 13: `60/120`) |
| `0,525` | `"2"` | bloco 1 (`63/120`) |
| `0,799999` | `"2"` | logo abaixo de 80% |
| `0,80` | `"3"` | `80%` é `>= 80%` (bloco 4: `96/120`) |
| `0,883333` | `"3"` | bloco 5 (`106/120`) |
| `null` (`total = 0`) | `null` | sem `#DIV/0!` |

- **Exceção `H11`:** no resultado importado do bloco 1, linha 11 (`Raciocínio Logico `, 12 questões, 5 certas, 7 erradas, `G11 = 0,4166666667`):
  1. `nivel = "1"` e `limiteInferiorNivel = 0.51` persistido.
  2. Limite `0,505` nesse resultado específico → `"1"`; o mesmo `0,505` em resultado novo → `"2"` (limite `0,50`, `limiteInferiorNivel = null`).
  3. `0,50` no resultado excepcional → `"1"` (pois `< 0,51`); `0,51` → `"2"`; `0,80` → `"3"` (limite superior não muda).
  4. `GET /simulados/{id}` retorna `aviso PD-002`; 566 demais células permanecem com limite `0,50`.
  5. Nenhum rótulo textual é inventado para `"1"`, `"2"`, `"3"` (`PD-001`); se a UI exibir legenda, é configuração explícita.
- **Bordas:** exatamente `0,51` e `0,80`; valores gravados como `numeric(9,6)` — comparar após arredondamento half-up a 6 casas; `total = 0` → `rendimento = nivel = null`.

#### TE-04 — Identidade, ordem e títulos dos 17 simulados
- **Regras / pendências:** `RN-AF-01`, `RN-AF-06`; `PD-005`. **Camada:** importação + API (`GET /simulados`).
- **Dados:** os 17 blocos preenchidos e os 10 blocos-modelo (`18–27`) da aba 1.
- **Asserções:**
  1. São importados exatamente **17** simulados e **220** resultados; blocos 18–27 (títulos `NOME DA MATÉRIA OU SIMULADO`, totais `0`, `#DIV/0!`) são ignorados, com alerta de importação.
  2. `ordem` = posição do bloco (1..17); `numeroOriginal` = valor da coluna `A` do bloco (ex.: bloco 4 com `A73=3` e título `SIMULADO 4` → `ordem = 4`, `numeroOriginal = 3`); `blocoOrigem` = 1..17.
  3. Títulos preservados exatamente: `SIMULADO INICIAL`, `SIMULADO 2`, `SIMULADO 3`, `SIMULADO 4`, `SIMULADO 5`, `SIMULADO 6`, `Simulado 7`, `Simulado 8`, `2° Simulado Missão Papa Fox (v14)`, `4° Simulado Missão Papa Fox (v14)`, `6°…`, `8°…`, `10°…`, `12°…`, `14°…`, `16°…`, `17° Simulado Missão Papa Fox (v14)` (conferir espaçamento exato do original no golden).
  4. Ordenação padrão por `ordem`; `ordem` duplicada em `POST` → `409 CONFLITO_UNICIDADE`; `titulo` vazio → `422`.
  5. Totais dos 17 blocos conferem com a tabela de `G-02` (ex.: bloco 9 e 11 com 126 questões → `0,507937`; bloco 14 → `0,452381`).
- **Bordas:** títulos com `°` e parênteses; bloco 8 com 16 resultados (`ECA` em `B186`); blocos 15–17 com 9 resultados.

#### TE-05 — Gráfico por simulado e exclusão de `TOTAL`/referências quebradas
- **Regras / pendências:** `RN-AF-07`; `PD-004`; `UC-07`, `UC-08`. **Camada:** domínio/aplicação + API (`GET /simulados/{id}/grafico`) + componente de gráfico.
- **Dados:** bloco 1 (15 resultados) e bloco 6; simulado sem resultados; referências quebradas dos gráficos 3–7 e 17–27 (`G363:G383`/`B363:B383`).
- **Asserções:**
  1. `GET /simulados/{id}/grafico` retorna somente as disciplinas do próprio simulado, na ordem de `resultados[].ordem`, com `rendimento` e `nivel` calculados; a linha `TOTAL` nunca aparece.
  2. Bloco 1: 15 itens; `Raciocínio Lógico` com `0.416667`/`"1"` (limite 51%) — o gráfico não recalcula com limite diferente do resultado persistido.
  3. O gráfico do bloco 3 não referencia o bloco 4 nem o bloco 16; o gráfico do bloco 17 não aponta para `G363:G383`.
  4. Simulado sem resultados → `itens: []`, HTTP `200`, sem erro de divisão por zero.
  5. `GET /simulados` lista 17 itens com `rendimentoTotal`/`nivelTotal` (histórico) e permite abrir o detalhe; `PD-004` documentado em aviso de importação.

### 3.2 Plano de Estudo e Estratégia — `M03` / `UC-05`, `UC-16`

#### TE-06 — Plano semanal: metas, grade, rotação e blocos de foco
- **Regras / pendências:** `RN-PE-01`..`RN-PE-05`, `RN-PE-08`, `RN-PE-09`, `RN-CT-01`; `PD-006`, `PD-007`, `PD-009`, `PD-010`, `PD-011`. **Camada:** domínio + importação + API (`/planos-estudo`).
- **Asserções de importação (G-03):**
  1. 1 plano; 7 metas diárias de `21600 s` → `metaSemanalSegundos = 151200` (42h).
  2. Grade com **44 blocos** (37 de estudo + 7 de almoço), 7 dias (ISO 1 = segunda … 7 = domingo), faixas das 04:00 às 24:00; `cargaGradeSegundos = 241200` (67h); segunda a sábado 10h/dia de estudo, domingo 7h (Simulado 4h + Correção 3h).
  3. `divergenciaMetaCarga = true`; `avisos` contém `PD-006` (`BLOQUEANTE`) e `PD-007`; o plano não ajusta a meta para 67h nem reduz a grade.
  4. Rotação da tarde: segunda `Direitos/Direitos/Estatística`; terça `RLM/RLM/Direitos`; quarta `Estatística/Estatística/Direitos`; quinta `Direitos/Direitos/RLM`; sexta `RLM/RLM/Direitos`; sábado `Redação×3`; domingo `Simulado` 08–12, `Almoço` 12–14, `Correção` 14–17.
  5. `blocosFoco`: **7 registros independentes** — 3 `POSICAO` (1º: `9000 s`, 3 blocos × `3000 s`; 2º: `7200 s`, 3 × `2400 s`; 3º: `5400 s`, 3 × `1800 s`) e 4 `DISCIPLINA_PRIORIZADA` (`Contabilidade 9000 s`, `Português 7200 s`, `Informática 5400 s`, `RLM 5400 s`). Nenhum vínculo é inferido entre posições e disciplinas nem com a grade (`PD-009`).
  6. Ordem/siglas `Q3:S13` (LP, NDA, NDC, NDP, NDPP, LE, EST, RLM, INF, CG) preservada em `Disciplina.ordemEstrategia`; não confundir com `ordemGlobal` da estratégia imagem 2.
  7. Observações `S33:S35` preservadas no plano (`observacao`/`descricao`); imagem 1 registrada como descrição textual; a aba 8 (`PLANEJAMENTO DAS MATERIAS`) não gera dados (`PD-010`).
- **Asserções de API/domínio:**
  8. `PUT /planos-estudo/{id}/metas-diarias` exige os 7 dias (1..7, sem duplicatas); `metaSemanalSegundos` é recalculado como soma; `PUT` de dia negativo → `422 VALIDACAO_INVALIDA`.
  9. `POST /blocos`: `horaFim <= horaInicio` → `422 BLOCO_HORARIO_INVALIDO`; sobreposição no mesmo dia → `422 BLOCO_HORARIO_INVALIDO`; `tipoAtividade = DISCIPLINA` sem `disciplinaId` → `422 VALIDACAO_INVALIDA`; `duracaoSegundos = fim − início`; `24:00` aceito como fim.
  10. `PUT /blocos-foco` substitui o conjunto em transação; `origem = POSICAO` exige `cargaSegundos/quantidadeBlocos/duracaoBlocoSegundos > 0` e `disciplinaTexto = null`; `origem = DISCIPLINA_PRIORIZADA` exige `disciplinaTexto` (ou `disciplinaId`).
  11. `POST /publicar`: ativa o plano e desativa o anterior na mesma transação; tentativa de deixar dois planos ativos → `409`; `DELETE` apenas desativa (`ativo=false`), mantendo histórico.
  12. As CFs quebradas `"C1"`..`"C4"` não são implementadas (`PD-011`).

#### TE-07 — Estratégias conflitantes (`120` × `108`) e versão ativa
- **Regras / pendências:** `RN-PE-05`..`RN-PE-08`, `RN-PE-09`; `PD-008`, `PD-010`. **Camada:** importação + domínio + API (`/estrategias-questoes`).
- **Asserções de importação:**
  1. Duas estratégias independentes e **não mescladas**: `image2` (3 grupos, 10 itens, **120** questões) e `image3` (0 grupos, 5 itens, **108** questões).
  2. `image2`: G1 = Português 1/24, Informática 2/36, Contabilidade 3/24, RAC. LÓGICO 4/10 (subtotal 94); G2 = Estatística 5/10, Constitucional 6/4, Administrativo 8/4 (18); G3 = Penal 7/2, Proc. Penal 9/3, Leg. Especial 10/3 (8); `totalQuestoes = 120`; RLM e Estatística com **10** questões cada.
  3. `image3`: Informática 36 (dificuldade `I`), Português 24 (`II`), Contabilidade 24 (`III`), Estatística 12 (`III`), RLM 12 (`I`); `totalQuestoes = 108`; ciclo `Contabilidade → Estatística → Português → Informática → RLM → Contabilidade` reproduzido em `ciclo[]` por `ordemCiclo`; RLM e Estatística com **12** questões cada.
  4. `S33` (`Estatística 12 Questões`) e `S34` (`RLM 12 Questões`) ficam preservados no plano; o conflito com `image2` gera aviso `PD-008` (`BLOQUEANTE`), sem escolher versão automaticamente.
  5. Nenhuma estratégia nasce ativa (`ativa = false`) até decisão ou chamada explícita de ativação.
- **Asserções de API/domínio:**
  6. `POST /ativar` ativa uma e desativa a outra na mesma transação; nunca há duas `ativa = true` (índice único parcial).
  7. `GET /estrategias-questoes?ativa=true` retorna no máximo 1; `GET /{id}` traz `totalQuestoes` recalculado dos itens e `grupos[].totalQuestoes`.
  8. `DELETE` de estratégia ativa → `409 ESTRATEGIA_ATIVA_CONFLITO`; item com `ordemGlobal` repetida → `409 CONFLITO_UNICIDADE`; `dificuldade` fora de `{I, II, III}` → `422`.
  9. Aba 8 sem dados: nenhum item de estratégia é criado a partir de `image4.jpg`/`image5.png` (`PD-010`).

### 3.3 Gerenciamento de Tópicos — `M02` / `UC-02`, `UC-03`, `UC-04`

#### TE-08 — Catálogo de disciplinas, tópicos, blocos e aliases
- **Regras / pendências:** `RN-GE-01`, `RN-CT-02`, `RN-CT-04`, `RN-PE-04`; `PD-012`, `PD-015`, `PD-027`. **Camada:** importação + domínio + API (`/disciplinas`, `/topicos`).
- **Asserções de importação (G-04):**
  1. 10 disciplinas e **77 tópicos** dos blocos nomeados: LÍNGUA PORTUGUESA 7; NOÇÕES DE DIREITO ADMINISTRATIVO 8; NOÇÕES DE DIREITO CONSTITUCIONAL 4; `NOÇÕES DE DIREITO PENAL ` 7 (espaço final preservado no texto importado); NOÇÕES DE DIREITO PROCESSUAL PENAL 3; LEGISLAÇÃO ESPECIAL 10; ESTATÍSTICA 5; RACIOCÍNIO LÓGICO 7; INFORMÁTICA 14; CONTABILIDADE GERAL 12.
  2. Blocos 11–21 ignorados: 11–17 sem matéria/tópicos, 18–20 `MATÉRIA 1` vazios, 21 `MATÉRIA 1` com único tópico `SELA` (`B457`) — nenhum vira disciplina/tópico; alerta `PD-015`.
  3. Estrutura de cada bloco: numeração em `A`, tópico em `B`, status `C`, total `D`, certas `E`, erradas `F`, brancas `G`, rendimento `H`, revisões `I:M`; 21 blocos no total (incluindo os ignorados).
  4. Status vazio → `statusTexto = null`; não há enum (`PD-012`).
- **Asserções de API/domínio:**
  5. `GET /disciplinas` retorna 10 itens; `GET /disciplinas/{id}/topicos` retorna os tópicos do bloco na ordem original.
  6. Aliases (propostos, `PD-027`): `Lingua portuguesa`, `língua portuguesa`, `LÍNGUA PORTUGUESA` resolvem para a mesma disciplina; `Estatítisca` (typo do simulado), `RACIOCÍNIO LÓGICO`, `Raciocínio Logico ` e `RLM` resolvem para Estatística/RLM quando cadastrados como alias; o texto original em cada registro nunca é reescrito.
  7. `POST /disciplinas` duplicada (nome ou sigla, normalizado) → `409 CONFLITO_UNICIDADE`; alias duplicado → `409`; `DELETE` de disciplina com tópicos/planejamentos referenciados é bloqueado (`409 REGRA_NEGOCIO_VIOLADA`, proposto) ou exige desvínculo explícito.
  8. `POST /topicos` sem `disciplinaId` → `422`; `ordem` duplicada na disciplina → `409`/`422`; tópico com texto vazio → `422`.

#### TE-09 — Desempenho de tópico: contadores, rendimento e alerta inexistente
- **Regras / pendências:** `RN-GE-02`, `RN-GE-03`, `RN-GE-06`; `PD-012`, `PD-013`. **Camada:** domínio + API (`PUT /topicos/{id}/desempenho`).
- **Dados:** tópico com `total=12, certas=5, erradas=7, brancas=0`; tópico com `total=0`; tópico com `brancas > 0` e `certas + erradas + brancas = total` (ex.: `10/6/3/1`).
- **Asserções:**
  1. `brancas` é entrada independente e persistida como enviada; **não** é derivada de `total − certas − erradas` (diferente de `Aferição`, `RN-GE-02` vs `RN-AF-02`).
  2. `rendimento = certas / total`; `total = 0` → `rendimento = null` (nunca `#DIV/0!`). `5/12 → 0,416667`; `6/10 → 0,6`.
  3. Totais do bloco/disciplina: `total = Σ`, `certas = Σ`, `erradas = Σ`, `brancas = Σ`; `rendimento` do total é `Σ certas / Σ total` (ponderado), não média dos rendimentos.
  4. Nenhum alerta condicional de `< 50%` é calculado nem exibido, pois a CF do Excel é inválida (`se+$H$4<50%`, `PD-013`); a UI pode apenas destacar visualmente de forma opcional, sem regra de bloqueio.
  5. `certas + erradas + brancas > total` → `422 VALIDACAO_INVALIDA` (proposto); campos negativos → `422`.
  6. Importação dos 77 tópicos: contadores `0`, `rendimento = null`; alerta `PD-013` pela CF inválida.

#### TE-10 — Revisões 1ª a 5ª posições
- **Regras / pendências:** `RN-GE-04`; `PD-014`. **Camada:** domínio + API (`PUT /topicos/{id}/revisoes`).
- **Dados:** tópico dos 77 importados; 385 posições (77 × 5) importadas como não concluídas.
- **Asserções:**
  1. Todo tópico possui exatamente 5 posições `1..5`, inicialmente `concluida = false`, `data = null`.
  2. `PUT /topicos/{id}/revisoes` com `revisao = 1..5` e `concluida = true` marca a posição; `GET` reflete o estado; marcar novamente é idempotente.
  3. `revisao = 0` ou `6` → `422 REVISAO_FORA_DO_INTERVALO`; `revisao` ausente → `400/422`.
  4. Enviar `data` preenchida → `422 OPERACAO_NAO_SUPORTADA_PENDENTE` citando `PD-014` enquanto a semântica (data prevista × data realizada) não for decidida; nenhuma data é importada do Excel.
  5. A lista de tópicos retorna as 5 posições em ordem; alteração não afeta `desempenhos_topico`.

### 3.4 Controle de Horas — `M04` / `UC-06`, `UC-15`

#### TE-11 — Meta semanal como snapshot e percentual da semana
- **Regras / pendências:** `RN-CH-01`, `RN-CH-02`, `RN-CH-03`; `PD-006`, `PD-007`. **Camada:** domínio + API (`/controle-horas/semanas`).
- **Dados:** semana sintética com 7 dias de `6h` (`21600 s`); semana vazia (todos os dias `0`); plano ativo com meta `151200 s`.
- **Asserções:**
  1. `POST /semanas` sem `metaSegundos` copia `metaSemanalSegundos` do plano ativo → `151200`; sem plano ativo → `422 VALIDACAO_INVALIDA`.
  2. Alterar a meta do plano depois **não** reescreve `meta_segundos` de semanas existentes; nova semana copia o novo valor.
  3. `horasCumpridasSegundos = Σ dias[].duracaoSegundos`; 7 × `21600 = 151200`; `percentual = 151200/151200 = 1.0`; `alertaMeta = false`.
  4. Semana com 3h no total (`10800 s`): `percentual = 0.07142857`; `alertaMeta = true`.
  5. `metaSegundos = 0` → `percentual = null` e `alertaMeta = null`/`false` (sem divisão por zero; contrato: `alertaMeta = false`); `metaSegundos < 0` → `422`.
  6. `dias` com 6, 8 ou dia duplicado → `422 VALIDACAO_INVALIDA`; `duracaoSegundos` negativo ou `> 86400` → `422`.
  7. O snapshot importado de cada semana é `151200 s` (42h), inclusive nas 67 semanas; a divergência com as metas diárias exibidas no Excel (6h/8h = 50h) não é replicada na API (`PD-007`), apenas registrada em aviso.

#### TE-12 — Alerta de 90% e percentuais acima de 100%
- **Regras / pendências:** `RN-CH-04`; `PD-007`. **Camada:** domínio + API.
- **Dados:** semanas sintéticas com `J = 151200 × k` para `k ∈ {0; 0,899999; 0,90; 0,904762; 1,0; 1,000001; 1,23015873}` e a linha 65 real (`186000 s`, `1,23015873`).
- **Asserções:**
  1. `alertaMeta = percentual < 0.90` (estrito): `0.899999 → true`; `0.90 → false`; `1.0 → false`; `1.23015873 → false`.
  2. **Não há teto de 100%:** percentual `> 1` é válido, persistido e exibido; `POST/PUT` com horas acima da meta não retorna erro.
  3. `0%` → `percentual = 0`, `alertaMeta = true` (se `meta > 0`).
  4. A regra é consistente entre `SemanaHorasDto.alertaMeta`, `ResumoControleHorasDto.semanasAbaixo90` e o destaque visual da UI; nenhuma cor é calculada no cliente com lógica divergente.
  5. O limiar é fixo em `0,90` (não configurável no MVP); a CF do Excel (`K5:K200 < 90%`) é a evidência.

#### TE-13 — Histórico importado: 67 semanas, totais, anos e lacuna
- **Regras / pendências:** `RN-CH-01`, `RN-CH-03`, `RN-CH-05`; `PD-016`. **Camada:** importação + API (`GET /semanas`, `GET /resumo`).
- **Asserções de importação (G-05):**
  1. 67 semanas (linhas 5–71): 2023 = 16, 2024 = 25, 2025 = 26; 469 registros de dia (67 × 7).
  2. Totais exatos: 2023 `1.095.840 s` (304,40h); 2024 `1.286.748 s` (357,43h); 2025 `3.497.832 s` (971,62h); geral `5.880.420 s` (`M5`, 1.633,45h).
  3. `horasCumpridasSegundos` de cada semana = `SUM(B:H)`; conferir linha 65 = `186000 s` (2 dias, 3:40:00) e linha 16 = `10800 s` (3:00:00); `metaSegundos = 151200` em todas.
  4. `rotuloPeriodo` é o texto original (ex.: `11/09 - 17/09`, `21/07 - 27/07`); `ano` = valor da coluna `L`; quando o rótulo não permite data válida (linhas 15, 25, 27, 28, 32, 46) → `dataInicio = dataFim = null`, sem erro; `rotuloPeriodo` preservado.
  5. Lacuna: linha 45 (`17/06 - 23/06`, 2024) seguida da linha 46 (`29/01 - 02/02`, 2025) — nenhuma semana sintética é criada para preencher as ~31 semanas; alerta `PD-016`.
  6. `H71 = 'PROVA FINAL'` não é duração nem dia: ignorado no cálculo; `A72 = 'FIM '` não é semana; linhas 72–200 (incluindo resíduos `A73:A200` e `#DIV/0!` a partir de 158) não são importadas.
  7. As referências `B2/G2/H2/I2` da aba 4 são lidas como snapshot de 6h/6h/6h/42h; os valores exibidos `C2:F2 = 8:00` (50h) não são copiados para a meta oficial (`PD-007`).
- **Asserções de API:**
  8. `GET /controle-horas/semanas?ano=2024` retorna 25 itens; paginação/ordenação funcionam; `GET /resumo` sem filtro retorna `totalSemanas = 67`, `totalGeralSegundos = 5880420`, `porAno` com os três totais.
  9. `DELETE` em semana importada → `409 REGRA_NEGOCIO_VIOLADA`; `PUT` em semana importada recalcula derivados e mantém `origemImportacaoId`.

#### TE-14 — Resumo anual, distribuição de percentuais e extremos
- **Regras / pendências:** `RN-CH-03`, `RN-CH-04`, `RN-CH-05`, `RN-CT-03`; `PD-016`. **Camada:** API (`GET /controle-horas/resumo`) + domínio.
- **Dados:** histórico importado (67 semanas).
- **Asserções:**
  1. `semanasAbaixo90 = 52`; `semanasAcima100 = 13`; semanas com `K ≥ 90% = 15` (52 + 15 = 67).
  2. Máximo: linha 65 (`K = 1,23015873`, `186000 s`); mínimo: linha 16 (`K = 0,07142857`, `10800 s`); `ultimaSemana` = linha 71 (`2025`, `21/07 - 27/07`, `38h/42h = 0,904762`, sem alerta).
  3. `mediaSemanalSegundos = 5880420 / 67 = 87767.462687 → 87767.46` (2 casas half-up) ≈ `24,38h/semana`; com `ano=2023` e `ano=2025`, a média é recalculada sobre as semanas filtradas.
  4. `filtroAno` replica o parâmetro; `porAno` traz `ano`, `totalSegundos`, `semanas`; `avisos` inclui `PD-016`.
  5. Percentuais na API são frações decimais (`0.904762`), nunca `90.4762`; formatação `%`/`h` é responsabilidade da apresentação.
  6. Conferência de que a lacuna de ~31 semanas não altera os totais (os totais vêm das 67 semanas existentes).

### 3.5 Revisão PDF Projeto Missão — `M08` / `UC-10`

#### TE-15 — Pendentes, progresso por item e ausência de dados
- **Regras / pendências:** `RN-RP-01`, `RN-RP-02`; `PD-017` (aviso). **Camada:** domínio + API (`/progresso-pdfs`).
- **Dados:** 12 itens importados (G-06); item sintético com `totalPdfs = 0`; item com `lidos = 5, total = 3`.
- **Asserções:**
  1. Importação: 1 progresso + 12 itens; `pendentes = totalPdfs − lidos` para todos; `progresso = lidos / totalPdfs` (ex.: Contabilidade `11/16 = 0,6875`; Direito Penal `3/15 = 0,2`; Direito Proc Penal `4/4 = 1`; Estatística `0/21 = 0`).
  2. Item com `totalPdfs = 0` → `progresso = null`, `pendentes = 0 − lidos` (contrato: `lidos` deve ser `0`; `lidos > 0` → `422 VALIDACAO_INVALIDA`), sem erro de divisão por zero (`CA-M08-03`).
  3. `lidos > totalPdfs` em `POST/PUT` → `422 VALIDACAO_INVALIDA`; `totalPdfs` negativo → `422`.
  4. `PUT /progresso-pdfs/{id}/itens/{itemId}` recalcula `pendentes`, `progresso` e totais/KPI na resposta; `POST` com `ordem` duplicada → `409`.
  5. `GET /progresso-pdfs/{id}` inclui `avisos[]` com `PD-017` no resumo/totais; o item Arquivologia traz `PD-018` (ver TE-16).
  6. Editar apenas `ultimaLeitura` não altera `totalPdfs`, `lidos`, `pendentes` nem progresso; data futura apenas gera aviso (proposto).

#### TE-16 — Arquivologia `D13 = 0`, totais e pendência real
- **Regras / pendências:** `RN-RP-01`, `RN-RP-02`; `PD-018` (e aviso `PD-017`). **Camada:** importação + domínio + API.
- **Dados:** linha 13 da aba 5 (`Arquivologia`, `B=11`, `C=0`, `D13=0` constante; `F13 = 0`).
- **Asserções:**
  1. `totalPdfs = 11`, `lidos = 0`, `pendentesImportado = 0` (valor fiel ao Excel), `pendentes = 11` (derivado), `progresso = 0`; o item exibe aviso `PD-018`.
  2. Totais: `Σ totalPdfs = 147`; `Σ lidos = 45`; `pendentesImportados = 91` (soma de `D2:D13`, incluindo `0`); `pendentesReais = Σ(total − lidos) = 102` (69,39% de 147).
  3. O KPI `totalQueFaltam` **não** é `102/147 = 0,693878`; ver TE-17. Na resposta do item, `pendentesImportado` é somente leitura e não é sobrescrito por `pendentes`.
  4. Se o usuário editar `totalPdfs`/`lidos` do item Arquivologia, `pendentes` e totais são recalculados e `pendentesImportado` pode ser limpo por decisão explícita; o item deixa de exibir `PD-018` somente após essa limpeza; os demais itens mantêm o snapshot.
  5. Importação registra alerta `PD-018` com célula `D13` e mensagem explicando a divergência `0 × 11`.
  6. `Σ D = 91` (61,90% de 147) também é exposto como `pendentesImportados`, lado a lado com `pendentesReais`.

#### TE-17 — KPI “TOTAL QUE FALTAM” (`1 − média simples dos progressos`)
- **Regras / pendências:** `RN-RP-03`; `PD-017`. **Camada:** domínio + API (`GET /progresso-pdfs/{id}/resumo`).
- **Dados:** os 12 progressos `F2:F13` (Contabilidade `0,6875`; Direito Administrativo `0,333333`; Constitucional `0,272727`; Penal `0,2`; Proc Penal `1`; Leis Especiais `0,066667`; Direitos Humanos `0,090909`; Informática `0,516129`; Português `1`; RLM `1`; Estatística `0`; Arquivologia `0`).
- **Asserções:**
  1. `Σ F = 5,16726539588`; média = `5,16726539588 / 12 = 0,4306054497`; `totalQueFaltam = 1 − 0,4306054497 = 0,5693945503` (API `0.569395`); `progressoMedio = 0,430605` (43,06%).
  2. O valor **não** é `1 − Σlidos/Σtotal = 1 − 45/147 = 0,693878` nem `102/147`; os dois indicadores coexistem: `totalQueFaltam` (fórmula original) e `pendentesReais`/`totalPdfs` (pendência ponderada).
  3. `G2` é calculado com `SUM(F2:F13)` e `COUNTA(F2:F13) = 12`; item sem dados entraria com `F = null` e é excluído do `COUNTA` (o MVP não tem item sem dados no snapshot importado; testar em snapshot novo com 1 item válido + 1 sem dados).
  4. Resposta inclui `avisos[]` com `PD-017` (`BLOQUEANTE`/`ATENCAO` conforme contrato — `ATENCAO` na resposta de PDFs, `BLOQUEANTE` no dashboard) explicando a divergência de rótulo.
  5. Arredondamento half-up a 6 casas na API; a UI exibe `56,94%`; `progressoMedio` exibido como `43,06%`.
  6. Nenhuma mudança no comportamento quando `PD-017` for decidida: o campo será renomeado/ajustado apenas em versão compatível, com teste atualizado.

### 3.6 Raio X PF — `M07` / `UC-12`

#### TE-18 — Estrutura, contagens e totais por disciplina
- **Regras / pendências:** `RN-RX-01`, `RN-RX-02` (contagens); `PD-021`, `PD-027`. **Camada:** importação + API (`GET /raio-x-pf/snapshots/{id}`, `/resumo`).
- **Dados:** aba 9 (10 blocos, 174 tópicos, 173 com quantidade; G-07).
- **Asserções:**
  1. 1 snapshot, 10 disciplinas, **174 itens** (173 com quantidade; LP linha 74 sem quantidade); `totalQuestoes = 6350`.
  2. Contagens e somas exatas por disciplina: Contabilidade 11/187; Estatística 21/261; Informática 20/855; ` Língua Portuguesa ` 22 itens (21 com quantidade)/1.970; Redação Oficial 14/183; Raciocínio Lógico 23/333; Noções de Direito Administrativo 12/793; Noções de Direito Constitucional 15/544; Noções de Direito Penal 31/806; Noções de Direito Processual Penal 5/418.
  3. Nomes das disciplinas preservados como no original (incluindo espaços nas extremidades de ` Língua Portuguesa `) no campo de texto; `disciplinaId` é `null` quando não resolvido (`PD-027`).
  4. 20 datas de revisão em `revisaoData`; 1 texto em `revisaoTexto` (`E61 = 'Data mining 30/05'`); nenhuma fórmula na aba.
  5. `GET /resumo` retorna `porDisciplina` com os 10 totais e soma geral 6.350; `POST /snapshots` cria snapshot vazio válido (`totalQuestoes = 0`, `itens = []`).
  6. Itens sem `quantidade` não entram na soma, mas contam em `quantidadeItens = 174`.

#### TE-19 — Percentual, percentual acumulado e arredondamento half-up
- **Regras / pendências:** `RN-RX-02`, `RN-RX-03`; `PD-021`. **Camada:** domínio + importação + API.
- **Dados:** todos os 173 itens com quantidade de G-07; exemplos: LP (637, 314, 147, 137, 119, 105); Contabilidade (36 → `0,19`).
- **Asserções:**
  1. `percentual = ROUND_HALF_UP(quantidade / total da disciplina, 2)` — igualdade exata em 173/173 itens (0 divergências).
  2. `percentualAcumulado = ROUND_HALF_UP(Σ quantidades até a linha / total da disciplina, 2)`, **somando quantidades brutas** e não os percentuais arredondados; igualdade em 173/173.
  3. Exemplos LP: `637/1970 = 0,32335… → 0,32`; `(637+314)/1970 = 0,48274… → 0,48`; `(637+314+147)/1970 = 0,55736… → 0,56` — a linha 74 sem quantidade é ignorada na soma acumulada.
  4. A soma dos `percentual` por disciplina não é forçada a `1,00` (faixa observada `0,96`..`1,11`); o fechamento é o total de quantidades.
  5. Meio exato (`x,xx5`) arredonda para cima (half-up), não banker's rounding; teste sintético: `quantidade = 1, total = 8` → `0,125 → 0,13`; `quantidade = 1, total = 200` → `0,005 → 0,01`.
  6. API retorna frações (`0.13`), persistidas em `numeric(6,4)`; tolerância de comparação `1e-4`; nenhum valor `13` (percentual inteiro) é retornado.
  7. No modo dinâmico (se `PD-022` permitir), `CA-M07-02` admite tolerância de 0,005 ponto percentual em relação ao cálculo esperado.

#### TE-20 — Linha 74 de Língua Portuguesa e snapshot estático
- **Regras / pendências:** `RN-RX-02`, `RN-RX-03`, `RN-RX-04`; `PD-021`, `PD-022`. **Camada:** importação + domínio + API.
- **Dados:** `Classes de palavras ` (`A74`), `B74` vazio, `C74 = 0,13`, `D74` vazio, `E74` vazio; itens vizinhos `Reescrita de Frases` (`B=314`, `C=0,16`, `D=0,48`) e `Pontuação` (`B=147`, `C=0,07`, `D=0,56`).
- **Asserções:**
  1. Item LP linha 74: `quantidade = null`, `percentual = 0.13` (importado), `percentualAcumulado = null`, `revisaoData = null`, `revisaoTexto = null`; aviso `PD-021` no item.
  2. O total da disciplina continua `1970` (soma das quantidades existentes); **não** inferir `187` nem qualquer quantidade para a linha 74.
  3. O item seguinte (`Pontuação`, linha 75) mantém `percentual = 0,07` e `percentualAcumulado = 0,56`, calculados como `(637+314+147)/1970` — a linha sem quantidade não soma, mas também não desloca os percentuais dos demais.
  4. O snapshot importado é somente leitura: `POST/PUT/DELETE` em itens → `422 OPERACAO_NAO_SUPORTADA_PENDENTE` citando `PD-022`; `PUT` de metadados (`nome`, `descricao`, `dataReferencia`) é permitido e não altera itens.
  5. `GET /resumo` sinaliza `PD-021`; `PD-022` aparece nos avisos do snapshot; `POST /snapshots` de snapshot novo vazio é permitido, mas a escrita em itens permanece bloqueada até a decisão do modo dinâmico.

#### TE-21 — Revisão em texto, datas e histórico
- **Regras / pendências:** `RN-RX-04`; `PD-021`, `PD-022`. **Camada:** importação + API.
- **Dados:** `E61 = 'Data mining 30/05'`; 20 células de data em `E`; snapshot importado.
- **Asserções:**
  1. `E61` é preservado literalmente em `revisaoTexto = "Data mining 30/05"`, com `revisaoData = null`; nunca é convertido em data (`30/05` não vira `2025-05-30` nem `2023-05-30`).
  2. As 20 datas reais (ex.: Contabilidade `2024-05-24`) são persistidas em `revisaoData` no formato `YYYY-MM-DD`, com `revisaoTexto = null`; nenhuma data é inventada para itens vazios.
  3. `PUT` de metadados do snapshot não altera `revisaoData`/`revisaoTexto`; `GET /snapshots` lista o snapshot com `totalQuestoes = 6350` e `quantidadeItens = 174`.
  4. O snapshot preserva `origem = "RAIO X PF"` e `dataReferencia = null` (o Excel não informa data de referência).
  5. Validação de `ItemRaioXInput` (se liberado após `PD-022`): `quantidade` inteiro ≥ 0 não obrigatório; `percentual`/`percentualAcumulado` nunca aceitos no input; `revisaoTexto` e `revisaoData` mutuamente exclusivos (proposto) → `422` se ambos preenchidos.

### 3.7 Importação Excel — `M01` / `UC-01`

#### TE-22 — Upload, validação do arquivo e identidade (hash)
- **Regras / pendências:** `RN-CT-01`, `RN-CT-02`, `RN-CT-04`; `PD-027`, `PD-030`. **Camada:** API/importação (`POST /importacoes/excel`).
- **Dados:** original `PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx` (SHA-256 `9B04EFADB6C4049B21CAD2C91B28BAAF13430CE34B1D14127500B6D83598FDCD`); arquivos inválidos sintéticos.
- **Asserções:**
  1. Upload válido → `202 Accepted` com `Location: /api/v1/importacoes/{id}` e `ImportacaoDto` com `status = "AGUARDANDO_CONFIRMACAO"` (processamento síncrono no teste), `nomeArquivo`, `tamanhoBytes = 467685`, `hashSha256` igual ao original, `resumo` com 11 abas e 2.862 fórmulas; nenhuma tabela de domínio é escrita ainda.
  2. O arquivo original é apenas lido (stream/cópia temporária); seu hash não muda; nenhum endpoint retorna o binário do Excel.
  3. `.xls`, `.csv`, arquivo sem assinatura ZIP ou texto renomeado → `415 TIPO_DE_MIDIA_NAO_SUPORTADO`; `.xlsx` corrompido → `422 ARQUIVO_CORROMPIDO`; `.xlsx` com `xl/vbaProject.bin` → `422 ARQUIVO_COM_MACRO`; > 10 MB → `413 ARQUIVO_MUITO_GRANDE`; JSON/multipart malformado → `400`.
  4. Hash já importado (política proposta): `409 IMPORTACAO_HASH_DUPLICADO` com o ID da importação existente em `extensions`/`errors`; se a política escolhida em `PD-030` for permitir reimportação, o status muda para `202` e o teste é ajustado conforme a decisão.
  5. `Idempotency-Key` repetida com o mesmo arquivo retorna a mesma importação (`202`, mesma resposta original conforme contrato) sem criar job duplicado.
  6. Upload não cria diretório de execução nem executa fórmulas/macros; `traceId` presente nos erros.

#### TE-23 — Staging, pré-visualização e alertas de pendências
- **Regras / pendências:** `RN-CT-02`, `RN-CT-04`; `PD-027`, `PD-030`. **Camada:** importação + API (`GET /{id}`, `/alertas`, `/pre-visualizacao`).
- **Dados:** importação do arquivo original em `AGUARDANDO_CONFIRMACAO`.
- **Asserções:**
  1. `GET /importacoes/{id}/pre-visualizacao` mostra, por aba, contagens e amostras sem promover dados; `importacoes_staging` contém células com `aba`, `linha`, `coluna`, `valor` (cache) e `formula` (quando houver), sem execução de fórmulas.
  2. `GET /importacoes/{id}/alertas` contém, no mínimo: `PD-002` (`H11` com 51%), `PD-003` (`F3:F17` constantes), `PD-004` (gráficos), `PD-005` (numeração/títulos), `PD-006`/`PD-007` (metas × grade), `PD-008` (estratégias), `PD-009` (blocos de foco), `PD-010` (aba 8), `PD-011` (CF aba 2), `PD-013` (CF aba 3), `PD-014` (revisões sem data), `PD-015` (`MATÉRIA 1`/`SELA`), `PD-016` (lacuna/rótulos), `PD-017`/`PD-018` (PDFs), `PD-020` (texto composto), `PD-021` (LP linha 74), `PD-023`/`PD-024` (aulas), `PD-025`/`PD-026` (checklist), `PD-027` (grafias divergentes), `PD-030` (baseline/cache).
  3. Cada alerta tem `aba`, `celula` (quando aplicável), `codigo` estável (ex.: `D13_CONSTANTE_ZERO`, `H11_LIMITE_51`, `GRAFICO_REFERENCIA_INVALIDA`), `tipo` (`DEFEITO`/`DIVERGENCIA`/`PENDENCIA`/`RESIDUO`/`VALIDACAO`), `severidade` (`INFO`/`ATENCAO`/`BLOQUEANTE`), `mensagem` e `regraRelacionada`/`pendenciaRelacionada`; alertas de `PD-006`, `PD-008` e `PD-017` têm `severidade = "BLOQUEANTE"`; contagem de alertas > 0.
  4. A pré-visualização não altera o status; `GET /importacoes/{id}` mostra `status = AGUARDANDO_CONFIRMACAO` e `resumo` consistente.
  5. Aliases propostos (`PD-027`) aparecem na pré-visualização como sugestões de vínculo, sem alterar os textos originais; `Lingua portuguesa`, `Estatítisca`, `RACIOCÍNIO LÓGICO`, `Contabilidade ` são mapeados como sugestão, mas os campos de texto permanecem como no arquivo.
  6. Cancelar antes de confirmar (`POST /importacoes/{id}/cancelar`) → `200` com `status = "CANCELADA"`; `confirmar` depois → `409 TRANSICAO_STATUS_INVALIDA`.

#### TE-24 — Confirmação transacional, contagens e idempotência
- **Regras / pendências:** `RN-CT-01`, `RN-CT-03`; `PD-030` (e `PD-027`). **Camada:** importação + PostgreSQL real + API (`POST /{id}/confirmar`).
- **Dados:** importação válida em `AGUARDANDO_CONFIRMACAO`; banco limpo (apenas migrações).
- **Asserções:**
  1. `confirmar` → `200 ImportacaoDto` com `status = "CONCLUIDA"`; a promoção inteira ocorre em **uma transação**.
  2. Contagens após a promoção (G-10): `simulados` 17; `simulados_resultados` 220; `planos_estudo_semanal` 1; `planos_metas_dia` 7; `planos_blocos_horario` 44; `planos_blocos_foco` 7; `estrategias_questoes` 2; `estrategias_grupos` 3; `estrategias_itens` 15; `disciplinas` 10; `topicos_programaticos` 77; `desempenhos_topico` 77; `topicos_revisoes` 385; `registros_horas_semanal` 67; `registros_horas_dia` 469; `progressos_leitura_pdf` 1; `progressos_leitura_pdf_itens` 12; `materiais_estudo` 1; `analises_materia` 3; `snapshots_raio_x` 1; `itens_raio_x` 174; `registros_aula` 84; `checklists_revisao_simulado` 1; `checklist_revisao_itens` 107 → **1.785 registros de domínio** (+ 1 linha em `importacoes_excel` = 1.786).
  3. Totais globais conferem: simulados 17/220; horas 5.880.420 s; PDFs 147/45; Raio X 6.350; aulas 1.278.000 s/418/99/−882.000 s; checklist 107/43.
  4. Segunda chamada `confirmar` na mesma importação → `409 TRANSICAO_STATUS_INVALIDA`; não duplica registros.
  5. Falha injetada no meio da promoção (ex.: violação de constraint em `itens_raio_x`) → rollback completo: todas as tabelas de domínio voltam a 0; `status = "FALHOU"` com `erro` sanitizado e `traceId`; `confirmar` novamente → `409` (ou `POST /reprocessar` cria nova tentativa, se implementado).
  6. `Idempotency-Key` repetida em `confirmar` retorna o mesmo resultado sem nova promoção.
  7. `GET /importacoes` lista a importação concluída; `GET /importacoes/{id}/alertas` permanece disponível para auditoria.

#### TE-25 — Cancelamento, reimportação e proteção de dados importados
- **Regras / pendências:** `RN-CT-03`, `RN-CT-04`; `PD-030`. **Camada:** API + importação + domínio.
- **Dados:** importação `AGUARDANDO_CONFIRMACAO`; importação `CONCLUIDA`; importação `FALHOU`; registros de domínio com `origemImportacaoId`.
- **Asserções:**
  1. `POST /{id}/cancelar` em `AGUARDANDO_CONFIRMACAO` → `status = "CANCELADA"`; nenhuma linha de domínio; `confirmar` depois → `409 TRANSICAO_STATUS_INVALIDA`.
  2. `cancelar` em `CONCLUIDA` → `409 TRANSICAO_STATUS_INVALIDA` (não desfaz importação confirmada no MVP).
  3. Novo upload com mesmo hash: conforme `PD-030`, `409 IMPORTACAO_HASH_DUPLICADO` informando a importação existente; após decisão por permitir reimportação, o comportamento documentado é atualizado nos testes.
  4. `DELETE /simulados/{id}`, `/registros-aula/{id}`, `/controle-horas/semanas/{id}` etc. em registros importados → `409 REGRA_NEGOCIO_VIOLADA` (histórico preservado); registros criados manualmente podem ser excluídos conforme regra de cada recurso.
  5. `POST /importacoes/excel` com arquivo que não contém as 11 abas esperadas → `422 ARQUIVO_CORROMPIDO`/`VALIDACAO_INVALIDA` com `errors` apontando as abas ausentes (proposto); nenhum dado parcial é promovido.
  6. Logs/alertas não contêm o conteúdo binário do arquivo nem dados sensíveis; uploads temporários são removidos após o processamento.

### 3.8 Materiais, Análise de Matérias e Aulas — `M08`, `M09`

#### TE-26 — Material de estudo: campos livres, texto composto e inativação
- **Regras / pendências:** `RN-ME-01`; `PD-020`, `PD-027`. **Camada:** importação + API (`/materiais-estudo`).
- **Dados:** registro único da aba 6 (`A2:C2`).
- **Asserções:**
  1. Importação: 1 material com `disciplinaTexto = "Português\nVariados: Domínio Da Estrutura Diafórica"` (quebra de linha preservada), `tipo = "PDF"`, `titulo = "Aula 1 – Compreensão e Interpretação de Textos Gêneros"`, `autorProfessor = null`, `editora = null`, `ano = null`; `disciplinaId = null` (não resolver por interpretação enquanto `PD-020`/`PD-027` abertas).
  2. `POST` válido sem `autorProfessor`/`editora`/`ano` → `201`; `tipo` e `titulo` vazios → `422 VALIDACAO_INVALIDA`; `ano = 1800` ou `ano = anoAtual + 2` → `422`.
  3. `DELETE` → `204` e `ativo = false` (inativação lógica); `GET` padrão não lista inativos; `GET ?ativo=false` lista; `PUT` pode reativar (`ativo = true`).
  4. `GET ?q=` busca em título, disciplina, autor, editora e tipo (case-insensitive, sem alterar os campos) — ex.: `q=compreensão` encontra o registro.
  5. `GET /{id}` retorna `avisos[]` com `PD-020` (`INFO`); nenhuma normalização silenciosa do texto composto.

#### TE-27 — Análise de matérias: 3 registros, espaços e status livre
- **Regras / pendências:** `RN-AM-01`; `PD-020`. **Camada:** importação + API (`/analises-materias`).
- **Dados:** `A2:A4` da aba 7; `B2:B4 = "Contabilidade "`; `E2:E4 = "concluido"`.
- **Asserções:**
  1. Importação: 3 registros com `temaPdf` exatamente `00 Objeto, Objetivo e Finalidade da Contabilidade`, `01 Componentes_Patrimoniais`, `02 Contas Patrimoniais Teoria das Contas_e_Plano_de_Contas`; `disciplinaTexto = "Contabilidade "` (espaço final preservado, comparado byte a byte); `statusTexto = "concluido"` (sem acento); datas e observações `null`.
  2. `GET /analises-materias` retorna 3 itens; filtro `status=concluido` encontra os 3; `q=Patrimoniais` encontra o segundo; filtro `status=concluído` (com acento) não encontra — não há normalização silenciosa.
  3. `POST` com `dataInicio > dataTermino` → `422 VALIDACAO_INVALIDA`; `temaPdf` vazio → `422`.
  4. `DELETE /analises-materias/{id}` → `405 METODO_NAO_PERMITIDO` (não há `DELETE` no MVP); `PUT` atualiza campos e preserva o texto original quando não enviado.
  5. `GET /{id}` retorna `avisos` vazios; `PD-020` aparece apenas como aviso de escopo/importação, não altera o registro.

#### TE-28 — Registro de aula: 84 dias, concluído, repo e totais
- **Regras / pendências:** `RN-AA-01`..`RN-AA-03`, `RN-AA-05`, `RN-AA-06`; `PD-024`. **Camada:** importação + domínio + API (`/registros-aula`).
- **Dados:** linhas 5–88 da aba 10 (G-08).
- **Asserções de importação:**
  1. 84 registros, datas de `2024-02-04` a `2024-04-27` (sem intervalos); `diaOriginal` = coluna `C` (1..54, 56..85); `totalAulaSegundos = 36000` (10h) em 84/84.
  2. `concluido = videoaulaSegundos >= totalAulaSegundos` (`B = sim ⇔ A >= 10` em 84/84): 12 `true`, 72 `false`; `B` original não é fonte de verdade se divergir — divergência geraria alerta.
  3. `repoAulaSegundos`: preenchido em 48 registros (linhas 5–52) como `(A − D)` em horas → segundos (ex.: linha 5: `6h − 10h = −4h = −14400 s`; linha 8: `10h − 10h = 0`; linha 52: `3h − 10h = −7h = −25200 s`); **`null` nas linhas 53–88** (H vazio), preservando a ausência histórica (`PD-024`).
  4. Somas: `Σ videoaula = 1.278.000 s` (355h); `Σ questoes = 418`; `Σ pontosLiquidos = 99`; `Σ repoAula = −882.000 s` (−245h, apenas linhas 5–52).
  5. Linha 8: `data = 2024-02-07`, `diaOriginal = 4`, `videoaulaSegundos = 36000`, `concluido = true`, `questoes = 20`, `pontosLiquidos = 14`, `repoAulaSegundos = 0`, `horasLiquidasSegundos = null`, `horasEstudadasSegundos = null`.
  6. Colunas `I/J` vazias → `horasLiquidasSegundos = null`, `horasEstudadasSegundos = null` em todos; `J86 = ' '` é célula de espaço e não gera registro.
- **Asserções de API/domínio:**
  7. `POST` com `data` já existente → `409 CONFLITO_UNICIDADE`; `data` inválida → `400`; `videoaulaSegundos` negativo ou > 86400 → `422`; `totalAulaSegundos = 0` → `422`.
  8. `POST` novo com `videoaulaSegundos = 3600` e `totalAulaSegundos = 36000` → `concluido = false`, `repoAulaSegundos = −32400`; sem `totalAulaSegundos` → usa `36000`.
  9. `DELETE` em registro importado → `409 REGRA_NEGOCIO_VIOLADA`.
  10. `GET /registros-aula?de=2024-02-04&ate=2024-02-10` retorna 7 registros; ordenação padrão por `data`.

#### TE-29 — Pontos líquidos e questões: regra de zero × valor manual
- **Regras / pendências:** `RN-AA-04`; `PD-023`. **Camada:** domínio + importação + API.
- **Dados:** todos os 34 registros com F/G (linhas 5–38); linha 5 (`questões 0 → pontos 0`); linha 8 (`20 → 14`); linha 20 (`20 → −4`); linha 24 (`22 → −6`); linha 27 (`40 → 14`); linha 28 (`58 → 0`).
- **Asserções:**
  1. `questoes = 0` → `pontosLiquidos = 0` (16 registros com `F=0, G=0` conferem).
  2. `questoes > 0` → `pontosLiquidos` é o valor manual importado (18 registros), sem fórmula; exemplos contraditórios comprovam a ausência de regra: `(A=10, F=20) → G=14` (linha 8) e `(A=10, F=20) → G=−4` (linha 20); `F=58 → G=0` (linha 28).
  3. A resposta inclui aviso `PD-023` quando `questoes > 0`; `POST/PUT` com `questoes = 0` e `pontosLiquidos` diferente de `0` → `422 VALIDACAO_INVALIDA`; com `questoes > 0`, aceita qualquer `pontosLiquidos` numérico (inclusive negativo) e registra o aviso.
  4. `questoes = null` (linhas 57–88) → `pontosLiquidos = null`, sem aviso de fórmula; `questoes` negativo → `422`.
  5. `Σ pontosLiquidos = 99` (soma apenas dos valores preenchidos; `null` não soma).
  6. Mudar `questoes` de `>0` para `0` em `PUT` recalcula `pontosLiquidos = 0`; de `0` para `>0` exige `pontosLiquidos` manual (ou `null`), sem inventar fórmula.

#### TE-30 — Descontinuidade do dia 55, chave temporal e registros incompletos
- **Regras / pendências:** `RN-AA-02`, `RN-AA-03`, `RN-AA-06`; `PD-024`. **Camada:** importação + domínio + API.
- **Dados:** linhas 57–59 e 86–88 da aba 10.
- **Asserções:**
  1. Linha 58: `diaOriginal = 54`, `data = 2024-03-28`; linha 59: `diaOriginal = 56`, `data = 2024-03-29`; **não existe** registro com `diaOriginal = 55` e nenhum registro sintético é criado.
  2. A chave temporal é `data`; `diaOriginal` é apenas informativo e não precisa ser sequencial nem único (`RN-AA-06`). `POST` com `diaOriginal = 55` é aceito (se a data for inédita), sem exigir o dia 54/56.
  3. Linha 59 (`A=1`, `D=10`): `concluido = false`; `repoAulaSegundos = null` no importado (H vazio); em `PUT`/novo cálculo, `repoAulaSegundos = 3600 − 36000 = −32400`; `questoes = null`, `pontosLiquidos = null`.
  4. Linhas 57–88 não têm `questoes`/`pontosLiquidos`/`repoAula` (exceto as 48 primeiras para repo): importação preserva `null` e não gera alerta de erro; `linha 86` (`J = ' '`) não vira `horasEstudadas = 0`.
  5. Totais de repo continuam `−882.000 s` (não incluem os `null`); totais de videoaula incluem os 84 registros (`1.278.000 s`).
  6. `GET /registros-aula?ordenarPor=diaOriginal` ordena 1..54, 56..85; não há salto tratado como erro.

### 3.9 Checklist de Revisão de Simulados — `M06` / `UC-14`

#### TE-31 — 10 blocos, 107 itens, 43 status, 13 grafias e observação
- **Regras / pendências:** `RN-AS-01`, `RN-AS-02`, `RN-AS-03`; `PD-025`, `PD-026`. **Camada:** importação + domínio + API (`/checklists-revisao-simulado`).
- **Dados:** aba 11 (G-09).
- **Asserções de importação:**
  1. 1 checklist, 10 blocos, **107 itens**, **43 com `statusTexto`** preenchido.
  2. Contagem por bloco (itens/status): Informática 19/11; Estatística 15/4; Contabilidade 14/4; RLM 9/7; Português 16/11; Redação Oficial 4/3; Administrativo 8/0; `Noções de Direto Constitucional` 9/0 (grafia original preservada); Penal e Processual Penal 8/3; Leis Especiais 5/0.
  3. `contagemPorStatus` exato, case-sensitive: `Ok` 15; `Revisar` 6; `ESTUDAR**` 5; `OK` 4; `ok` 2; `Estudar` 2; `Terminar` 2; `Revisar > 100` 2; `Revisar > 50` 1; `Estudar**` 1; `estudar hj` 1; `Estudar 10x mais` 1; `CPC 16` 1 → 43.
  4. `CPC 16` é `statusTexto` do tópico `Comitê de Pronunciamentos Contábeis (CPC 00 ok, 01, 04, 12, 16, 26 ok, 27, 46, 48)` (linha 5 da planilha, `F5`), preservado literalmente e **não** contado como concluído; `Ok`/`OK`/`ok` permanecem chaves distintas.
  5. `observacao = "OBS: 20 Questões de cada assunto"` (célula `G23`); nenhum cálculo de questões/metas é derivado dela (`PD-026`).
  6. Itens sem status têm `statusTexto = null`; `ordem` reflete a posição no bloco/disciplina (1..n).
- **Asserções de API/domínio:**
  7. `PUT /checklists-revisao-simulado/itens/{id}` altera `statusTexto` (texto livre, ≤ 100) e `observacao`; `null` limpa; a resposta do checklist reflete nova contagem; `statusTexto` vazio → `422` ou tratado como `null` (contrato: `null` para limpar).
  8. `GET /{id}?status=Ok` retorna 15 itens; `?status=ok` retorna 2; `?status=OK` retorna 4 (filtro exato, case-sensitive).
  9. `POST /{id}/itens` exige `disciplinaTexto` e `topicoTexto`; `ordem` duplicada na disciplina → `409`/`422`; `DELETE /itens/{id}` → `204`.
  10. `avisos` do checklist contém `PD-025` (`ATENCAO`) e `PD-026` (`INFO`); a UI não agrupa automaticamente as grafias.

### 3.10 Dashboard e transversais — `M10` / `UC-15`

#### TE-32 — Dashboard consolidado, transparência e contrato
- **Regras / pendências:** regras dos módulos de origem; `RN-CT-01`..`RN-CT-04`; `PD-006`, `PD-007`, `PD-012`, `PD-016`, `PD-017`, `PD-018`, `PD-021`, `PD-023`, `PD-024`. **Camada:** API (`GET /dashboard/resumo`) + frontend (Playwright) + contrato.
- **Dados:** banco com a carga inicial completa (G-01..G-10); banco vazio (após migrações).
- **Asserções com dados:**
  1. Resposta `200` com as 7 seções (`simulados`, `plano`, `horas`, `gerenciamento`, `pdfs`, `raioX`, `aulas`), cada uma com `disponivel = true`, `fonte` (texto citando aba/coluna), `dataReferencia` (`horas = "2025-07-27"`, `pdfs = "2025-07-23"`, `aulas = "2024-04-27"`, demais `null`) e `avisos[]`; `geradoEm` em UTC.
  2. `simulados`: `total = 17`; `ultimo` = 17º simulado (`ordem 17`, `rendimentoTotal = 0,541667`, `nivelTotal = "2"`); `serie` com 17 itens ordenados.
  3. `plano`: `metaSemanalSegundos = 151200`, `cargaGradeSegundos = 241200`, `divergenciaMetaCarga = true`; avisos `PD-006` (`BLOQUEANTE`) e `PD-007`.
  4. `horas`: `totalGeralSegundos = 5880420`, `totalSemanas = 67`, `mediaSemanalSegundos = 87767.46`, `semanasAbaixo90 = 52`, `semanasAcima100 = 13`, `percentualUltimaSemana = 0,904762`; aviso `PD-016`.
  5. `gerenciamento`: `totalDisciplinas = 10`, `totalTopicos = 77`, `topicosComDesempenho = 0`; `porDisciplina` com 10 itens e `rendimento = null`; aviso `PD-012`.
  6. `pdfs`: `totalPdfs = 147`, `lidos = 45`, `pendentesImportados = 91`, `pendentesReais = 102`, `progressoMedio = 0,430605`, `totalQueFaltam = 0,569395`; avisos `PD-017` (`BLOQUEANTE` no cartão) e `PD-018`.
  7. `raioX`: `totalQuestoes = 6350`; `distribuicao` com 10 disciplinas (somas de G-07); aviso `PD-021`.
  8. `aulas`: `totalRegistros = 84`, `concluidos = 12`, `totalVideoaulaSegundos = 1278000`, `totalQuestoes = 418`, `totalPontosLiquidos = 99`, `totalRepoAulaSegundos = −882000`; avisos `PD-023`, `PD-024`.
- **Asserções sem dados:** banco vazio → cada seção com `disponivel = false`, listas vazias/valores nulos, sem `500`; a UI exibe estado vazio orientativo e não inventa zeros que pareçam dados reais.
- **Transversais:**
  9. **Contrato:** todas as respostas dos endpoints de §3 de `CONTRATOS-API.md` validadas contra o schema; erros seguem `ProblemDetails` com `code`/`traceId`; `avisos[]` presentes onde documentado.
  10. **Frontend/E2E (Playwright):** importar o arquivo original → confirmar → dashboard mostra os valores acima; cada cartão exibe `fonte` e aviso de pendência; navegação por teclado e contraste mínimo AA nos cartões; layout responsivo (375 px, 768 px, 1280 px) sem overflow horizontal.
  11. **Performance:** `GET /dashboard/resumo` executa um número fixo de consultas agregadas (sem N+1) e responde em < 2 s com a carga inicial; `AsNoTracking` nas leituras.
  12. **Segurança/transversal:** respostas não vazam SQL/stack trace; cabeçalhos de segurança e CORS restrito; quando `PD-028` ativar autenticação, todos os endpoints exigem `401` e isolam dados por usuário — teste futuro marcado como `skip`/condicional documentado.

---
## 4. Casos de borda, validações e mensagens de erro

A tabela consolida as decisões de borda que **precisam** aparecer na suíte (como teste de domínio, importação ou API, conforme indicado). Regras propostas (não evidenciadas no Excel) estão marcadas com “proposto” e podem mudar na Fase 0 sem quebrar a equivalência numérica.

| Área | Entrada / situação | Resultado esperado | Tipo | Teste |
|---|---|---|---|---|
| Simulados | `total = 0` no resultado ou no simulado | `rendimento = null`, `nivel = null`, sem `#DIV/0!` | Confirmado (Excel `#DIV/0!` → ausência de dado) | TE-01, TE-03 |
| Simulados | `certas + erradas > total` | `422 VALIDACAO_INVALIDA`/`REGRA_NEGOCIO_VIOLADA`; importação preserva e alerta | Proposto | TE-02 |
| Simulados | `rendimento = 0,50` exato | `nivel = "2"` | Confirmado | TE-03 |
| Simulados | `rendimento = 0,80` exato | `nivel = "3"` | Confirmado | TE-03 |
| Simulados | `H11` com `rendimento ∈ [0,50; 0,51)` | `nivel = "1"` somente no resultado histórico (limite 0,51) | Confirmado (exceção) | TE-03 |
| Simulados | mais de 20 resultados | `422 LIMITE_RESULTADOS_EXCEDIDO` | Proposto | API (TE-01) |
| Simulados | disciplina repetida no simulado | `422 DISCIPLINA_DUPLICADA` | Proposto | TE-01 |
| Simulados | bloco-modelo 18–27 com `#DIV/0!` | Ignorado na importação, com alerta | Confirmado | TE-04 |
| Simulados | gráfico de simulado sem resultados | `itens: []`, HTTP 200 | Proposto | TE-05 |
| Plano | `horaFim <= horaInicio` | `422 BLOCO_HORARIO_INVALIDO` | Proposto | TE-06 |
| Plano | blocos sobrepostos no mesmo dia | `422 BLOCO_HORARIO_INVALIDO` | Proposto | TE-06 |
| Plano | `metaSemanal != cargaGrade` | Permitido; `divergenciaMetaCarga = true` + aviso `PD-006` | Confirmado (dados); exposição proposta | TE-06 |
| Plano | `diaSemana` fora de 1..7 ou dia repetido em `metasDiarias` | `422 VALIDACAO_INVALIDA` | Proposto | TE-06 |
| Plano | segundo plano publicado | Desativa o anterior na mesma transação | Proposto | TE-06 |
| Estratégia | duas estratégias com o mesmo `ordemGlobal` | `409 CONFLITO_UNICIDADE` | Proposto | TE-07 |
| Estratégia | ativar estratégia já ativa | Idempotente (`200`) ou `409` conforme contrato — **contrato:** `200` se for a mesma, sem efeito | Proposto | TE-07 |
| Gerenciamento | `total = 0` no tópico | `rendimento = null` | Confirmado | TE-09 |
| Gerenciamento | `brancas` enviada separadamente | Persistida como entrada; não derivada | Confirmado | TE-09 |
| Gerenciamento | `certas + erradas + brancas > total` | `422 VALIDACAO_INVALIDA` | Proposto | TE-09 |
| Gerenciamento | revisão 0 ou 6 | `422 REVISAO_FORA_DO_INTERVALO` | Proposto (faixa 1..5 confirmada) | TE-10 |
| Gerenciamento | `data` em revisão | `422 OPERACAO_NAO_SUPORTADA_PENDENTE` (`PD-014`) | Pendente | TE-10 |
| Horas | semana com 7 dias incompletos | `422 VALIDACAO_INVALIDA` | Proposto | TE-11 |
| Horas | `metaSegundos = 0` | `percentual = null`, `alertaMeta = false` | Proposto | TE-11 |
| Horas | `percentual = 0,90` exato | `alertaMeta = false` | Confirmado (CF `< 90%`) | TE-12 |
| Horas | `percentual > 1` | Permitido (máx. histórico `1,23015873`) | Confirmado | TE-12, TE-14 |
| Horas | `duracaoSegundos > 86400` | `422` (proposto) | Proposto | TE-11 |
| Horas | `ano + rotuloPeriodo` duplicado | `409 CONFLITO_UNICIDADE` | Proposto | TE-13 |
| Horas | rótulo inválido importado | `dataInicio/dataFim = null`; `rotuloPeriodo` original | Confirmado (`PD-016`) | TE-13 |
| Horas | linha 45 → 46 sem 31 semanas | Nenhuma semana criada; alerta `PD-016` | Confirmado | TE-13 |
| PDFs | `totalPdfs = 0` | `progresso = null`; sem erro | Confirmado (`CA-M08-03`) | TE-15 |
| PDFs | `lidos > totalPdfs` | `422 VALIDACAO_INVALIDA` | Proposto | TE-15 |
| PDFs | `D13 = 0` com `B−C = 11` | `pendentesImportado = 0`, `pendentes = 11` | Confirmado (`PD-018`) | TE-16 |
| PDFs | KPI com 12 itens | `1 − média simples` = `0,569395` | Confirmado (`PD-017`) | TE-17 |
| Raio X | `quantidade = null` (LP linha 74) | `percentual = 0.13` importado, `acumulado = null` | Confirmado (`PD-021`) | TE-20 |
| Raio X | item sem quantidade em snapshot dinâmico | Percentual/acumulado calculados só com itens que têm quantidade | Confirmado (`RN-RX-03`) | TE-19 |
| Raio X | meio exato no arredondamento | `ROUND_HALF_UP` para cima (`0,125 → 0,13`) | Confirmado (173/173) | TE-19 |
| Raio X | escrita de item em snapshot importado | `422 OPERACAO_NAO_SUPORTADA_PENDENTE` (`PD-022`) | Pendente | TE-20 |
| Raio X | `E61 = 'Data mining 30/05'` | `revisaoTexto` literal; `revisaoData = null` | Confirmado | TE-21 |
| Importação | arquivo `.xlsx` com macro | `422 ARQUIVO_COM_MACRO` | Proposto/contrato | TE-22 |
| Importação | hash já importado | `409 IMPORTACAO_HASH_DUPLICADO` (política `PD-030`) | Pendente | TE-22, TE-25 |
| Importação | falha no meio da promoção | Rollback total; status `FALHOU` | Proposto/contrato | TE-24 |
| Importação | `confirmar` duas vezes | `409 TRANSICAO_STATUS_INVALIDA`; sem duplicação | Proposto | TE-24 |
| Importação | `Idempotency-Key` repetida | Mesma resposta; sem novo job/promoção | Proposto | TE-22, TE-24 |
| Importação | registro importado excluído | `409 REGRA_NEGOCIO_VIOLADA` | Proposto | TE-25 |
| Materiais | `disciplinaTexto` com `\n` | Preservado integralmente | Confirmado | TE-26 |
| Análise | `'Contabilidade '` e `'concluido'` | Preservados (espaço final e falta de acento) | Confirmado | TE-27 |
| Análise | `DELETE` | `405 METODO_NAO_PERMITIDO` (sem exclusão no MVP) | Proposto | TE-27 |
| Aulas | `data` duplicada | `409 CONFLITO_UNICIDADE` | Proposto (chave temporal adotada) | TE-28 |
| Aulas | `questoes = 0` e `pontosLiquidos ≠ 0` | `422 VALIDACAO_INVALIDA` | Confirmado (16/16 linhas = 0) | TE-29 |
| Aulas | `questoes > 0` e `pontosLiquidos` manual | Aceito (inclusive negativo) + aviso `PD-023` | Confirmado (18 linhas) | TE-29 |
| Aulas | dia 55 ausente | Nenhum registro sintético; `data` é a chave | Confirmado (`PD-024`) | TE-30 |
| Aulas | `repo` em linha 53–88 | `null` importado; calculado em novo registro/`PUT` | Confirmado (`PD-024`) | TE-28, TE-30 |
| Checklist | `statusTexto = "CPC 16"` | Preservado; não conta como concluído | Confirmado | TE-31 |
| Checklist | `Ok`/`OK`/`ok` | Chaves distintas; filtro exato | Confirmado | TE-31 |
| Checklist | status com espaços/case alterado | Persistido como enviado (texto livre até `PD-025`) | Confirmado | TE-31 |
| Transversal | banco sem dados | Dashboard `disponivel = false`; listas vazias; sem 500 | Proposto | TE-32 |
| Transversal | `If-Match` divergente | `409 CONFLITO_CONCORRENCIA` | Proposto (concorrência otimista) | API (TE-32) |
| Transversal | erro inesperado | `500 ERRO_INTERNO` sem stack trace, com `traceId` | Contrato | TE-32 |

**Mensagens:** todas as mensagens de `ProblemDetails` são em português, com `title` curto, `detail` explicativo, `code` estável em `MAIUSCULA_SNAKE` e `errors` por campo em `camelCase`. Nenhum teste deve depender do texto exato de `detail` (instável), apenas de `status`, `code`, campos de `errors` e presença de `traceId`; mensagens de UI são verificadas por chave de tradução/itens de aceite, não por string frágil.

---

## 5. Estratégia de automação, massa de testes e CI

### 5.1 Pirâmide e volumes-alvo

| Nível | Ferramenta | Volume previsto | Tempo-alvo | Observações |
|---|---|---|---|---|
| Unidade de domínio | xUnit (+ FluentAssertions) | ~250–350 testes cobrindo os 32 TE e todas as RNs | < 10 s | Sem banco, sem rede; relógio e IDs injetados |
| Unidade de aplicação | xUnit + fakes/NSubstitute | ~80–120 | < 15 s | Validadores, casos de uso, cálculo de DTOs |
| Importação | xUnit + leitor `.xlsx` em .NET (biblioteca a decidir na Fase 1) + PostgreSQL real | ~40–60 | < 2 min | Lê cópia somente leitura do xlsx; nunca altera o original |
| Integração/API | `WebApplicationFactory` + Testcontainers PostgreSQL | ~90–130 | < 4 min | Cada TE com contraparte de API quando aplicável |
| Contrato | Validação OpenAPI + snapshots | ~15–25 | < 30 s | Quebra de contrato falha o build |
| Frontend unidade/componente | Angular TestBed + runner suportado | ~60–100 | < 2 min | Formatação, estados, formulários reativos, acessibilidade básica |
| E2E | Playwright | 8–12 fluxos críticos | < 5 min | Importação → dashboard; CRUD de cada módulo; responsividade |
| Verificação de baseline | Script dedicado (fora da suíte) | 1 execução por CI | < 30 s | Confere hash e golden contra o `.xlsx` (não modifica o arquivo) |

> A ferramenta de leitura de `.xlsx` no backend (ex.: ClosedXML, EPPlus, DocumentFormat.OpenXml) **não foi decidida** nesta etapa documental; a escolha deve considerar licença e suporte a `data_only`/fórmulas e será registrada como ADR na Fase 1. A suíte de equivalência só depende do **cache** das células, não da biblioteca.

### 5.2 Fixtures e builders

- `fixtures/golden/G-01-identidade.json` .. `G-10-contagens.json`: valores desta seção 2, gerados por script a partir do `.xlsx` e versionados; o teste de CI compara o hash do arquivo e a integridade dos JSON.
- `fixtures/xlsx/`: cópia somente leitura do original (ou caminho relativo ao repositório de docs, sem escrita) + arquivos sintéticos inválidos (macro, corrompido, grande, CSV renomeado, sem abas).
- **Builders de domínio:** `SimuladoBuilder`, `PlanoBuilder`, `SemanaHorasBuilder`, `ProgressoPdfBuilder`, `RaioXBuilder`, `RegistroAulaBuilder`, `ChecklistBuilder`, `EstrategiaBuilder`; valores padrão válidos, métodos fluentes para cenários; nunca mascaram invariantes (violações exigem chamada explícita `ConstruirInvalido` para testar erros).
- **Casos sintéticos puros** (sem banco) para toda fórmula: parâmetros de entrada e saída esperada em `[Theory]`/`MemberData` com os números de G-02..G-09.
- **Relógio:** `IRelogio` fixo em `2026-12-21T18:30:00Z` (data de referência da documentação) para snapshots determinísticos; datas de negócio vêm das fixtures.
- **IDs:** nos testes de API, IDs são gerados e capturados dinamicamente; nos testes de domínio, `Guid` fixos; exemplos de documentação não são usados como IDs obrigatórios.

### 5.3 Ordem de execução no CI (proposta)

1. **Restaurar/build** (`dotnet build -warnaserror`, `npm ci`, `ng build`).
2. **Verificação do baseline:** hash SHA-256 do `.xlsx` igual a `9B04EFADB6C4049B21CAD2C91B28BAAF13430CE34B1D14127500B6D83598FDCD`; script de conferência dos golden values; falha imediata se o arquivo original tiver sido alterado.
3. **Testes de domínio + aplicação** (paralelos, sem banco).
4. **Subir PostgreSQL de teste** (container com versão estável escolhida, ≥16) e rodar **migrações**; testes de importação e integração/API em coleções isoladas (um banco por execução, limpeza por teste ou transação).
5. **Testes de contrato** contra o OpenAPI gerado; comparar `openapi.json` versionado.
6. **Frontend:** lint + testes unitários/componente + build de produção; tamanho do bundle e verificação de PWA básica (manifest/service worker) como smoke.
7. **E2E Playwright** contra API + banco semeados pela importação do arquivo original (fluxo completo) e contra banco vazio (estados vazios).
8. **Relatório de rastreabilidade:** script que cruza os IDs `TE-xx`/`RN-xx` deste documento com nomes de testes/atributos (`Trait("TE","TE-01")`) e falha se algum TE não tiver teste correspondente ou se um teste referenciar TE inexistente.

### 5.4 Critérios de qualidade propostos

- **Cobertura de domínio:** ≥ 90% de linhas e ≥ 85% de branches no projeto `Domain`; 100% das fórmulas confirmadas (`AF-02/03/05`, `GE-02/03`, `CH-03/04`, `RP-01/02/03`, `RX-02/03`, `AA-02/03/04`) com ao menos um teste de fronteira e um caso real.
- **Mutação (opcional, Fase 5+):** testes de mutação no domínio com meta de 80% de mutantes mortos nos cálculos de nível, alerta de 90%, KPI de PDFs e percentual do Raio X.
- **Flaky tests:** qualquer teste instável por 3 execuções é corrigido ou removido com justificativa; proibido `sleep` fixo em E2E (usar espera por estado visível).
- **Sem “golden update automático”:** atualização de golden exige PR separado com justificativa e aprovação; se o `.xlsx` for substituído por decisão do usuário, todos os golden e o hash são revisados na Fase 0.
- **Dados sensíveis:** nenhum dado pessoal real é necessário; o arquivo é de estudo e os testes usam o próprio arquivo como fixture Read-only.

---

## 6. Rastreabilidade regra → teste → caso de uso

| Regra | Cenários `TE` | Caso(s) de uso | Observação / pendência |
|---|---|---|---|
### TE-33 — Cadastro, OTP e reenvio de verificação (`M00` / `UC-17`)

- **Regras / pendências:** `PD-028` (isolamento multiusuário); **camadas:** domínio + API (`POST /api/v1/auth/register`, `POST /api/v1/auth/verify-email`, `POST /api/v1/auth/resend-verification-code`).
- **Dados:** fluxo completo de cadastro local com `status = PENDENTE` e `email_confirmed = false`; geração de OTP de 6 dígitos com hash em `email_verification_codes`; validação de `tentativas < 5` e `expira_em` futuro; reenvio com cooldown 60 s (`429 RATE_LIMIT_EXCEEDED`).
- **Asserções:**
  1. `POST /api/v1/auth/register` retorna `201` com usuário `PENDENTE` e código OTP gerado; campos `nome`, `user_name`, `email`, `status`, `email_confirmed`, `created_at` persistidos.
  2. `POST /api/v1/auth/verify-email` com código vigente promove usuário para `ATIVO`; se `tentativas >= 5` → `409 CODIGO_OTP_TENTATIVAS_EXCEDIDAS`; se `expira_em < now()` → `409 CODIGO_OTP_EXPIRADO`; código já usado → `409 CODIGO_OTP_INVALIDO`.
  3. `POST /api/v1/auth/resend-verification-code` respeita cooldown de 60 s (`429 RATE_LIMIT_EXCEEDED` com `Retry-After`); invalida códigos anteriores não utilizados; gera novo OTP de 6 dígitos (15 min validez, 5 tentativas).
  4. Valida unicidade de `email` e `userName` (case-insensitive) → `409 EMAIL_JA_CADASTRADO` / `409 USERNAME_JA_UTILIZADO`.
- **Bordas:** cadastro de usuário já existente → `409 EMAIL_JA_CADASTRADO` ou `409 USERNAME_JA_UTILIZADO`; reenvio antes do cooldown → `429 RATE_LIMIT_EXCEEDED`; códigos expirados/inválidos tratados corretamente.

### TE-34 — Login local (`M00` / `UC-17`)

- **Regras / pendências:** `PD-028` (isolamento multiusuário); **camadas:** API (`POST /api/v1/auth/login`).
- **Dados:** login aceita `userName` ou `email` + senha; verificação de hash de senha; usuário inexistente ou senha incorreta → `401 CREDENCIAIS_INVALIDAS`; `status = BLOQUEADO` → `403 CONTA_BLOQUEADA`.
- **Asserções:**
  1. `POST /api/v1/auth/login` com credenciais corretas retorna `200` e tokens de acesso/refresh; login com e-mail não confirmado → `403 EMAIL_NOT_CONFIRMED` (frontend redireciona para OTP).
  2. `POST /api/v1/auth/login` com usuário bloqueado → `403 CONTA_BLOQUEADA`; login com credenciais inválidas → `401 CREDENCIAIS_INVALIDAS` (mensagem genérica, sem revelar qual campo).
  3. Tokens retornados contêm `accessToken` (JWT curto) e `refreshToken` (opaco, rotativo, persistido); senhas nunca aparecem em respostas ou logs.
- **Bordas:** login com e-mail não confirmado tratado pelo fluxo de OTP; refresh token revogado na rotação; conta bloqueada após várias falhas.

### TE-35 — Login social Google e Apple (`M00` / `UC-17`)

- **Regras / pendências:** `PD-028` (isolamento multiusuário); **camadas:** API (`POST /api/v1/auth/external/google`, `POST /api/v1/auth/external/apple`).
- **Dados:** login social com `idToken` (Google) ou `identityToken` (Apple); validação de audiência e assinatura; criação de usuário com `status = ATIVO` e `email_confirmed = true`; campos adicionais: `nome` (Apple).
- **Asserções:**
  1. `POST /api/v1/auth/external/google` com `idToken` válido retorna `200` com tokens de acesso/refresh; `email` preenchido a partir do token; usuário novo criado com `ATIVO` e `email_confirmed = true`.
  2. `POST /api/v1/auth/external/apple` com `identityToken` válido retorna `200` com tokens; campo `nome` opcional usado para preencher dados do usuário; usuário novo criado com `ATIVO` e `email_confirmed = true`.
  3. Login social promove diretamente para `ATIVO`; não requer fluxo de e-mail ou OTP no MVP.
- **Bordas:** tokens expirados/inválidos → `401 TOKEN_EXTERNO_INVALIDO`; usuário já cadastrado via link social tratado como vínculo de identidade (`409 EMAIL_JA_CADASTRADO` / `409 USERNAME_JA_UTILIZADO` quando conflitar).

### TE-36 — Refresh e logout (`M00` / `UC-17`)

- **Regras / pendências:** `PD-028` (isolamento multiusuário); **camadas:** API (`POST /api/v1/auth/refresh`, `POST /api/v1/auth/logout`).
- **Dados:** renovação de access token usando refresh token; validação de hash do refresh token; se token revogado (`substituido_por_id` preenchido) → `401 NAO_AUTENTICADO`; rotação de refresh token (novo refresh invalida o anterior).
- **Asserções:**
  1. `POST /api/v1/auth/refresh` com refresh token válido retorna novo par de tokens (`accessToken` + novo `refreshToken`); refresh token revogado ou expirado → `401 NAO_AUTENTICADO`.
  2. `POST /api/v1/auth/logout` com access token válido retorna `204` e invalida o par de tokens (refresh token marcado como revogado).
  3. Tentativa de usar refresh token já rotacionado → `401 NAO_AUTENTICADO`; reutilização de refresh token sem rotação → também `401 NAO_AUTENTICADO`.
- **Bordas:** logout sem access token → `401 NAO_AUTENTICADO`; refresh token com cooldown ou taxa limitada.

### TE-37 — Isolamento multi-tenant (`M00` / `UC-17`, transversal)

- **Regras / pendências:** `PD-028` (opção B+C decidida em 21/12/2026); **camadas:** domínio + API (todos os endpoints `/api/v1/*`).
- **Asserções:**
  1. Dados de outro usuário (outro `usuario_id`) são invisíveis: `GET` retorna `404 RECURSO_NAO_ENCONTRADO`, nunca `403`.
  2. Unicidades de negócio são por usuário: `(usuario_id, nome)`, `(usuario_id, sigla)`, `(usuario_id, alias)`, `(usuario_id, versao)`, `(usuario_id, data de aula)` são únicas.
  3. Importação de arquivo pertence apenas ao usuário autenticado; mesmo arquivo importado por outro usuário gera job distinto no tenant dele.
  4. Endpoints de negócio exigem `Authorization: Bearer <accessToken>`; `usuario_id` extraído da claim `sub` do token; Global Query Filter + RLS no PostgreSQL (`SET LOCAL app.usuario_id`).
- **Bordes:** requisição sem token → `401 NAO_AUTENTICADO`; requisição com token de outro usuário → `404 RECURSO_NAO_ENCONTRADO` (não `403`); validações de unicidade aplicam apenas no escopo do usuário autenticado.

### TE-38 — PWA: uso offline sem escrita (`M10` / `UC-15`)

- **Regras / pendências:** `PD-029` (opção A decidida em 21/12/2026); **camada:** frontend (service worker / shell).
- **Asserções:**
  1. Service worker cacheia shell/estáticos no momento da instalação PWA; navegação offline funciona para rotas previamente cacheadas.
  2. **Não há escrita/sincronização de dados no modo offline** — tentativas de escrita API em modo offline são rejeitadas (`401 NAO_AUTENTICADO` ou `503 SERVICO_INDISPONIVEL`).
  3. Dados não são perdidos ao fechar e reabrir o PWA — estado persiste através do IndexedDB do navegador ou do ciclo de vida do service worker.
  4. Atualização de conteúdo requer conexão ativa; serviço de verificação de atualização (`navigator.serviceWorker.ready`) bloqueia conteúdo novo offline.
- **Bordas:** PWA instalável via `manifest.json` e service worker; fallback para URL original quando service worker não disponível; modo offline limitado a leitura de dados já cacheados.

| `RN-AF-01` | TE-01, TE-04 | UC-07 | Estrutura de bloco e identidade (`PD-005`) |
| `RN-AF-02` | TE-02 | UC-07 | Em branco derivado (`PD-003`) |
| `RN-AF-03` | TE-01, TE-03 | UC-07 | Rendimento; `null` quando total = 0 |
| `RN-AF-04` | TE-03 | UC-07 | Níveis e exceção `H11` (`PD-001`, `PD-002`) |
| `RN-AF-05` | TE-01 | UC-07 | Totais ponderados |
| `RN-AF-06` | TE-04 | UC-01, UC-07 | Blocos-modelo ignorados |
| `RN-AF-07` | TE-05 | UC-07, UC-08 | Gráficos por simulado (`PD-004`) |
| `RN-PE-01` | TE-06 | UC-05 | Grade semanal |
| `RN-PE-02` | TE-06, TE-11 | UC-05, UC-06 | Metas diárias/semanal (`PD-006`, `PD-007`) |
| `RN-PE-03` | TE-06 | UC-05 | Carga da grade × meta (`PD-006`) |
| `RN-PE-04` | TE-06, TE-08 | UC-05, UC-02 | Ordem/siglas das disciplinas (`PD-027`) |
| `RN-PE-05` | TE-06, TE-07 | UC-05, UC-16 | Blocos de foco (`PD-009`) |
| `RN-PE-06` | TE-07 | UC-16 | Estratégia imagem 2 (`PD-008`) |
| `RN-PE-07` | TE-07 | UC-16 | Estratégia imagem 3 (`PD-008`) |
| `RN-PE-08` | TE-06, TE-07 | UC-05, UC-16 | Observações de revisão/alternância |
| `RN-PE-09` | TE-06, TE-07 | UC-05, UC-16 | Aba 8 e imagens (`PD-010`) |
| `RN-GE-01` | TE-08 | UC-02 | 21 blocos, 10 nomeados, 77 tópicos (`PD-015`) |
| `RN-GE-02` | TE-09 | UC-03 | Rendimento por tópico; `brancas` independente |
| `RN-GE-03` | TE-09 | UC-03 | Totais e rendimento ponderado |
| `RN-GE-04` | TE-10 | UC-04 | Revisões 1ª–5ª (`PD-014`) |
| `RN-GE-05` | TE-08 | UC-02 | Status livre (`PD-012`) |
| `RN-GE-06` | TE-09 | UC-03 | CF inválida; sem alerta automático (`PD-013`) |
| `RN-CH-01` | TE-11, TE-13 | UC-06 | Meta snapshot de 42h (`PD-006`) |
| `RN-CH-02` | TE-11, TE-13 | UC-06 | Metas diárias divergentes (`PD-007`) |
| `RN-CH-03` | TE-11, TE-13, TE-14 | UC-06, UC-15 | Somas, anos, total 1.633,45h |
| `RN-CH-04` | TE-12, TE-14 | UC-06, UC-15 | Percentual e alerta 90% |
| `RN-CH-05` | TE-13, TE-14 | UC-06 | 67 semanas, lacuna/rótulos (`PD-016`) |
| `RN-RP-01` | TE-15, TE-16 | UC-10 | Pendentes e `D13` (`PD-018`) |
| `RN-RP-02` | TE-15, TE-16 | UC-10 | Progresso por item; zero → `null` |
| `RN-RP-03` | TE-17 | UC-10 | KPI `1 − média` (`PD-017`) |
| `RN-ME-01` | TE-26 | UC-09 | Material texto livre (`PD-020`) |
| `RN-AM-01` | TE-27 | UC-11 | Análise por tema (`PD-020`) |
| `RN-RX-01` | TE-18 | UC-12 | Estrutura e totais do snapshot |
| `RN-RX-02` | TE-18, TE-19, TE-20 | UC-12 | Percentual por tópico (`PD-021`) |
| `RN-RX-03` | TE-19, TE-20 | UC-12 | Percentual acumulado por quantidades brutas |
| `RN-RX-04` | TE-20, TE-21 | UC-12 | Snapshot estático e revisões (`PD-022`) |
| `RN-AA-01` | TE-28 | UC-13 | Registro diário de aula |
| `RN-AA-02` | TE-28, TE-30 | UC-13 | `concluido = videoaula >= total` (inferida) |
| `RN-AA-03` | TE-28, TE-30 | UC-13 | `repo = videoaula − total` (inferida; nulo histórico após linha 52) |
| `RN-AA-04` | TE-29 | UC-13 | `questoes = 0 → 0`; manual quando `> 0` (`PD-023`) |
| `RN-AA-05` | TE-28 | UC-13 | Horas líquidas/estudadas sem cálculo (`PD-024`) |
| `RN-AA-06` | TE-28, TE-30 | UC-13 | Dia 55 ausente; `data` é a chave (`PD-024`) |
| `RN-AS-01` | TE-31 | UC-14 | Checklist por disciplina (10 blocos) |
| `RN-AS-02` | TE-31 | UC-14 | Status livre, 13 grafias (`PD-025`) |
| `RN-AS-03` | TE-31 | UC-14 | Observação `20 Questões` (`PD-026`) |
| `RN-CT-01` | TE-11, TE-13, TE-22, TE-24 | UC-01, UC-05, UC-06 | Única dependência entre abas |
| `RN-CT-02` | TE-08, TE-22, TE-23 | UC-01, UC-02 | Sem integridade referencial; aliases (`PD-027`) |
| `RN-CT-03` | TE-14, TE-24, TE-25 | UC-01, UC-15 | Unidades e formatos |
| `RN-CT-04` | TE-08, TE-22, TE-23, TE-25 | UC-01..UC-16 | Validações propostas explícitas (`PD-030`) |

**Cobertura:** 49/49 regras (`RN`) mapeadas para pelo menos um `TE`; 16/16 casos de uso (`UC-01`..`UC-16`) cobertos pela matriz `TE` (ver `CASOS-DE-USO.md` §4); todas as 30 pendências (`PD-001`..`PD-030`) têm comportamento testável — `PD-028` (autenticação) e `PD-029` (offline/PWA) são transversais e têm testes condicionais/arquiteturais descritos em TE-32 e no plano de E2E.

---

## 7. Governança do baseline, entrada e saída

### 7.1 Regra de ouro do arquivo original

- O `.xlsx` em `docs/` é **somente leitura**. Nenhum script, teste ou build escreve no arquivo, renomeia, move ou altera metadados.
- Antes e depois de qualquer execução que leia o arquivo, o hash SHA-256 deve ser `9B04EFADB6C4049B21CAD2C91B28BAAF13430CE34B1D14127500B6D83598FDCD` e o tamanho `467685` bytes.
- Se o usuário fornecer uma versão corrigida da planilha (decisão de `PD-030` ou correção de dados), ela entra como **nova versão** com novo hash, novos golden e registro em `PENDENCIAS-E-DUVIDAS.md` (histórico de decisões); a versão antiga não é sobrescrita.

### 7.2 Critérios de entrada da implementação dos testes (Fase 1+)

1. Decisões da Fase 0 registradas para os 12 `PD`s bloqueantes que afetam o contrato (especialmente `PD-006`, `PD-008`, `PD-017`, `PD-023`, `PD-030`).
2. Estrutura de solução (`src/`, `tests/`) e pipeline de CI definidos.
3. Golden `G-01`..`G-10` materializados e revisados.
4. Biblioteca de leitura `.xlsx` escolhida e registrada em ADR.

### 7.3 Critérios de saída (definição de pronto da equivalência)

- Todos os `TE-01`..`TE-38` implementados, verdes e rastreados por `Trait("TE", ...)`.
- Nenhum teste ignorado sem justificativa e link para `PD`; testes condicionais a `PD-028`/`PD-029` documentados.
- Suíte de importação cria exatamente as 1.785 linhas de domínio (G-10) e os totais globais conferem.
- `dotnet test`, testes de frontend, contrato e Playwright verdes no CI; build sem warnings.
- Relatório de rastreabilidade anexado ao PR de cada fase, demonstrando RN → TE → teste.
- Nenhuma alteração no hash do `.xlsx` original.

### 7.4 Quando um `PD` é decidido

1. Atualizar `PENDENCIAS-E-DUVIDAS.md` (status, decisão, data, impacto) e, se for o caso, `REGRAS-DE-NEGOCIO.md`/`CONTRATOS-API.md`.
2. Ajustar o golden correspondente (se a decisão mudar valores) em PR próprio.
3. Atualizar os testes `TE-xx` afetados e o aviso `PD-xxx` (remover ou reclassificar severidade).
4. Rodar a suíte completa e anexar evidência.

---

## 8. Riscos do plano de testes e mitigação

| Risco | Impacto | Mitigação |
|---|---|---|
| Cache do Excel mudar ao reabrir (`fullCalcOnLoad`) | Golden divergente sem mudança de regra | Baseline = cache extraído e documentado (`PD-030`); golden versionados; nunca reabrir/salvar o original |
| Erros do Excel (`#DIV/0!`, refs quebradas) virarem “regra” | Testes cristalizam defeitos | Testes de equivalência só para fórmulas confirmadas; defeitos testados como “não reproduzir” (TE-05, TE-09, TE-13) |
| Arredondamento de ponto flutuante | Falsos negativos em percentuais | `numeric`/`decimal` no domínio, half-up documentado, tolerâncias explícitas (§1.3) |
| Ambiguidade de metas/estratégias | Testes mudam após decisão | TE-06/TE-07/TE-11 testam o comportamento atual + avisos; decisões na Fase 0 atualizam golden e testes |
| Massa de teste acoplada a IDs/ordem de inserção | Testes frágeis | Builders determinísticos, asserções por chave natural/ordem de negócio, não por `id` gerado |
| Testcontainers indisponível no ambiente de CI | Integração lenta/bloqueada | PostgreSQL de serviço no CI como alternativa; scripts de migração idempotentes; testes de domínio continuam sem banco |
| Dados incompletos das abas 6–8 | Baixa cobertura de significado | TE-26/TE-27 testam preservação literal; TE-06/TE-07 confirmam ausência de dados da aba 8 (`PD-010`) |
| Escopo futuro de auth/offline (`PD-028`, `PD-029`) | Retrabalho em testes | Contrato já prevê `401/403`; TE-32 e E2E deixam ganchos documentados para ativar cenários quando decidido |
| Tempo de E2E | Pipeline lento | Poucos fluxos críticos, banco semeado uma vez, execução paralela por projeto; E2E completo em nightly se necessário |

---

## 9. Checklist de aceite deste plano

- [x] Estratégia de equivalência definida com base nos caches do `.xlsx` e tolerâncias explícitas.
- [x] Golden values `G-01`..`G-10` cobrindo as 11 abas e as contagens de importação.
- [x] 38 cenários `TE-01`..`TE-38` com regras, dados, asserções e bordas.
- [x] 49 regras `RN` rastreadas para `TE`; 16 casos de uso cobertos.
- [x] Comportamento de todas as 30 pendências testável ou explicitamente documentado (avisos, preservação de snapshot, operações bloqueadas).
- [x] Estratégia de automação em camadas (xUnit, Testcontainers, TestBed, Playwright), CI e governança do baseline.
- [x] Nenhum teste ou código implementado nesta etapa; nenhum arquivo do `.xlsx` alterado.
