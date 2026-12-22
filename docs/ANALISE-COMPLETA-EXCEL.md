# Análise Completa da Planilha Excel

**Arquivo fonte:** `docs/PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx`  
**Título interno:** `PLANEJAMENTO AULAS` (célula mesclada `A1:G3` da aba `FINAL`)  
**Data da análise:** 21/12/2026  
**Escopo:** engenharia reversa documental da planilha. Nenhuma implementação de backend, frontend, banco ou API foi realizada nesta etapa.

---

## 1. Integridade e método

| Item | Valor |
|---|---|
| Tamanho do arquivo | 467.685 bytes |
| SHA-256 | `9B04EFADB6C4049B21CAD2C91B28BAAF13430CE34B1D14127500B6D83598FDCD` |
| Última modificação do arquivo | 21/12/2026 15:47:54 |
| Macros VBA | Ausentes (`xl/vbaProject.bin` não existe) |
| Nomes definidos | Nenhum |
| Abas ocultas | Nenhuma |
| Linhas/colunas ocultas | Nenhuma |
| Filtros automáticos | Nenhum |
| Validações de dados | Somente na aba 5 (1 validação customizada, não bloqueante) |
| Tabelas estruturadas | Somente `Resumo_Missão` (`A1:G13`) na aba 5 |
| Gráficos | 27 gráficos de barras na aba 1 |
| Imagens embutidas | 3 na aba 2 e 2 na aba 8 (5 arquivos de mídia) |
| Recálculo ao abrir | `fullCalcOnLoad=true`, `calcId=124519` |
| Emissor | Metadados indicam exportador com locale `pt_BR`/`America/Los_Angeles`; sem relevância funcional aparente |

**Método:** leitura integral com Python 3.12 e `openpyxl`, em dois modos (`data_only=False` para fórmulas/estrutura e `data_only=True` para valores em cache), complementada por inspeção do XML bruto do pacote `.xlsx` (`workbook.xml`, `drawings`, `media`, `tables`, `charts`, validações e formatação condicional). Os scripts de extração ficaram fora do workspace, em diretório temporário.

**Limitações da inspeção:**

- Os valores de células com fórmula foram lidos do **cache** gravado pelo Excel. Como `fullCalcOnLoad=true`, uma reabertura no Excel pode recalcular tudo; o cache foi tratado como linha de base de equivalência, não como verdade imutável.
- O Excel não foi aberto para recalcular; a conferência foi feita por reimplementação das fórmulas em Python e comparação com o cache.
- As imagens embutidas foram analisadas pelo conteúdo visual extraído e pelas âncoras/descrições do desenho; não há OCR automatizado no pipeline.
- O arquivo `xl/metadata` é binário e não foi interpretado além do reconhecimento de locale/formatação.

---

## 2. Inventário das abas

| # | Aba | Dimensão usada | Células preenchidas | Fórmulas | Mesclas | Validação | Form. condicional | Tabelas | Gráficos | Imagens | Painel congelado | Aba |
|---|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---|---|
| 1 | `AFERIÇÃO DE RENDIMENTO` | `A1:AB862` | 3.454 | 1.762 | 81 | 0 | 0 | 0 | 27 | 0 | — | azul |
| 2 | `PLANO DE ESTUDO` | `A1:Z235` | 175 | 1 | 2 | 0 | 20 | 0 | 0 | 3 | `B1` | verde |
| 3 | `GERENCIAMENTO` | `A1:Z663` | 953 | 525 | 24 | 0 | 21 | 0 | 0 | 0 | — | amarela |
| 4 | `CONTROLE DE HORAS` | `A1:Z1000` | 1.313 | 550 | 0 | 0 | 1 | 0 | 0 | 0 | `A3` | roxa |
| 5 | `REVISÃO PDF PROJETO MISSÃO` | `A1:G13` | 76 | 24 | 0 | 1 | 0 | 1 | 0 | 0 | `A2` | padrão |
| 6 | `MATERIAL DE ESTUDO` | `A1:Z220` | 9 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | — | azul-escura |
| 7 | `ANÁLISE DE MATÉRIAS` | `A1:J1000` | 16 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | — | laranja |
| 8 | `PLANEJAMENTO DAS MATERIAS` | `A1:A1` | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 2 | — | roxa |
| 9 | `RAIO X PF` | `A1:E223` | 774 | 0 | 10 | 0 | 0 | 0 | 0 | 0 | — | vermelha |
| 10 | `FINAL` | `A1:L96` | 549 | 0 | 1 | 0 | 0 | 0 | 0 | 0 | — | cinza |
| 11 | `Revisão Simulados` | `A1:H50` | 161 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | — | dourada |

**Total de células com fórmula:** 2.862 (`1.762 + 1 + 525 + 550 + 24`).

### 2.1 Dependências entre abas

Há **uma única relação por fórmula entre abas**, com 4 referências, sempre de `CONTROLE DE HORAS` para `PLANO DE ESTUDO`:

| Célula de origem | Fórmula | Cache | Significado |
|---|---|---|---|
| `'CONTROLE DE HORAS'!B2` | `='PLANO DE ESTUDO'!B24` | `06:00:00` | Meta de segunda-feira |
| `'CONTROLE DE HORAS'!G2` | `='PLANO DE ESTUDO'!L24` | `06:00:00` | Meta de sábado |
| `'CONTROLE DE HORAS'!H2` | `='PLANO DE ESTUDO'!N24` | `06:00:00` | Meta de domingo |
| `'CONTROLE DE HORAS'!I2` | `='PLANO DE ESTUDO'!N25` | `1 day, 18:00:00` (42h) | Meta semanal |

As demais abas não possuem fórmulas cruzadas. Conceitualmente compartilham disciplinas, tópicos e histórico, mas a ligação é apenas textual e manual, sem integridade referencial.

---

## 3. Aba 1 — `AFERIÇÃO DE RENDIMENTO`

### 3.1 Estrutura

