# Casos de Uso

**Sistema:** Alto Desempenho Concursos (`StudySystem`)  
**Fonte:** `docs/PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx`  
**Documentos relacionados:** `ESPECIFICACAO-FUNCIONAL.md`, `REGRAS-DE-NEGOCIO.md`, `CONTRATOS-API.md`, `CONTRATOS-API-AUTH.md`, `MODELO-DE-DADOS.md`, `PENDENCIAS-E-DUVIDAS.md`  
**Fase 0 (21/12/2026):** decisões registradas — os casos de uso abaixo refletem as 13 decisões (SaaS multiusuário `PD-028`, PWA sem escrita offline `PD-029` e demais); pendências abertas permanecem indicadas.

---

## 1. Convenções

- **Ator principal:** Estudante autenticado — **tenant** do SaaS (`usuario_id`); Importador/Administrador para UC-01 (papel acumulado pelo Estudante no próprio escopo); Visitante apenas em UC-17 (cadastro/login).
- **Fluxo principal:** caminho feliz; **fluxos alternativos/exceções:** desvios relevantes.
- **Regras:** IDs `RN-xxx`; **pendências:** `PD-xxx` (com status em 21/12/2026).
- **`PD-028` decidida (opções B + C):** o sistema é SaaS multiusuário com isolamento estrito por `usuario_id`; todos os casos de uso de negócio (UC-01..UC-16) exigem sessão autenticada (JWT + refresh token rotativo) e operam somente sobre dados do usuário autenticado. O acesso a registro de outro usuário retorna “não encontrado” (`404`). O fluxo de identidade é o **UC-17** (`CONTRATOS-API-AUTH.md`).
- Nenhum caso de uso altera o arquivo Excel original.

---

## 2. Visão geral

| UC | Nome | Módulo | Origem | Regras principais | Pendências (status em 21/12/2026) |
|---|---|---|---|---|---|
| UC-01 | Importar dados históricos da planilha Excel | M01 | Todas as abas | RN-CT-01..04 | PD-027, PD-030 (**decididas**); PD-028 (**decidida**) |
| UC-02 | Gerenciar catálogo de disciplinas e tópicos | M02 | Aba 3; aba 2 | RN-GE-01, RN-CT-02 | PD-012, PD-027 (**decididas**); PD-015 (aberta) |
| UC-03 | Registrar desempenho em tópicos e calcular rendimento | M02 | Aba 3 | RN-GE-02, RN-GE-03, RN-GE-05 | PD-012 (**decidida**); PD-013 (aberta) |
| UC-04 | Registrar revisões de tópicos (1ª a 5ª) | M02 | Aba 3 | RN-GE-04 | PD-014 (aberta) |
| UC-05 | Configurar plano de estudo semanal | M03 | Aba 2; aba 8 | RN-PE-01..04, RN-PE-09 | PD-006, PD-007 (**decididas**); PD-010, PD-011 (abertas) |
| UC-06 | Registrar horas estudadas e acompanhar controle semanal | M04 | Aba 4 | RN-CH-01..05 | PD-006, PD-007 (**decididas**); PD-016 (aberta) |
| UC-07 | Registrar simulado e resultados por disciplina | M05 | Aba 1 | RN-AF-01..05 | PD-001..003 (abertas) |
| UC-08 | Consultar histórico e gráfico de simulados | M05 | Aba 1 | RN-AF-05..07 | PD-004, PD-005 (abertas) |
| UC-09 | Gerenciar materiais de estudo | M08 | Aba 6 | RN-ME-01 | PD-020, PD-027 (**decidida** para catálogo/aliases; PD-020 aberta) |
| UC-10 | Acompanhar progresso de leitura de PDFs | M08 | Aba 5 | RN-RP-01..03 | PD-017, PD-018 (**decididas**); PD-019 (aberta) |
| UC-11 | Registrar análise de matérias | M08 | Aba 7 | RN-AM-01 | PD-020 (aberta) |
| UC-12 | Consultar e manter Raio X PF | M07 | Aba 9 | RN-RX-01..04 | PD-021, PD-022 (abertas) |
| UC-13 | Registrar diário de aulas | M09 | Aba 10 | RN-AA-01..06 | PD-023 (**decidida**); PD-024 (aberta) |
| UC-14 | Atualizar checklist de revisão de simulados | M06 | Aba 11 | RN-AS-01..03 | PD-025 (**decidida**); PD-026 (aberta) |
| UC-15 | Consultar dashboard e indicadores consolidados | M10 | Abas 1,3,4,5,9,10 | RN aplicáveis | PD-006, PD-017, PD-018, PD-027 (**decididas**); demais abertas |
| UC-16 | Configurar estratégia de questões e ciclo de estudo | M03 | Aba 2 (imagens) | RN-PE-05..08 | PD-008, PD-009 (**decididas**); PD-010 (aberta) |
| UC-17 | Autenticar-se e gerenciar conta (SaaS) | M00 | Transversal (não existe na planilha) | RN-CT-04; CONTRATOS-API-AUTH | PD-028 (**decidida**) |

---

## 3. Casos de uso detalhados

### UC-01 — Importar dados históricos da planilha Excel
- **Ator:** Importador/Administrador.
- **Objetivo:** carregar os dados históricos do arquivo original, com pré-visualização, alertas e idempotência.
- **Origem:** todas as abas; arquivo sem macros; hash SHA-256.
- **Pré-condições:** usuário autenticado (UC-17); arquivo `.xlsx` disponível; decisões `PD-027` (opção A) e `PD-030` (opção A) já registradas na Fase 0.
- **Fluxo principal:**
  1. Selecionar arquivo e iniciar importação.
  2. Sistema valida extensão, tamanho, ausência de macros, calcula SHA-256 e verifica se o hash já existe **para o usuário autenticado**; se existir, retorna o job existente (`200`) sem criar outro job. Senão, cria job `PROCESSANDO`.
  3. Sistema lê as 11 abas em staging usando o **cache como baseline histórico**, conta registros e gera alertas (`PD-001` a `PD-030`, com `tipo` e `severidade`), incluindo divergências entre cache e recálculo.
  4. Sistema recalcula derivados no domínio (ex.: `pendentes = B − C`; conferências de totais) e registra alerta de divergência quando aplicável (ex.: `D13 = 0` × 11 calculado), sem descartar o valor em cache.
  5. Sistema identifica disciplinas/tópicos fora do catálogo canônico + aliases e envia cada divergência para a **fila de revisão de aliases**, preservando o texto original.
  6. Sistema apresenta pré-visualização e status `AGUARDANDO_CONFIRMACAO`.
  7. Importador confirma; sistema promove os dados e o **catálogo canônico do usuário** (`disciplinas` + `disciplinas_alias`) em uma única transação e marca `CONCLUIDA`.
  8. Sistema exibe relatório com contagens, hash e alertas.
- **Alternativas/exceções:**
  - Arquivo inválido, com macro ou corrompido → 400/422, job `FALHOU` sem promoção.
  - Hash já importado pelo mesmo usuário → `200 OK` com o job existente (`PD-030`); outro usuário pode importar o mesmo arquivo com job próprio.
  - Falha na promoção → rollback total (tabelas de domínio e catálogo canônico em 0) e job `FALHOU` com detalhe.
  - Divergência de alias → item pendente na fila de revisão; não bloqueia a importação.
- **Regras:** RN-CT-01 a RN-CT-04.
- **Pós-condições:** dados importados e isolados por `usuario_id`, alertas e fila de revisão registrados, arquivo original intocado.
- **Critérios de aceite:** CA-M01-01 a CA-M01-04; `TE-22`..`TE-25`.

### UC-02 — Gerenciar catálogo de disciplinas e tópicos
- **Ator:** Estudante.
- **Objetivo:** manter disciplinas, siglas, ordem e tópicos vinculados.
- **Origem:** `GERENCIAMENTO` (10 disciplinas, 77 tópicos ativos), `PLANO DE ESTUDO` (`Q3:S13`).
- **Pré-condições:** usuário autenticado (UC-17), com catálogo canônico próprio do tenant (`PD-028`).
- **Fluxo principal:**
  1. Listar disciplinas com quantidade de tópicos e ordem.
  2. Criar/editar disciplina (nome, sigla, ordem) e tópicos (nome, ordem, ativo).
  3. Sistema normaliza nomes para comparação (caixa/acento/espaço, `PD-027` opção A) e impede duplicidade no catálogo do usuário; os 10 nomes canônicos e siglas/aliases (`LP`, `NDA`, `NDC`, `NDP`, `NDPP`, `LE`, `EST`, `RLM`, `INF`, `CG`) são a base inicial.
  4. Em importações, divergências de grafia vão para a **fila de revisão de aliases**; o usuário pode confirmar o alias, vinculando o texto original à disciplina canônica.
  5. Exibir bloco de tópicos com status, desempenho e revisões.