- 27 blocos verticais de simulado, cada um com:
  - linha de título (coluna A com número sequencial; coluna B com nome do simulado);
  - cabeçalho `MATÉRIAS | Nº DE QUESTÕES | CERTAS | ERRADAS | EM BRANCO | RENDIMENTO | NÍVEL` nas colunas B–H;
  - até 20 linhas de disciplinas nas colunas A–H;
  - linha `TOTAL` com fórmulas.
- Títulos nas linhas `1, 25, 49, 73, 97, 121, 145, 169, 193, 217, 241, 265, 289, 313, 337, 361, 386, 412, 439, 465, 490, 515, 540, 565, 590, 615, 640`.
- Linhas de total em `23, 47, 71, 95, 119, 143, 167, 191, 215, 239, 263, 287, 311, 335, 359, 383, 408, 434, 461, 487, 512, 537, 562, 587, 612, 637, 662`.
- Blocos 1–17 preenchidos; blocos 18–27 são modelos vazios (`NOME DA MATÉRIA OU SIMULADO`), com totais `0` e `#DIV/0!`.

### 3.2 Fórmulas (1.762 células)

| Fórmula | Quantidade | Onde | Comportamento |
|---|---:|---|---|
| `=SUM(Cn:Cm)` | 27 | totais | Soma das questões do bloco |
| `=SUM(Dn:Dm)` | 27 | totais | Soma das certas |
| `=SUM(En:Em)` | 27 | totais | Soma das erradas |
| `=Cn-Dn-En` | 547 | linha e total, exceto bloco 1 | Em branco = total − certas − erradas |
| `=Dn/Cn` | 567 | linha, total e modelos | Rendimento = certas ÷ total |
| `=IF(Gn>=80%,"3",IF(Gn<50%,"1","2"))` | 566 | linha, total e modelos | Nível |
| `=IF(G11>=80%,"3",IF(G11<51%,"1","2"))` | 1 | `H11` (bloco 1, Raciocínio Lógico) | Exceção: usa 51% no limite inferior |

Observações:

- No bloco 1, `F3:F17` são **constantes `0`**, não fórmulas. Os valores coincidem com `C-D-E` (todas as linhas têm `C = D + E`), mas a fórmula foi omitida.
- O total usa `F = C - D - E`, e não `SUM(F...)`. Como as linhas seguem a mesma identidade, o resultado coincide.
- `H11` usa 51%, mas `G11 = 5/12 = 41,67%`, portanto a exceção não altera o valor atual; ela só apareceria na faixa `50% ≤ G < 51%`.
- Células sem questões geram `#DIV/0!` em `G`/`H` (modelos e linhas vazias).
- O nível é texto (`"1"`, `"2"`, `"3"`), não número. Não há legenda na planilha.

### 3.3 Totais em cache dos 17 simulados preenchidos

| Bloco | Linha | Título | Questões | Certas | Erradas | Branco | Rendimento | Nível |
|---:|---:|---|---:|---:|---:|---:|---:|---|
| 1 | 23 | SIMULADO INICIAL | 120 | 63 | 57 | 0 | 52,50% | 2 |
| 2 | 47 | SIMULADO 2 | 120 | 56 | 46 | 18 | 46,67% | 1 |
| 3 | 71 | SIMULADO 3 | 120 | 88 | 32 | 0 | 73,33% | 2 |
| 4 | 95 | SIMULADO 4 | 120 | 96 | 22 | 2 | 80,00% | 3 |
| 5 | 119 | SIMULADO 5 | 120 | 106 | 11 | 3 | 88,33% | 3 |
| 6 | 143 | SIMULADO 6 | 120 | 61 | 40 | 19 | 50,83% | 2 |
| 7 | 167 | Simulado 7 | 120 | 65 | 46 | 9 | 54,17% | 2 |
| 8 | 191 | Simulado 8 | 120 | 73 | 47 | 0 | 60,83% | 2 |
| 9 | 215 | 2° Simulado Missão Papa Fox (v14) | 126 | 64 | 56 | 6 | 50,79% | 2 |
| 10 | 239 | 4° Simulado Missão Papa Fox (v14) | 120 | 74 | 44 | 2 | 61,67% | 2 |
| 11 | 263 | 6° Simulado Missão Papa Fox (v14) | 126 | 64 | 39 | 23 | 50,79% | 2 |
| 12 | 287 | 8° Simulado Missão Papa Fox (v14) | 126 | 68 | 52 | 6 | 53,97% | 2 |
| 13 | 311 | 10° Simulado Missão Papa Fox (v14) | 120 | 60 | 44 | 16 | 50,00% | 2 |
| 14 | 335 | 12° Simulado Missão Papa Fox (v14) | 126 | 57 | 51 | 18 | 45,24% | 1 |
| 15 | 359 | 14° Simulado Missão Papa Fox (v14) | 120 | 55 | 36 | 29 | 45,83% | 1 |
| 16 | 383 | 16° Simulado Missão Papa Fox (v14) | 120 | 71 | 41 | 8 | 59,17% | 2 |
| 17 | 408 | 17° Simulado Missão Papa Fox (v14) | 120 | 65 | 48 | 7 | 54,17% | 2 |

Os blocos 18–27 (linhas 412–662) têm `C/D/E/F = 0` e `G/H = #DIV/0!`.

**Distribuição das disciplinas:** blocos 1–7 com 15 linhas cada; bloco 8 com 16 linhas (inclui `ECA`); blocos 9–14 com 12 linhas cada; blocos 15–17 com 9 linhas cada — **220 linhas de resultado** nos 17 blocos preenchidos. Os nomes não são normalizados: `Lingua portuguesa`/`Língua Portuguesa`, `Estatítisca`/`Estatística`, `Raciocínio Logico ` (espaço final), `Leis dos Orgãos`, `Direto Administrativo`, `Raciocionio Logico`, entre outros.

### 3.4 Gráficos