- **Alternativas/exceções:**
  - Nome duplicado/alias conflitante → 409/422 com sugestão de alias existente.
  - Tópico com dados de desempenho não pode ser excluído fisicamente; apenas inativado (proposto).
  - Importação de nomes divergentes → alerta e item na fila de revisão (`PD-027`).
- **Regras:** RN-GE-01, RN-CT-02, RN-CT-04.
- **Pós-condições:** catálogo atualizado; histórico de importação preservado.
- **Critérios de aceite:** CA-M02-01; listagem paginada/filtrada; nenhum dado histórico apagado por soft delete.

### UC-03 — Registrar desempenho em tópicos e calcular rendimento
- **Ator:** Estudante.
- **Objetivo:** registrar status, total de questões, certas, erradas e brancas de um tópico, obtendo rendimento e totais do bloco.
- **Origem:** `GERENCIAMENTO` (`D:G` entradas, `H=E/D`, totais `SUM`).
- **Pré-condições:** disciplina e tópico cadastrados.
- **Fluxo principal:**
  1. Abrir tópico/bloco.
  2. Informar status (`status_texto` livre, até 60 caracteres, com sugestões na UI — `PD-012`), total, certas, erradas, brancas.
  3. Sistema valida inteiros ≥ 0 e exibe rendimento `certas ÷ total` (ou “Sem dados” se total = 0).
  4. Sistema recalcula totais do bloco e rendimento total `Σ certas ÷ Σ total`.
- **Alternativas/exceções:**
  - `certas + erradas + brancas > total` → 422 (validação proposta, não evidenciada; ver RN-CT-04).
  - Total zero → rendimento nulo; não gerar erro.
  - Status com tamanho acima do limite validado → 422; qualquer outro texto é aceito (não há enum fechado no MVP — `PD-012`).
- **Regras:** RN-GE-02, RN-GE-03, RN-GE-05.
- **Pós-condições:** desempenho persistido, totais atualizados.
- **Critérios de aceite:** CA-M02-02, CA-M02-03; alerta de rendimento <50% somente após `PD-013`.

### UC-04 — Registrar revisões de tópicos (1ª a 5ª)
- **Ator:** Estudante.
- **Objetivo:** marcar as revisões realizadas de um tópico.
- **Origem:** colunas `I:M` do `GERENCIAMENTO`.
- **Pré-condições:** tópico cadastrado.
- **Fluxo principal:**
  1. Abrir tópico.
  2. Marcar/desmarcar a revisão de número 1 a 5; opcionalmente registrar data (se `PD-014` permitir).
  3. Sistema persiste e exibe as cinco posições; o total do bloco não soma revisões.
- **Alternativas/exceções:**
  - Número fora de 1..5 → 422.
  - Tentativa de agendar revisão automática → não suportado até decisão de `PD-014`.
- **Regras:** RN-GE-04.
- **Pós-condições:** marcas persistidas.
- **Critérios de aceite:** CA-M02-04.

### UC-05 — Configurar plano de estudo semanal
- **Ator:** Estudante.
- **Objetivo:** definir grade semanal, atividades e metas de horas.
- **Origem:** `PLANO DE ESTUDO` (grade, `B24:N24`, `N25`, `H26:J33`, imagens); `PLANEJAMENTO DAS MATERIAS` (imagens).
- **Pré-condições:** usuário autenticado; disciplinas cadastradas; decisões `PD-006` (opção C) e `PD-007` (opções A + B) registradas na Fase 0.
- **Fluxo principal:**
  1. Criar/abrir plano semanal.
  2. Cadastrar blocos por dia/hora com tipo, disciplina e descrição; definir metas diárias.
  3. Sistema calcula `metaSemanal = Σ metas diárias` e `cargaGrade = Σ durações de estudo` (sem almoço).
  4. Para **novos planos**, o sistema mantém a consistência estrutural (`metaSemanal = Σ metas diárias`) e define a meta própria do plano; ao publicar, valida/exibe a relação entre meta e carga da grade (`PD-006`/`PD-007`).
  5. Sistema alerta se carga ≠ meta (alerta informativo; não bloqueia).
  6. Salvar/publicar plano ativo.