- 27 gráficos de barras (`BarChart`), ancorados à direita da coluna H (âncoras `col 8`, linha do bloco; uma exceção em `col 7`, linha 410).
- Série de valores: coluna G (`RENDIMENTO`), categorias: coluna B (matérias).
- **Referências corretas:** gráficos 1–2 (`G3:G23`, `G27:G47`) e 8–16 (bloco correspondente).
- **Defeito nos gráficos 3–7:** a referência de valores começa uma linha depois do início dos dados e termina incluindo a linha `TOTAL` (ex.: gráfico 3 usa `G52:G71` para dados em `G51:G70` + total `G71`), embora as categorias estejam corretas.
- **Defeito nos gráficos 17–27:** todos usam a referência fixa do bloco 16 (`G363:G383` e `B363:B383`), inclusive os modelos. O gráfico 17, do bloco 17, também aponta para o bloco 16.
- Títulos de série: `RENDIMENTO` nos gráficos 1–2 e 8–27; ausentes nos gráficos 3–7.

### 3.5 Anomalias e pendências da aba

1. Numeração da coluna A deslocada a partir do bloco 4: `A73=3` com `SIMULADO 4`, `A97=4` com `SIMULADO 5`, …, `A361=15` com `16°`, `A386=16` com `17°`.
2. Títulos `Missão Papa Fox` sem os simulados ímpares e com espaçamento irregular (`6°  `, `Papa Fox(v14)` sem espaço em alguns).
3. `H11` com limite de 51%.
4. `F3:F17` constantes em vez de fórmula.
5. Nomes de disciplinas divergentes entre blocos.
6. Gráficos com referências incorretas.
7. Níveis sem legenda; hipótese não confirmada de `1 = baixo`, `2 = médio`, `3 = alto`.
8. Modelos vazios com `#DIV/0!` e gráficos apontando para bloco errado.

Rastreabilidade: `RN-AF-01` a `RN-AF-07`; pendências `PD-001` a `PD-005`.

---

## 4. Aba 2 — `PLANO DE ESTUDO`

### 4.1 Estrutura

- Grade semanal com colunas de dias em `B, D, F, H, J, L, N` = segunda a domingo.
- Faixas horárias em `A4:A23`, de `04:00 - 05:00` a `23:00 - 24:00`.
- Linhas 17–23 vazias (a grade preenchida vai até 16:00–17:00).
- Linha 24: `A24='HORAS/DIA'`; `B24:N24 = 06:00:00` (formato `h:mm`).
- Linha 25: `B25='TOTAL DE HORAS DE ESTUDO NA SEMANA'` (mescla `B25:L25`); `N25='=B24+D24+F24+H24+J24+L24+N24'` (única fórmula da aba; cache `1 day, 18:00:00` = 42h).
- Painel congelado em `B1`; mesclas `B25:L25` e `L2:N2`.

### 4.2 Grade preenchida (segunda a sábado)

| Faixa | Segunda a sábado |
|---|---|
| 05:00–06:00 | Revisão |
| 06:00–07:00 | Contabilidade |
| 07:00–08:00 | Contabilidade |
| 08:00–09:00 | Português (`'Português '`, com espaço final) |
| 09:00–10:00 | Português |
| 10:00–11:00 | Informática |
| 11:00–12:00 | Informática |
| 12:00–13:00 | Almoço |
| 13:00–14:00 | Almoço |
| 14:00–15:00 e 15:00–16:00 | Ver rotação abaixo |
| 16:00–17:00 | Ver rotação abaixo |

Rotação da tarde (14:00–17:00):

| Dia | 14:00–15:00 | 15:00–16:00 | 16:00–17:00 |
|---|---|---|---|
| Segunda | Direitos | Direitos | Estatística |
| Terça | RLM | RLM | Direitos |
| Quarta | Estatística | Estatística | Direitos |
| Quinta | Direitos | Direitos | RLM |
| Sexta | RLM | RLM | Direitos |
| Sábado | Redação | Redação | Redação |

**Domingo:** 08:00–12:00 Simulado (4 células), 12:00–14:00 Almoço (2 células), 14:00–17:00 Correção (3 células).

Carga horária efetiva da grade: segunda a sábado = 1h Revisão + 2h Contabilidade + 2h Português + 2h Informática + 3h tarde = **10h/dia** (6 dias = 60h); domingo = 4h Simulado + 3h Correção = **7h**; total da grade = **67h/semana** (excluindo 2h de almoço/dia). Isso diverge da meta de 6h/dia e 42h/semana.

### 4.3 Blocos auxiliares

- **`Q3:S13` — ordem das disciplinas e siglas:**

| Ordem | Sigla | Disciplina |
|---:|---|---|
| 1 | LP | LÍNGUA PORTUGUESA |
| 2 | NDA | NOÇÕES DE DIREITO ADMINISTRATIVO |
| 3 | NDC | NOÇÕES DE DIREITO CONSTITUCIONAL |
| 4 | NDP | NOÇÕES DE DIREITO PENAL |
| 5 | NDPP | NOÇÕES DE DIREITO PROCESSUAL PENAL |
| 6 | LE | LEGISLAÇÃO ESPECIAL |
| 7 | EST | ESTATÍSTICA |
| 8 | RLM | RACIOCÍNIO LÓGICO |
| 9 | INF | INFORMÁTICA |
| 10 | CG | CONTABILIDADE GERAL |

- **`H26:N28` — blocos de foco:** `1° Matéria | 2h30 | 3 Blocos | 50 min`; `2° Matéria | 2h | 3 Blocos | 40 min`; `3° Matéria | 1h30 | 3 Blocos | 30 min`.
- **`H30:J33` — matérias priorizadas:** Contabilidade `2h30`; Português `2h`; Informática `1h30`; RLM `1h30`.
- **`S33`/`S34`/`S35`:** `OBS:. Estatística 12 Questões`; `OBS:. RLM 12 Questões`; `REVISÃO SEMANAL**`.

### 4.4 Imagens embutidas (3)

1. **`image2.png` — “ESTRATÉGIA DE ESTUDO PF”** (âncora aprox. coluna 16, linha 13):
   - Grupo 1: Português 1/24; Informática 2/36; Contabilidade 3/24; RAC. LÓGICO 4/10; total 94.
   - Grupo 2: Estatística 5/10; Constitucional 6/4; Administrativo 8/4; total 18.
   - Grupo 3: Penal 7/2; Proc. Penal 9/3; Leg. Especial 10/3; total 8.
   - Total geral 120 questões; ordem global 1–10.
2. **`image3.jpg` — distribuição por dificuldade e ciclo** (âncora coluna 1, linha 24):
   - Informática 36 questões, dificuldade I; Português 24, II; Contabilidade 24, III; Estatística 12, III; RLM 12, I.
   - Ciclo: `Contabilidade → Estatística → Português → Informática → RLM → Contabilidade`.
   - Legenda: `I. Fácil — II. Médio — III. Difícil`.
3. **`image1.png` — observações** (âncora coluna 1, linha 39):
   - Revisão semanal: sábado reservado para revisar todos os tópicos da semana, com foco em questões e consolidação.
   - Alternância de disciplinas: equilíbrio entre áreas, priorizando as mais importantes e garantindo revisões constantes.

### 4.5 Formatação condicional e anomalias

- 20 regras `cellIs equal` em 5 grupos de intervalos (`A1:Z3`, `A4`, `B4:B6`, `C4:M1000`, `N4:N25`, `O4:O1000`, `A6:A1000`, `B8:B20`, `B22:B1000`, `N27:N1000`; `A5`; `B7:D7`; `L7`; `B21`), comparando literalmente com `"C4"`, `"C3"`, `"C2"` e `"C1"`, com preenchimentos laranja/theme. É formatação legada quebrada, sem efeito de regra de negócio.
- **Conflito de questões:** `image2` atribui RLM 10 e Estatística 10; `image3`, `S33` e `S34` atribuem 12 e 12. `image2` soma 120 questões em 10 disciplinas; `image3` soma 108 questões em 5 disciplinas.
- **Conflito de blocos:** `H26:J28` fala em 3 blocos/matérias (1ª, 2ª, 3ª), mas `H30:J33` lista 4 disciplinas com cargas distintas; não há vínculo formal com a grade.
- **Meta x grade:** `HORAS/DIA = 06:00` para todos os dias e `N25 = 42h/semana`, mas a grade soma 67h/semana.
- `B24:N24` não tem validação; a fórmula de `N25` soma apenas as colunas pares (dias), ignorando colunas mescladas de almoço.

Rastreabilidade: `RN-PE-01` a `RN-PE-09`; pendências `PD-006` a `PD-011`.

---

## 5. Aba 3 — `GERENCIAMENTO`

### 5.1 Estrutura

- 21 blocos, cabeçalhos `TÓPICO` em `A` nas linhas `3, 14, 26, 34, 45, 52, 66, 75, 86, 104, 120, 151, 182, 213, 244, 275, 306, 337, 368, 399, 430`.
- Colunas: `A TÓPICO` (número sequencial), `B` (matéria no cabeçalho; tópico nas linhas de dados), `C STATUS`, `D TOTAL DE QUESTÕES`, `E C` (certas), `F E` (erradas), `G B` (brancas), `H RENDIMENTO`, `I:M 1ª..5ª` revisões.
- Mesclas: `I{total}:M{total}` em cada total; `A1:C1` (`ESTUDO`), `D1:H1` (`EXERCÍCIOS`), `I1:M1` (`REVISÃO`).
- Totais em `C`–`G` com `SUM`; `H` com `=E/D`; total `H` também `=E/D`.

### 5.2 Blocos nomeados (1–10) — 77 tópicos

| Bloco | Matéria (célula B do cabeçalho) | Linhas de tópicos | Tópicos | Linha total |
|---:|---|---|---:|---:|
| 1 | LÍNGUA PORTUGUESA | 4–10 | 7 | 12 |
| 2 | NOÇÕES DE DIREITO ADMINISTRATIVO | 15–22 | 8 | 24 |
| 3 | NOÇÕES DE DIREITO CONSTITUCIONAL | 27–30 | 4 | 32 |
| 4 | NOÇÕES DE DIREITO PENAL (espaço final) | 35–41 | 7 | 43 |
| 5 | NOÇÕES DE DIREITO PROCESSUAL PENAL | 46–48 | 3 | 50 |
| 6 | LEGISLAÇÃO ESPECIAL | 53–62 | 10 | 64 |
| 7 | ESTATÍSTICA | 67–71 | 5 | 73 |
| 8 | RACIOCÍNIO LÓGICO | 76–82 | 7 | 84 |
| 9 | INFORMÁTICA | 87–100 | 14 | 102 |
| 10 | CONTABILIDADE GERAL | 105–116 | 12 | 118 |

- Blocos 11–17: sem matéria no cabeçalho e sem tópicos (totais 149, 180, 211, 242, 273, 304, 335).
- Blocos 18–20: `B='MATÉRIA 1'`, sem tópicos (totais 366, 397, 428).
- Bloco 21: `B='MATÉRIA 1'`, único tópico `B457='SELA'`, total 463. `SELA` parece resquício/erro de digitação; não há evidência suficiente para afirmar o significado.
- Nenhum dado foi preenchido em `C`–`G` nem em `I`–`M`; totais em cache = 0 e `H = #DIV/0!`.

### 5.3 Fórmulas (525)

- 420 células `H = E/D` (linhas de tópicos e totais).
- 105 células de total: 21 × 5 `=SUM(C..G)`.
- `H` total também é `=E/D` (não média dos rendimentos dos tópicos).

### 5.4 Formatação condicional e anomalias

- 21 regras `expression` com fórmula inválida `se+$H$4<50%` (texto em português, referência fixa `$H$4` para todos os blocos), preenchimento vermelho `FFFF0000`, aplicadas em `B4:B11`, `B15:B23`, `B27:B31`, `B35:B42`, `B46:B49`, `B53:B63`, `B67:B72`, `B76:B83`, `B87:B101`, `B105:B117`, `B121:B148`, `B152:B179`, `B183:B210`, `B214:B241`, `B245:B272`, `B276:B303`, `B307:B334`, `B338:B365`, `B369:B396`, `B400:B427`, `B431:B462`.
- A intenção aparente é destacar tópicos com rendimento abaixo de 50%, mas a fórmula não é válida e o limite não é funcional.
- Sem validação de dados e sem lista de status; a coluna `C` está vazia em toda a aba.
- O tópico `SELA` e os blocos-modelo não têm função clara.