- **Alternativas/exceções:**
  - Sobreposição de horários, `horaFim <= horaInicio`, dia inválido → 422.
  - Bloco sem disciplina em atividade de disciplina → 422.
  - Plano histórico importado: preserva o snapshot de meta semanal (42h em `N25`; 50h em `B2:I2` na aba 4) e exibe alerta informativo da divergência frente à grade (67h) e a `I2` (42h), sem recalcular o histórico.
  - Blocos de foco: N itens independentes (`PD-009`), sem vínculo obrigatório com a grade.
- **Regras:** RN-PE-01..04, RN-PE-09.
- **Pós-condições:** plano ativo disponível para o Controle de Horas (meta semanal) e dashboard.
- **Critérios de aceite:** CA-M03-01, CA-M03-02, CA-M03-04; `TE-06`.

### UC-06 — Registrar horas estudadas e acompanhar controle semanal
- **Ator:** Estudante.
- **Objetivo:** registrar horas diárias e acompanhar meta, percentual e alerta de 90%.
- **Origem:** `CONTROLE DE HORAS`.
- **Pré-condições:** usuário autenticado; plano de estudo ativo (ou meta semanal informada); no histórico, cada semana já possui `metaSemanalSnapshot = 42h` (`PD-006`).
- **Fluxo principal:**
  1. Selecionar ano/semana; sistema sugere a meta semanal do plano vigente do usuário (ou o snapshot histórico de 42h em semanas importadas).
  2. Informar horas de segunda a domingo (`HH:mm` ou duração).
  3. Sistema calcula `horasCumpridas = Σ`, `percentual = cumpridas ÷ meta`, alerta `<90%`.
  4. Salvar; atualizar totais por ano e geral.
- **Alternativas/exceções:**
  - Valores negativos ou >24h/dia → 422 (proposto).
  - Meta semanal zero → percentual nulo, sem erro.
  - Snapshot histórico de metas diárias (50h em `B2:I2`) divergente de `I2` (42h) e da grade (67h) → exibir alerta; não alterar dados históricos (`PD-006`/`PD-007`).
- **Regras:** RN-CH-01..05.
- **Pós-condições:** semana persistida; total geral atualizado.
- **Critérios de aceite:** CA-M04-01 a CA-M04-04.

### UC-07 — Registrar simulado e resultados por disciplina
- **Ator:** Estudante.
- **Objetivo:** criar simulado, lançar resultados e obter em branco, rendimento, nível e totais.
- **Origem:** `AFERIÇÃO DE RENDIMENTO`.
- **Pré-condições:** disciplinas disponíveis (catálogo canônico ou texto livre na importação).
- **Fluxo principal:**
  1. Criar simulado (título, ordem, data opcional).
  2. Adicionar resultados por disciplina: total, certas, erradas.
  3. Sistema calcula em branco, rendimento e nível por linha.
  4. Sistema calcula totais do simulado e exibe resumo.
  5. Salvar.
- **Alternativas/exceções:**
  - Valores negativos, `certas + erradas > total` ou total = 0 sem disciplinas → 422/estado “Sem dados” conforme caso.
  - Mais de 20 disciplinas → 422 (limite do layout original).
  - Disciplina duplicada → 422 (proposto).
  - Exceção histórica `H11` (bloco 1, Raciocínio Lógico, 51%) → preservada na importação e sinalizada; não replicar em novos simulados até `PD-002`.
- **Regras:** RN-AF-01..05.
- **Pós-condições:** simulado e resultados persistidos; totais disponíveis.
- **Critérios de aceite:** CA-M05-01 a CA-M05-04.

### UC-08 — Consultar histórico e gráfico de simulados
- **Ator:** Estudante.
- **Objetivo:** visualizar simulados em ordem cronológica/lógica e rendimento por disciplina.
- **Origem:** aba 1 (17 simulados preenchidos, 27 gráficos com defeitos).
- **Pré-condições:** pelo menos um simulado cadastrado.
- **Fluxo principal:**
  1. Listar simulados com título, ordem, rendimento total e nível.
  2. Selecionar simulado; exibir tabela de disciplinas e gráfico de barras do rendimento por disciplina.
  3. Permitir comparação entre simulados (rendimento total).
- **Alternativas/exceções:**
  - Simulado sem resultados → estado vazio, sem gráfico.
  - Títulos duplicados/numeração inconsistente → usar ID interno e exibir ordem/título originais (`PD-005`).