Rastreabilidade: `RN-GE-01` a `RN-GE-06`; pendências `PD-012` a `PD-015`.

---

## 6. Aba 4 — `CONTROLE DE HORAS`

### 6.1 Estrutura

- `A1='Dia >>>'`; `B1:H1` = `2ª..Domingo`; `I1` = `Total`; `J1` = `Cumpridas`; `K1` = `%`; `L1` = `Anos`; `M1` = `Total de horas`.
- Linha 2: `A2='Hora >>>'`; metas diárias:
  - `B2="='PLANO DE ESTUDO'!B24"` → `06:00`
  - `C2:F2=08:00` (constantes)
  - `G2="='PLANO DE ESTUDO'!L24"` → `06:00`
  - `H2="='PLANO DE ESTUDO'!N24"` → `06:00`
  - `I2="='PLANO DE ESTUDO'!N25"` → `42h`
- Linhas 5–71: 67 semanas (`A='dd/mm - dd/mm'` sem ano; ano na coluna L: 2023 = 16 semanas, 2024 = 25, 2025 = 26), de `11/09 - 17/09` (2023) a `21/07 - 27/07` (2025).
- Colunas `B:H`: horas/dia em `time` (`h:mm`); `I=$I$2`; `J=SUM(B#:H#)`; `K=J#/I#` (formato `0%`); `L` ano; `M5=SUM(J5:J71)` (cache `68 days, 1:27:00` = 1.633,45h).
- `A72='FIM '`; `H71='PROVA FINAL'` (texto no meio das horas, ignorado por `SUM`).
- Linhas 73–200 residuais: `A73:A200` com textos `'69'`..`'196'`; `I5:I157` com `=$I$2`; `J5:J200` e `K5:K200` com fórmulas (196 cada), gerando `#DIV/0!` a partir da linha 158.
- CF: `K5:K200` `cellIs lessThan 90%` com preenchimento vermelho `FFFF0000`. Sem validação de dados.

### 6.2 Fórmulas (550)

| Fórmula | Quantidade | Observação |
|---|---:|---|
| `='PLANO DE ESTUDO'!B24` / `L24` / `N24` / `N25` | 4 | `B2`, `G2`, `H2`, `I2` |
| `=$I$2` | 153 | Linhas 5–157 |
| `=SUM(B#:H#)` | 196 | Linhas 5–200 |
| `=J#/I#` | 196 | Linhas 5–200 |
| `=SUM(J5:J71)` | 1 | `M5` |

### 6.3 Indicadores históricos

- Total cumprido: **1.633,45h** em 67 semanas.
- Média: **24,38h/semana**; mínimo **3h** (linha 16); máximo **51,67h** (linha 65).
- Por ano: 2023 = 304,40h (16 semanas); 2024 = 357,43h (25); 2025 = 971,62h (26).
- `K < 90%` em 52 semanas; `K ≥ 90%` em 15; `K > 100%` em 13 (todas em 2025, linhas 57–67 e 70); máximo `K = 1,23015873` na linha 65; mínimo `0,07142857` na linha 16.

### 6.4 Anomalias e pendências

1. Metas diárias: `C2:F2` fixas em 8h, divergindo de 6h no `PLANO DE ESTUDO`; a soma das metas exibidas (6 + 4×8 + 6 + 6) = **50h**, mas `I2` = **42h**.
2. Descontinuidade temporal: linha 45 `17/06 - 23/06` (2024) salta para linha 46 `29/01 - 02/02` (2025); cerca de 31 semanas ausentes.
3. Rótulos com erros: linha 27 `12/02 - 17/02` (6 dias), linha 32 `'18/03 -24/03'` sem espaço, linha 46 `29/01 - 02/02` (5 dias), espaços finais nas linhas 15, 28 e 72.
4. `H71='PROVA FINAL'` não é duração; `A72='FIM '` é marcador textual.
5. Linhas 73–200 são resíduos de fórmulas/numeração, não dados de semanas.

Rastreabilidade: `RN-CH-01` a `RN-CH-05`; pendências `PD-006`, `PD-007`, `PD-016`.

---

## 7. Aba 5 — `REVISÃO PDF PROJETO MISSÃO`

### 7.1 Estrutura e dados

- Tabela `Resumo_Missão` em `A1:G13` (estilo `REVISÃO PDF PROJETO MISSÃO-style`, `showFirstColumn=1`, `showLastColumn=1`, `showRowStripes=1`; sem autofiltro).
- Colunas: `Matéria | Total PDFs | Lidos | Pendentes | Última Leitura | Progresso | TOTAL QUE FALTAM`.
- 12 linhas de dados (2–13):

| Matéria | Total PDFs (B) | Lidos (C) | Pendentes (D) | Última Leitura (E) | Progresso (F) |
|---|---:|---:|---:|---|---:|
| Contabilidade | 16 | 11 | 5 | 15/07/2025 | 68,75% |
| Direito Administrativo | 9 | 3 | 6 | 21/07/2025 | 33,33% |
| Direito Constitucional | 11 | 3 | 8 | 15/07/2025 | 27,27% |
| Direito Penal | 15 | 3 | 12 | 21/07/2025 | 20,00% |
| Direito Proc Penal | 4 | 4 | 0 | 21/07/2025 | 100,00% |
| Leis especiais | 15 | 1 | 14 | 16/07/2025 | 6,67% |
| Direitos Humanos | 11 | 1 | 10 | 17/07/2025 | 9,09% |
| Informática | 31 | 16 | 15 | 23/07/2025 | 51,61% |
| Português | 2 | 2 | 0 | vazio | 100,00% |
| RLM | 1 | 1 | 0 | vazio | 100,00% |
| Estatística | 21 | 0 | 21 | vazio | 0,00% |
| Arquivologia | 11 | 0 | **0 (constante)** | vazio | 0,00% |

- `D2:D12`: `=B-C`; `D13` é **constante `0`** (embora `B13=11`, `C13=0`).
- `F2:F13`: `=C/B` (formato `0.00%`; `F13=0/11=0`).
- `G2`: `=1-(SUM(F2:F13)/COUNTA(F2:F13))` → cache `0,5693945503` (56,94%); `G3:G13` vazias.
- Somas: B = 147; C = 45. Pendentes reais por `B-C` = **102**; soma de D = **91** por causa de `D13=0`. Percentual real de pendência = `102/147 = 69,39%` (ou `91/147 = 61,90%` usando D); o KPI `G2` é o complemento da **média simples** dos 12 percentuais (`1 − 43,06% = 56,94%`), não uma média ponderada.
- Datas em E2:E9, de 15/07/2025 a 23/07/2025; E10:E13 vazias.

### 7.2 Validação de dados

- Validação customizada em `B2:D13` e `F2:G13`:
  `AND(ISNUMBER(B2),(NOT(OR(NOT(ISERROR(DATEVALUE(B2))), AND(ISNUMBER(B2), LEFT(CELL("format", B2))="D")))))`
- `showErrorMessage=False`, `allowBlank=1`, `showDropDown=1`: **não bloqueia** entrada inválida.
- A lógica tenta validar números/não-datas de forma indireta e obscura; não constitui regra de negócio confiável.

### 7.3 Anomalias

- `D13` hardcoded `0`; `F13 = 0/11 = 0%` Não há divisão por zero.
- `G2` mistura conceitos: rótulo “TOTAL QUE FALTAM” sugere pendência total, mas fórmula mede complemento da média simples dos progressos.
- `G` só existe em `G2`; não há colunas de totais por linha além de D.
- 4 linhas sem última leitura.
- Validação sem bloqueio.

Rastreabilidade: `RN-RP-01` a `RN-RP-03`; pendências `PD-017` a `PD-019`.

---

## 8. Aba 6 — `MATERIAL DE ESTUDO`

- Cabeçalhos em `A1:F1`: `DISCIPLINA | TIPO DE MATERIAL | TÍTULO | AUTOR/PROFESSOR | EDITORA | ANO`.
- Único registro em `A2:C2`:
  - `A2 = "Português\nVariados: Domínio Da Estrutura Diafórica"` (disciplina e assunto no mesmo campo, com quebra de linha);
  - `B2 = "PDF"`;
  - `C2 = "Aula 1 – Compreensão e Interpretação de Textos Gêneros"`.
- `D2:F2` vazias; sem fórmulas, validações, CF ou tabelas.
- Evidência insuficiente para inferir regras além do cadastro livre de material; não há vínculo com disciplinas de outras abas.

Rastreabilidade: `RN-ME-01`; pendência `PD-020`.

---

## 9. Aba 7 — `ANÁLISE DE MATÉRIAS`

- Cabeçalhos: `PDF | Tema/Disciplina | Data Início | Data Término | Status        | Última Revisão | Observações`.
- 3 linhas de dados em `A2:A4` (temas de Contabilidade); `B2:B4 = 'Contabilidade '` (espaço final); `E2:E4 = 'concluido'` (sem acento).
- Demais campos vazios (`C`, `D`, `F`, `G`).
- Sem fórmulas, validações ou CF.
- O status é texto livre; não há lista de estados nem regra de transição.

Rastreabilidade: `RN-AM-01`; pendência `PD-020`.

---

## 10. Aba 8 — `PLANEJAMENTO DAS MATERIAS`

- Nenhuma célula preenchida (`A1:A1`); sem fórmulas, validações, CF ou tabelas.
- Contém `drawing8` com 2 imagens:
  - **`image4.jpg`** (âncora coluna 0, linha 1; descrição aponta URL Ryver `.../IMG-20231224-WA0026.jpg`): grade de segunda a sábado com 3 faixas:
    - faixa 1: Português, Informática, Contabilidade, Português, Informática, Contabilidade;
    - faixa 2: RLM, Estatística, Informática, RLM, Estatística, Informática;
    - faixa 3: Constitucional, Administrativo, Constitucional, Administrativo, Constitucional, Administrativo.
  - **`image5.png`** (âncora coluna 0, linha 17; descrição `Pasted Image: Dec 19, 2023`): mesma grade com apenas as 2 primeiras faixas.
- Conteúdo é apenas visual; não há mapeamento para dias/horários nem regra estruturada que permita automatizar a alocação. Registrado como `RN-PE-09` (parcial) e `PD-010`.

---

## 11. Aba 9 — `RAIO X PF`

### 11.1 Estrutura

- 10 blocos de disciplina; colunas `A Tópico | B Quantidade | C Porcentagem | D Porcentagem acumulada | E REVISÃO`.
- Títulos em `A` nas linhas `1, 17, 43, 68, 95, 114, 142, 159, 179, 215`; cabeçalhos com `Quantidade` em `B` nas linhas `4, 20, 46, 71, 98, 117, 145, 162, 182, 218`.
- 174 linhas de tópicos; 0 fórmulas — todos os valores são estáticos.

| # | Disciplina | Tópicos | Tópicos com quantidade | Soma quantidades | Soma % (C) | Último acumulado | Revisões preenchidas |
|---:|---|---:|---:|---:|---:|---:|---:|
| 1 | CONTABILIDADE GERAL | 11 | 11 | 187 | 0,98 | 1,00 | 4 |
| 2 | ESTATÍSTICA | 21 | 21 | 261 | 1,00 | 1,00 | 2 |
| 3 | INFORMÁTICA | 20 | 20 | 855 | 1,02 | 1,00 | 6 |
| 4 | ` Língua Portuguesa ` | 22 | 21 | 1.970 | 1,11 | 1,00 | 5 |
| 5 | Redação Oficial | 14 | 14 | 183 | 1,01 | 1,00 | 0 |
| 6 | Raciocínio Lógico | 23 | 23 | 333 | 1,01 | 1,00 | 3 |
| 7 | Noções de Direito Administrativo | 12 | 12 | 793 | 1,00 | 1,00 | 0 |
| 8 | `Noções de Direito Constitucional ` | 15 | 15 | 544 | 1,01 | 1,00 | 0 |
| 9 | Noções de Direito Penal | 31 | 31 | 806 | 0,96 | 1,00 | 0 |
| 10 | ` Noções de Direito Processual Penal ` | 5 | 5 | 418 | 1,01 | 1,00 | 0 |
| | **Total** | **174** | **173** | **6.350** | — | — | **20 datas + 1 texto** |