- **Regras:** RN-AF-05, RN-AF-06, RN-AF-07.
- **Pós-condições:** nenhuma alteração de dados.
- **Critérios de aceite:** CA-M05-05; ordenação não depende da coluna A; todos os 17 simulados aparecem com totais corretos.

### UC-09 — Gerenciar materiais de estudo
- **Ator:** Estudante.
- **Objetivo:** manter catálogo de materiais (PDF, tipo, título, autor/professor, editora, ano).
- **Origem:** `MATERIAL DE ESTUDO` (1 registro).
- **Pré-condições:** nenhuma especial.
- **Fluxo principal:**
  1. Listar/pesquisar materiais.
  2. Criar/editar/excluir logicamente material.
  3. Sistema valida campos propostos e persiste.
- **Alternativas/exceções:**
  - Disciplina composta (`Português\nVariados: ...`) importada como texto original; edição pode separar disciplina/assunto somente após `PD-020`.
  - Tipo livre; sem lista fechada na planilha.
- **Regras:** RN-ME-01.
- **Pós-condições:** material persistido.
- **Critérios de aceite:** registro original preservado; busca por título/disciplina; sem campos calculados.

### UC-10 — Acompanhar progresso de leitura de PDFs
- **Ator:** Estudante.
- **Objetivo:** acompanhar total, lidos, pendentes, progresso e indicador “TOTAL QUE FALTAM”.
- **Origem:** `REVISÃO PDF PROJETO MISSÃO`.
- **Pré-condições:** nenhuma.
- **Fluxo principal:**
  1. Listar disciplinas com total de PDFs, lidos, `pendentesImportado` e `pendentes` calculados e progresso.
  2. Editar total/lidos/última leitura.
  3. Sistema calcula `pendentes = B − C`, progresso `C/B`; recalcula totais, **KPI legado** `1 − média(progresso)` = 56,94% e **indicador principal** “Pendentes reais” = `Σ(B − C)/ΣB` = 102/147 = 69,39% (`PD-017`).
  4. Exibir o indicador principal em destaque e o KPI legado rotulado como “TOTAL QUE FALTAM (fórmula legada)”; em Arquivologia, preservar `D13 = 0` como `pendentesImportado` e exibir `pendentes = 11` com alerta de divergência (`PD-018`).
- **Alternativas/exceções:**
  - `total=0` → progresso nulo, sem erro (proposto).
  - `lidos > total` → 422 (proposto).
  - Linha Arquivologia importada com `D13 = 0` divergente de `B − C = 11` → alerta visível; preservar o snapshot importado e usar o valor calculado para o indicador principal.
- **Regras:** RN-RP-01..03.
- **Pós-condições:** progresso persistido.
- **Critérios de aceite:** CA-M08-01 a CA-M08-03; `TE-15`..`TE-17`.

### UC-11 — Registrar análise de matérias
- **Ator:** Estudante.
- **Objetivo:** registrar análise de temas/disciplinas com datas, status, revisão e observações.
- **Origem:** `ANÁLISE DE MATÉRIAS` (3 registros).
- **Pré-condições:** nenhuma.
- **Fluxo principal:**
  1. Listar análises com filtros por disciplina/status.
  2. Criar/editar registro com PDF/tema, disciplina, datas, status, última revisão, observações.
  3. Sistema valida datas propostas e persiste texto livre.
- **Alternativas/exceções:**
  - `dataFim < dataInicio` → 422 (proposto).
  - Status fora de lista → aceito como texto até definição de taxonomia (`PD-020`).
- **Regras:** RN-AM-01.
- **Pós-condições:** análise persistida.
- **Critérios de aceite:** CA-M08-04.

### UC-12 — Consultar e manter Raio X PF
- **Ator:** Estudante.
- **Objetivo:** consultar snapshot de distribuição histórica de questões por disciplina/tópico; opcionalmente manter novo snapshot.
- **Origem:** `RAIO X PF` (10 blocos, 174 tópicos, 6.350 questões).
- **Pré-condições:** nenhuma para consulta.
- **Fluxo principal:**
  1. Selecionar snapshot; exibir tabela por disciplina com quantidade, percentual, acumulado e revisão.
  2. Exibir totais por disciplina e geral.
  3. Em modo de manutenção, criar novo snapshot ou ajustar item; sistema recalcula percentuais/acumulados se `PD-022` permitir, senão mantém snapshot estático.
- **Alternativas/exceções:**
  - Tópico sem quantidade (LP linha 74) → exibir alerta, não calcular acumulado.
  - Revisão textual (`Data mining 30/05`) → preservar como texto.
- **Regras:** RN-RX-01..04.
- **Pós-condições:** snapshot consultado/criado; original preservado.
- **Critérios de aceite:** CA-M07-01 a CA-M07-04.

### UC-13 — Registrar diário de aulas
- **Ator:** Estudante.
- **Objetivo:** registrar videoaulas, conclusão, questões, pontos líquidos e repo aula por data.
- **Origem:** `FINAL`.
- **Pré-condições:** nenhuma.
- **Fluxo principal:**
  1. Selecionar data; informar videoaula (horas), total (padrão 10), questões e pontos líquidos (`pontosLiquidos` manual opcional).
  2. Sistema deriva `concluído = (videoaula >= total)` e `repoAula = videoaula − total`.
  3. Se `questões = 0`, define automaticamente `pontosLiquidos = 0` (campo não editável); se `questões > 0`, aceita o valor manual opcional (positivo, zero ou negativo) sem tentar derivar fórmula (`PD-023`, opção A).
  4. Salvar; atualizar lista e totais.
- **Alternativas/exceções:**
  - Data duplicada → 409 (proposto).
  - `videoaula` fora de 0..24 → 422 (proposto).
  - `dia` importado com salto 55 → exibir valor original e data; não recalcular o dia.
- **Regras:** RN-AA-01..06.
- **Pós-condições:** registro persistido.
- **Critérios de aceite:** CA-M09-01 a CA-M09-04.

### UC-14 — Atualizar checklist de revisão de simulados
- **Ator:** Estudante.
- **Objetivo:** acompanhar tópicos de revisão por disciplina e atualizar status.
- **Origem:** `Revisão Simulados`.
- **Pré-condições:** checklist importado ou criado.
- **Fluxo principal:**
  1. Exibir blocos por disciplina com tópicos e status.
  2. Filtrar por pendentes/status (comparação exata do texto armazenado, sem remapear grafias).
  3. Editar status/observação de um item; o status é texto livre (até 60 caracteres) com sugestões (datalist) das grafias conhecidas; salvar.
  4. Exibir contagem total e por status, mantendo as 13 grafias importadas distintas (`Ok`/`OK`/`ok`, `Revisar > 100`/`Revisar > 50`, `ESTUDAR**`/`Estudar**` etc. — `PD-025`).
- **Alternativas/exceções:**
  - Novo status fora das sugestões → aceito como texto livre validado, sem bloqueio.
  - `CPC 16` → exibido exatamente como importado e sinalizado para revisão; não é remapeado nem contado como “concluído”.
- **Regras:** RN-AS-01..03.
- **Pós-condições:** status atualizado.
- **Critérios de aceite:** CA-M06-01 a CA-M06-03.

### UC-15 — Consultar dashboard e indicadores consolidados
- **Ator:** Estudante.
- **Objetivo:** visualizar indicadores consolidados com rastreabilidade da fórmula e avisos de definições pendentes.
- **Origem:** indicadores das abas 1, 3, 4, 5, 9 e 10.
- **Pré-condições:** dados existentes (importados ou cadastrados).
- **Fluxo principal:**
  1. Abrir dashboard; sistema carrega indicadores paginados/agregados.
  2. Exibir cartões: simulados (último rendimento/nível), meta semanal × carga da grade (42h snapshot × 67h com alerta), total de horas, PDFs (lidos 45, **Pendentes reais 102/147 = 69,39%** como principal e **KPI legado 56,94%** rotulado, alerta de `D13`), Raio X (total de questões 6.350), aulas (concluídas/questões/pontos líquidos).
  3. Cada cartão exibe fonte, `disponivel` e `dataReferencia`; quando aplicável, aviso informativo (decisões da Fase 0) ou “definição pendente PD-xxx” (pendências abertas).
- **Alternativas/exceções:**
  - Sem dados → estado vazio orientativo, sem erro.
  - Indicador dependente de decisão pendente → mostrar valor da fórmula original e aviso “definição pendente PD-xxx”.
- **Regras:** regras dos módulos de origem; RN-CT-01..04.
- **Pós-condições:** nenhuma alteração.
- **Critérios de aceite:** CA-M10-01 a CA-M10-03.