### 11.2 Regras observadas

- `Porcentagem` (C) = `quantidade / soma das quantidades da disciplina`, arredondada para 2 casas (em formato decimal, ex. `0,32`); a reconferência bateu em **todos os 173 tópicos com quantidade**.
- `Porcentagem acumulada` (D) = `soma bruta das quantidades até a linha / total da disciplina`, arredondada para 2 casas (não é a soma dos percentuais arredondados). Bateu em todos os tópicos com quantidade; o último acumulado é `1,00` em todas as disciplinas.
- As somas de C diferem de 1,00 por arredondamento (ex.: 0,98; 1,02; 1,11; 0,96) — isso é esperado e não deve ser “corrigido” sem decisão.
- Revisões: 30 células preenchidas na coluna E — 20 datas entre 2024 e 2025 e 1 texto `Data mining 30/05` em `E61` (além dos 10 cabeçalhos `REVISÃO`). As revisões não seguem um padrão único.

### 11.3 Anomalias

1. `LP` linha 74 `Classes de palavras`: `C74=0,13`, mas `B74` e `D74` vazios. O percentual 0,13 não tem quantidade correspondente; a soma de C da disciplina sobe para 1,11.
2. Acumulados estáticos com repetições `0,99`/`1,00` em várias linhas; não há fórmulas para auditar arredondamento ou ordem.
3. `E61='Data mining 30/05'` é texto em coluna que nas demais linhas contém datas.
4. Títulos com espaços à esquerda/direita em algumas disciplinas.
5. Dados estáticos: não é possível saber se refletem uma prova específica, um consolidado histórico ou uma estimativa. O uso como previsão de prova futura não é suportado.

Rastreabilidade: `RN-RX-01` a `RN-RX-04`; pendências `PD-021`, `PD-022`.

---

## 12. Aba 10 — `FINAL` (`PLANEJAMENTO AULAS`)

### 12.1 Estrutura e dados

- Título mesclado `A1:G3='PLANEJAMENTO AULAS'`.
- Cabeçalhos linha 4: `Video Aula | Concluído | dia | total | data | Questões | Pontos Liquidos | Repo Aula | Horas Líquidas | Horas estudadas`.
- 84 registros nas linhas 5–88; `A89=' '`; datas de `04/02/2024` a `27/04/2024`, diárias e contíguas.
- Colunas:
  - `A` Video Aula: numérico (0 a 24), total 355;
  - `B` Concluído: `'sim'` (12) ou `'não'` (72);
  - `C` dia: 1..85, com salto em `C59=56` (falta o dia 55; `C58=54`);
  - `D` total: sempre 10 (84/84);
  - `E` data: `d-mmm`, 84 datas únicas e contíguas;
  - `F` Questões e `G` Pontos Liquidos: preenchidos somente nas linhas 5–38 (34 registros; 16 com F=0, 18 com F>0);
  - `H` Repo Aula: preenchido linhas 5–52 (48 registros), sempre `A - D` (`A - 10`), inclusive negativos;
  - `I` Horas Líquidas e `J` Horas estudadas: nunca preenchidas (apenas `J86=' '` residual).

### 12.2 Relações verificadas

- `Concluído = 'sim'` se e somente se `Video Aula ≥ 10` (84/84); `'não'` para 0–9. Embora consistente, é valor estático sem fórmula — tratado como regra inferida de alta confiança.
- `Repo Aula = Video Aula - 10` em 48/48 linhas preenchidas; sem fórmula.
- `Pontos Liquidos`: quando `F=0`, `G=0` em 16/16; quando `F>0` (18 linhas), **não é derivável** de `A`, `F` ou `H`. Exemplos: `A=10, F=20 → G=14` (linha 8) e `A=10, F=20 → G=-4` (linha 20); há `G=-6` na linha 24 e `G=0` com `F=58` na linha 28. Nenhum cálculo simples de proporção/paridade explica todos os pares.
- `F` e `G` são descontinuados após a linha 38, enquanto `A/B/C/D/E` continuam até 88; `H` para na linha 52.
- Totais: `F = 418`, `G = 99`, `A = 355`, `H = -245`.

### 12.3 Anomalias

1. Dia 55 ausente em C; a partir da linha 59 as datas ficam 1 dia à frente do número do dia (ex.: linha 59: dia 56, data 29/03/2024, que seria o 55º dia a partir de 04/02/2024).
2. `G` sem fórmula e não derivável; `I`/`J` vazias.
3. Preenchimento descontinuado de F/G e H sem justificativa na planilha.
4. `H` (Repo Aula) tem nome sugestivo de “reposição de aula”, mas o conteúdo é aritmético (`A - total`), inclusive negativo; não há regra de reposição.
5. `total` constante 10; não há validação/justificativa para variação.

Rastreabilidade: `RN-AA-01` a `RN-AA-06`; pendências `PD-023`, `PD-024`.

---

## 13. Aba 11 — `Revisão Simulados`

### 13.1 Estrutura

- 10 blocos de disciplinas em 3 faixas e 4 pares de colunas (tópico + status):
  - **Faixa 1 (linhas 1–20):** `A/B Informática` (19 tópicos, 11 com status), `C/D Estatística` (15, 4), `E/F Contabilidade` (14, 4), `G/H RLM` (9, 7).
  - **Faixa 2 (linhas 21–40):** `A/B Português` (16, 11), `C/D Redação Oficial` (4, 3).
  - **Faixa 3 (linhas 41–50):** `A/B Noções de Direito Administrativo` (8, 0), `C/D Noções de Direto Constitucional` [sic] (9, 0), `E/F Noções de direito Penal e Processual Penal` (8, 3), `G/H Leis Especiais` (5, 0).