### UC-16 — Configurar estratégia de questões e ciclo de estudo
- **Ator:** Estudante.
- **Objetivo:** registrar versões da estratégia de distribuição de questões (grupos, ordem, dificuldade, ciclo).
- **Origem:** `PLANO DE ESTUDO` (`S33:S35`, `image2`, `image3`).
- **Pré-condições:** usuário autenticado; decisão `PD-008` (opção C) registrada na Fase 0 — estratégias versionadas, apenas uma ativa.
- **Fluxo principal:**
  1. Criar versão (nome, descrição, fonte, rótulo).
  2. Adicionar grupos e itens: disciplina, ordem global, quantidade de questões, dificuldade (I/II/III), posição no ciclo.
  3. Sistema calcula totais por grupo/geral e exibe o ciclo.
  4. Marcar uma versão como **ativa** (`POST /estrategias-questoes/{id}/ativar`): somente uma ativa por vez; a ativação de outra versão desativa a anterior de forma transacional (ou retorna `409 ESTRATEGIA_ATIVA_CONFLITO` em conflito de concorrência).
  5. Exibir as versões históricas rotuladas: “Estratégia PF — imagem 2” (120 questões, 10 disciplinas, 3 grupos) e “Estratégia por dificuldade — imagem 3” (108 questões, 5 disciplinas, ciclo), sem mesclagem.
- **Alternativas/exceções:**
  - Quantidades divergentes entre versões → armazenar separadamente e exibir alerta informativo; nunca mesclar.
  - Blocos de foco (`PD-009`, opção C): N itens independentes (3 `POSICAO` + 4 `DISCIPLINA_PRIORIZADA`), sem inferir vínculo obrigatório com a grade.
  - Planejamento visual por imagens (`image4`/`image5`) → não estruturado até `PD-010`.
- **Regras:** RN-PE-05..08.
- **Pós-condições:** versão disponível para planejamento/dashboard.
- **Critérios de aceite:** CA-M03-03, CA-M03-04.

### UC-17 — Autenticar-se e gerenciar conta (SaaS)
- **Ator:** Visitante (cadastro/login) ou Estudante autenticado (sessão/logout).
- **Objetivo:** criar conta local com confirmação de e-mail por OTP, entrar com `userName`/e-mail e senha ou com Google/Apple, renovar sessão e sair com segurança, garantindo isolamento por usuário.
- **Origem:** transversal (não existe na planilha; decisão `PD-028`, opções B + C).
- **Pré-condições:** nenhuma para cadastro/login; para logout/refresh, sessão ou refresh token válido.
- **Fluxo principal (cadastro local + OTP):**
  1. Visitante informa `nome`, `userName`, `email`, `password` e aceite LGPD (`POST /api/v1/auth/register`); sistema valida formato/força e unicidade.
  2. Sistema cria usuário com `status = PENDENTE` e `emailConfirmed = false`, gera OTP de 6 dígitos (hash em `email_verification_codes`, validade de 15 min, máx. 5 tentativas) e envia por e-mail transacional; responde `201`.
  3. Visitante informa e-mail e código (`POST /api/v1/auth/verify-email`); sistema valida e, no sucesso, ativa a conta (`ATIVO`, `emailConfirmed = true`) e devolve `accessToken` + `refreshToken`.
- **Fluxo principal (login local):**
  1. Estudante informa `login` (`userName` ou `email`) e senha (`POST /api/v1/auth/login`).
  2. Sistema valida credenciais e `emailConfirmed`; no sucesso emite `accessToken` (JWT, 1h) + `refreshToken` (hash persistido, rotação) e dados do usuário.
  3. Cliente usa `Authorization: Bearer <accessToken>` em todos os endpoints de negócio; ao expirar, chama `POST /api/v1/auth/refresh` (rotação) e, no logout, `POST /api/v1/auth/logout` revoga o refresh token.
- **Fluxo principal (login social):**
  1. Estudante escolhe “Entrar com Google” (`POST /api/v1/auth/external/google` com `idToken`) ou “Entrar com Apple” (`POST /api/v1/auth/external/apple` com `identityToken` e `nome`).
  2. Sistema valida o token com o provedor (OIDC/JWKS), cria ou vincula a conta (`emailConfirmed = true`, `status = ATIVO`), registra vínculo em `usuarios_logins_externos` e emite tokens.
- **Alternativas/exceções:**
  - Senha fraca, campos inválidos ou `aceiteLgpd = false` → 400 `VALIDACAO_INVALIDA`.
  - `email` ou `userName` já usados → 409 `EMAIL_JA_CADASTRADO` / `USERNAME_JA_UTILIZADO`.
  - Login local com e-mail não confirmado → 403 `EMAIL_NOT_CONFIRMED`; frontend redireciona à tela de OTP (com reenvio, cooldown de 60 s, `429 RATE_LIMIT_EXCEEDED`).
  - Código OTP inválido/expirado/tentativas excedidas → 409 `CODIGO_OTP_INVALIDO` / `CODIGO_OTP_EXPIRADO` / `CODIGO_OTP_TENTATIVAS_EXCEDIDAS`; após 5 tentativas o código é invalidado e exige reenvio.
  - Credenciais inválidas → 401 `CREDENCIAIS_INVALIDAS` (mensagem genérica); conta `BLOQUEADO` → 403 `CONTA_BLOQUEADA`.
  - Token social inválido/expirado → 401 `TOKEN_EXTERNO_INVALIDO`; e-mail *private relay* da Apple é aceito como identidade válida.
  - Refresh token expirado/revogado/reutilizado → 401 `NAO_AUTENTICADO`; reutilização de token rotacionado revoga a família.
  - Acesso a recurso de outro usuário → 404 `RECURSO_NAO_ENCONTRADO` (nunca revelar existência).
- **Regras:** `RN-CT-04` (decisões transversais), `CONTRATOS-API-AUTH.md` §1–§5.
- **Pós-condições:** conta criada/ativada, sessão emitida/renovada/revogada; nenhum dado cruza usuários.
- **Critérios de aceite:** `TE-33` (cadastro/OTP/reenvio), `TE-34` (login local), `TE-35` (Google/Apple), `TE-36` (refresh/logout), `TE-37` (isolamento multi-tenant); LGPD: consentimento registrado e exclusão/anonimização de conta prevista.

---

## 4. Matriz caso de uso → API → testes

| UC | Endpoints principais (`CONTRATOS-API.md` / `CONTRATOS-API-AUTH.md`) | Testes (`PLANO-DE-TESTES-EQUIVALENCIA.md`) |
|---|---|---|
| UC-01 | `POST /api/v1/importacoes/excel` (hash existente → `200` job existente), `GET /api/v1/importacoes/{id}`, `POST /api/v1/importacoes/{id}/confirmar`, `GET /api/v1/importacoes/{id}/alertas` | TE-22 a TE-25 |
| UC-02 | `/api/v1/disciplinas`, `/api/v1/topicos`, fila de revisão de aliases (`GET/POST /api/v1/disciplinas/aliases...`) | TE-08 |
| UC-03 | `PUT /api/v1/topicos/{id}/desempenho` | TE-08, TE-09 |
| UC-04 | `PUT /api/v1/topicos/{id}/revisoes` | TE-10 |
| UC-05 | `/api/v1/planos-estudo`, `/blocos`, `/blocos-foco`, `/metas-diarias` | TE-06, TE-11 |
| UC-06 | `/api/v1/controle-horas/semanas`, `/resumo` | TE-11 a TE-14 |
| UC-07 | `/api/v1/simulados`, `/resultados` | TE-01 a TE-05 |
| UC-08 | `GET /api/v1/simulados`, `GET /api/v1/simulados/{id}` | TE-05 |
| UC-09 | `/api/v1/materiais-estudo` | TE-26 |
| UC-10 | `/api/v1/progresso-pdfs`, `/resumo` | TE-15 a TE-17 |
| UC-11 | `/api/v1/analises-materias` | TE-27 |
| UC-12 | `/api/v1/raio-x-pf/snapshots` | TE-18 a TE-21 |
| UC-13 | `/api/v1/registros-aula` | TE-28 a TE-30 |
| UC-14 | `/api/v1/checklists-revisao-simulado`, `/itens/{id}` | TE-31 |
| UC-15 | `/api/v1/dashboard/resumo` | TE-32 |
| UC-16 | `/api/v1/estrategias-questoes`, `/ativar` | TE-07 |
| UC-17 | `POST /api/v1/auth/register`, `/verify-email`, `/resend-verification-code`, `/login`, `/external/google`, `/external/apple`, `/refresh`, `/logout` | TE-33 a TE-38 |

**Isolamento multi-tenant:** todos os endpoints de UC-01..UC-16 exigem `Authorization: Bearer <accessToken>` e filtram por `usuario_id` extraído do token; o comportamento é verificado por `TE-37`.