- Total: **107 tópicos**, **43 status** preenchidos; `G23='OBS: 20 Questões de cada assunto'`.
- Sem fórmulas, validações, CF, mesclas ou tabelas.

### 13.2 Status observados (13 grafias)

| Status | Ocorrências |
|---|---:|
| `Ok` | 15 |
| `Revisar` | 6 |
| `ESTUDAR**` | 5 |
| `OK` | 4 |
| `ok` | 2 |
| `Estudar` | 2 |
| `Terminar` | 2 |
| `Revisar > 100` | 2 |
| `Revisar > 50` | 1 |
| `Estudar**` | 1 |
| `estudar hj` | 1 |
| `Estudar 10x mais` | 1 |
| `CPC 16` | 1 |

- `CPC 16` aparece em `F5`, coluna de status de Contabilidade, mas parece referência de conteúdo (Comitê de Pronunciamentos Contábeis), não estado de revisão.
- Não há normalização de caixa/acento, sinônimos ou thresholds; “> 100” e “> 50” podem indicar metas de questões, mas não há definição.
- Blocos das faixas 2 e 3 têm títulos de disciplinas fora do padrão de siglas da aba 2 (ex.: `Noções de Direto Constitucional` com erro de grafia).

Rastreabilidade: `RN-AS-01` a `RN-AS-03`; pendências `PD-025`, `PD-026`.

---

## 14. Formatação condicional, validações e recursos visuais — consolidação

| Aba | Recurso | Estado | Efeito funcional |
|---|---|---|---|
| 2 | 20 regras CF com literais `"C1"`..`"C4"` | Quebrado/legado | Nenhum |
| 3 | 21 regras CF `se+$H$4<50%` | Fórmula inválida | Nenhum (intenção de alerta <50%) |
| 4 | 1 regra CF `K < 90%` vermelho | Válida | Alerta visual de meta semanal |
| 5 | DV customizada, `showErrorMessage=False` | Não bloqueante | Nenhum efeito prático |
| 1 | 27 gráficos de barras | Parcialmente correto | Gráficos 3–7 e 17–27 incorretos |
| 2 | 3 imagens | Conteúdo normativo/estratégico | Regras visuais sem vínculo com células |
| 8 | 2 imagens | Planejamento visual | Sem dados tabulares |

Não há macros, formulários, controles ActiveX, cenários, tabelas dinâmicas ou listas suspensas.

---

## 15. Síntese dos cálculos e indicadores

| Domínio | Cálculo | Fórmula original | Evidência |
|---|---|---|---|
| Aferição | Em branco | `C - D - E` | `F` (exceto `F3:F17` constantes) |
| Aferição | Rendimento | `D / C` | `G`, total e linhas |
| Aferição | Nível | `>=80% → 3; <50% → 1; senão 2` | `H` (exceção `H11` usa `<51%`) |
| Aferição | Totais | `SUM(C)`, `SUM(D)`, `SUM(E)`; `F=C-D-E`; `G=D/C` | Linhas de total |
| Plano | Meta semanal | `B24+D24+F24+H24+J24+L24+N24` | `N25 = 42h` |
| Gerenciamento | Rendimento do tópico/total | `E / D` | `H` (420 células) |
| Gerenciamento | Totais | `SUM(C)..SUM(G)`; `H=E/D` | 105 células |
| Horas | Horas da semana | `SUM(B:H)` | `J5:J200` |
| Horas | Percentual | `J / I` | `K5:K200` |
| Horas | Total geral | `SUM(J5:J71)` | `M5 = 1.633,45h` |
| Horas | Alerta | `K < 90%` | CF em `K5:K200` |
| PDF | Pendentes | `B - C` | `D2:D12`; `D13=0` |
| PDF | Progresso | `C / B` | `F2:F13` |
| PDF | KPI “Total que faltam” | `1 - SUM(F)/COUNTA(F)` | `G2 = 56,94%` |
| Raio X PF | Percentual | `quantidade / total da disciplina` | Estático, 2 casas |
| Raio X PF | Acumulado | `soma bruta / total` | Estático, 2 casas |
| Aulas | Concluído | `Video Aula >= total (10)` | Inferido, 84/84 |
| Aulas | Repo Aula | `Video Aula - total` | Inferido, 48/48 |
| Aulas | Pontos Líquidos | Não derivável quando `F > 0`; `G=0` quando `F=0` | 34 registros |

---

## 16. Ambiguidades e riscos herdados da planilha

As ambiguidades estão catalogadas em `PENDENCIAS-E-DUVIDAS.md` (`PD-001` a `PD-030`). Os riscos mais relevantes são:

1. **Fidelidade de cálculos:** metas conflitantes (42h × 67h × 50h), KPI de PDF com dois significados, pontos líquidos sem fórmula.
2. **Integridade de dados:** ausência de validações, nomes de disciplinas divergentes, lacunas temporais e resíduos de fórmulas.
3. **Classificações sem legenda:** níveis `"1"/"2"/"3"`.
4. **Status livres:** `Gerenciamento` e `Revisão Simulados` não têm taxonomia definida.
5. **Visualizações incorretas:** gráficos 3–7 e 17–27.
6. **Expectativa do usuário:** a planilha mistura dados históricos, modelos, imagens e regras tácitas; o sistema não deve “corrigir” silenciosamente nenhuma dessas escolhas.

---

## 17. Conclusão da etapa

Todas as 11 abas foram inventariadas e inspecionadas, incluindo fórmulas, valores em cache, formatos, validações, formatação condicional, tabelas, gráficos, imagens e dependências. Não há áreas funcionais relevantes não examinadas, ressalvadas as limitações declaradas na seção 1. A próxima etapa é consolidar regras (`REGRAS-DE-NEGOCIO.md`), especificação funcional (`ESPECIFICACAO-FUNCIONAL.md`) e o restante da documentação antes de qualquer implementação.
