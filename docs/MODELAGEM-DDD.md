# Modelagem DDD

**Sistema:** Alto Desempenho Concursos (`StudySystem`)  
**Base:** regras e dados de `docs/PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx`  
**Documentos relacionados:** `REGRAS-DE-NEGOCIO.md`, `ESPECIFICACAO-FUNCIONAL.md`, `MODELO-DE-DADOS.md`, `ARQUITETURA-TECNICA.md`, `CONTRATOS-API-AUTH.md`  
**Fase 0 (21/12/2026):** modelagem atualizada com as 13 decisões — `IdentidadeAcesso` deixa de ser futuro (`PD-028`), todo aggregate recebe o tenant `UsuarioId`, estratégias são versionadas (`PD-008`), blocos de foco são N itens independentes (`PD-009`), status permanecem texto validado (`PD-012`, `PD-025`), pontos líquidos são manuais (`PD-023`), PDFs expõem os dois indicadores (`PD-017`/`PD-018`) e a importação é idempotente por hash por usuário (`PD-030`).

---

## 1. Visão do domínio

O domínio não é “planilhas de estudo”, e sim o **ciclo de preparação para concursos**: planejar a semana e a estratégia de questões, executar o estudo (horas, tópicos, aulas), avaliar o desempenho (simulados, revisão de simulados, Raio X) e acompanhar materiais/leitura. A planilha é uma implementação manual e fragmentada desse ciclo; cada aba pode ser uma visão, um registro ou um processo composto — e não uma entidade automática.

### 1.1 Subdomínios

| Subdomínio | Tipo | Justificativa | Contextos |
|---|---|---|---|
| Planejamento de Estudos | **Core** | Define grade, metas, blocos de foco e estratégia de distribuição de questões; é onde o estudante decide o que fazer. | `Planejamento` |
| Acompanhamento da Execução | **Core** | Registra horas, desempenho em tópicos, revisões e aulas; mede o que realmente foi feito. | `Acompanhamento` |
| Avaliação de Desempenho | **Core** | Simulados, níveis, rendimento e checklist de revisão; fecha o ciclo de feedback. | `Avaliação` |
| Conteúdo Programático e Raio X | Supporting | Catálogo de disciplinas/tópicos e distribuição histórica de questões; alimenta os demais contextos. | `ConteudoProgramatico` |
| Materiais e Leitura | Supporting | Catálogo de materiais, progresso de PDFs e análise de matérias; apoia o estudo, mas não é o núcleo do ciclo. | `MateriaisLeitura` |
| Importação do Legado | Generic/Supporting | Traduz a planilha histórica para o domínio; não contém regra de negócio própria além de mapeamento e alertas. | `Importacao` |
| Identidade e Acesso | Generic | Não evidenciado na planilha; decidido em `PD-028` (opções B + C): SaaS multiusuário, login local + OTP de 6 dígitos + Google/Apple, isolamento por `usuario_id` e LGPD. | `IdentidadeAcesso` |

**Core Domain:** o conjunto `Planejamento → Acompanhamento → Avaliação`. A fidelidade maior deve estar nesses três contextos.

---

## 2. Bounded contexts

| Contexto | Responsabilidade | Abas de origem | Aggregates (roots) | Não pertence ao contexto |
|---|---|---|---|---|
| `Planejamento` | Grade semanal, metas de horas, blocos de foco, estratégia de questões e ciclo | `PLANO DE ESTUDO`; imagens da aba 8 | `PlanoEstudoSemanal`, `EstrategiaQuestoes` | Dados históricos de horas/simulados; catálogo canônico de disciplinas |
| `Acompanhamento` | Registro de horas por semana, desempenho em tópicos, marcas de revisão e diário de aulas | `CONTROLE DE HORAS`, `GERENCIAMENTO` (parte), `FINAL` | `RegistroHorasSemanal`, `DesempenhoTopico`, `RegistroAula` | Metas (vêm de Planejamento como snapshot); catálogo de tópicos |
| `Avaliação` | Simulados, resultados por disciplina, níveis e checklist de revisão de simulados | `AFERIÇÃO DE RENDIMENTO`, `Revisão Simulados` | `Simulado`, `ChecklistRevisaoSimulado` | Conteúdo programático (referencia disciplina); horas de estudo |
| `ConteudoProgramatico` | Catálogo canônico de disciplinas e tópicos, aliases e snapshots do Raio X PF | `RAIO X PF`, `PLANO DE ESTUDO` (`Q3:S13`), nomes das demais abas | `Disciplina`, `TopicoProgramatico`, `SnapshotRaioX` | Desempenho e status de estudo (estão em Acompanhamento) |
| `MateriaisLeitura` | Materiais de estudo, progresso de leitura de PDFs e análise de matérias | `MATERIAL DE ESTUDO`, `REVISÃO PDF PROJETO MISSÃO`, `ANÁLISE DE MATÉRIAS` | `MaterialEstudo`, `ProgressoLeituraPDF`, `AnaliseMateria` | Simulados e controle de horas |
| `Importacao` | Receber o `.xlsx`, gerar staging, alertas e promover dados via ACL | Todas | `ImportacaoExcel` | Regras de cálculo dos contextos de destino |
| `IdentidadeAcesso` | Cadastro, confirmação de e-mail por OTP, login local e social (Google/Apple), sessão JWT + refresh token rotativo, logout e bloqueio; fonte do tenant (`UsuarioId`) | Transversal (não existe na planilha) | `Usuario` (com `CodigoVerificacaoEmail`, `RefreshToken`, `VinculoLoginExterno`) | Regras de negócio dos demais contextos; dados de estudo de terceiros |

**Multi-tenancy (`PD-028`):** todos os aggregates de domínio dos contextos acima pertencem a um único `UsuarioId` (tenant). O `UsuarioId` é obtido exclusivamente do token autenticado, é coluna obrigatória em todas as tabelas de domínio (Global Query Filter + RLS) e participa das unicidades de negócio (ex.: `(usuario_id, hash_sha256)` na importação; nome de disciplina único por usuário). O contexto `IdentidadeAcesso` é a origem da identidade e não é acessado diretamente pelos demais contextos, que recebem apenas `UsuarioId` como Published Language.

---

## 3. Linguagem ubíqua

| Termo | Definição no domínio | Origem / observação |
|---|---|---|
| Disciplina | Unidade curricular canônica (ex.: Língua Portuguesa, Contabilidade Geral). “Matéria” é usado como sinônimo legado. | Abas 1, 2, 3, 5, 9, 11; normalização em `PD-027` |
| Matéria | Sinônimo legado de disciplina; também usado como nome do bloco no `GERENCIAMENTO`. | Não criar entidade separada; mapear para `Disciplina` |
| Tópico / Assunto | Subdivisão de uma disciplina para estudo/revisão. | Abas 3, 9, 11; `Assunto` aparece em observações e títulos |
| Simulado | Avaliação prática composta por resultados de disciplinas, com totais e nível. | Aba 1 |
| Bloco de simulado | Conjunto de até 20 resultados de disciplinas + total. | Aba 1; no sistema, o próprio `Simulado` |
| Aferição de Rendimento | Processo de medir certas/erradas/em branco e classificar o desempenho. | Aba 1 |
| Em branco | Questões não respondidas; na Aferição, calculada como total − certas − erradas. | Aba 1; não confundir com “brancas” do Gerenciamento, que é entrada independente |
| Certas / Erradas / Brancas | Contagens de questões no Gerenciamento de tópicos. | Aba 3; colunas `C`, `E`, `F`, `G` no layout |
| Rendimento | Razão certas ÷ total de questões (0 a 1; exibida em %). | Abas 1 e 3 |
| Nível | Classificação textual `"1"`, `"2"`, `"3"` do rendimento de simulado; legenda pendente. | Aba 1; `PD-001` |
| Plano de Estudo Semanal | Grade de blocos por dia/hora com metas de carga horária. | Aba 2 |
| Bloco Horário / Faixa Horária | Intervalo de uma hora na grade com uma atividade. | Aba 2 |
| Meta diária / Meta semanal | Horas planejadas por dia e soma semanal. Em novos planos, `metaSemanal = Σ metas diárias` (consistência estrutural); no histórico importado, preserva-se o snapshot de 42h (`N25`) e o snapshot de 50h (`B2:I2` da aba 4) com alerta de divergência frente à grade de 67h e a `I2` (42h). | Aba 2/4; `PD-006`/`PD-007` **decididas** |
| Carga da grade | Soma das durações das atividades de estudo da grade (67h no plano importado, excluindo almoço). | Derivada da aba 2 |
| Estratégia de Questões | Distribuição planejada de questões por disciplina, grupo, ordem, dificuldade e ciclo; **versionada**, com no máximo uma versão ativa por usuário (`image2` 120q/10 disciplinas e `image3` 108q/5 disciplinas importadas e rotuladas sem mesclagem). | Imagens da aba 2; `PD-008` **decidida** (opção C) |
| Grupo | Agrupamento de disciplinas na estratégia (Grupo 1, 2, 3). | `image2` |
| Ciclo de Estudo | Sequência cíclica de disciplinas (Contabilidade → Estatística → Português → Informática → RLM). | `image3` |
| Dificuldade | Grau I (fácil), II (médio), III (difícil) atribuído a uma disciplina na estratégia. | `image3` |
| Tópico em Gerenciamento | Registro de estudo do tópico: `status_texto` livre validado (até 60 caracteres, com sugestões na UI), questões, rendimento e revisões. | Aba 3; `PD-012` **decidida** (opção A evoluível) |
| Revisão 1ª..5ª | Marca de revisão do tópico, sem semântica de data definida. | Aba 3; `PD-014` |
| Registro de Horas Semanal | Semana de controle com horas de segunda a domingo, meta e percentual. | Aba 4 |
| Horas Cumpridas | Soma das horas diárias de uma semana. | Aba 4 (`J`) |
| Percentual de Cumprimento | Horas cumpridas ÷ meta semanal. | Aba 4 (`K`) |
| Alerta de Meta | Sinalização quando percentual < 90%. | Aba 4 (CF) |
| Raio X PF | Snapshot da distribuição histórica de questões por tópico/disciplina. | Aba 9; não é previsão |
| Incidência | Quantidade e percentual de questões de um tópico no snapshot. | Aba 9 |
| Percentual Acumulado | Soma bruta das quantidades até a linha ÷ total da disciplina, arredondada a 2 casas. | Aba 9 |
| Material de Estudo | Recurso de estudo (PDF, aula etc.) com tipo, título, autor/professor, editora, ano. | Aba 6 |
| Leitura de PDF | Progresso de leitura de PDFs por disciplina: total, lidos, pendentes, progresso. | Aba 5 |
| Total que Faltam (KPI legado) | Indicador `1 − média simples dos progressos` = 56,94%, mantido e rotulado como legado. | Aba 5 (`G2`); `PD-017` **decidida** (opção A) |
| Pendentes reais | Indicador principal/ponderado `Σ(B − C) / ΣB` = 102/147 = **69,39%**. | Aba 5; `PD-017` **decidida** |
| Pendentes importado × calculado | `PendentesImportado` é o valor fiel do arquivo (`D13 = 0` em Arquivologia); `Pendentes = TotalPDFs − Lidos` é calculado (11) e a divergência gera alerta. | Aba 5; `PD-018` **decidida** (opção C) |
| Análise de Matéria | Registro de análise de um tema/disciplina com datas, status, revisão e observações. | Aba 7 |
| Diário de Aulas | Registro diário de videoaula, conclusão, questões, pontos líquidos e repo aula. | Aba 10 |
| Videoaula / Video Aula | Horas de videoaula assistidas no dia. | Aba 10 (`A`) |
| Concluído | Estado derivado de `videoaula >= total` (inferido). | Aba 10 (`B`) |
| Repo Aula | `videoaula − total` enquanto preenchido; negativo = déficit. | Aba 10 (`H`); nome sugestivo, regra aritmética |
| Pontos Líquidos | Campo **manual opcional** quando `Questões > 0` (aceita positivo, zero ou negativo, ex.: 14, -4, -6); automático `0` apenas quando `Questões = 0`; sem fórmula automática. | Aba 10 (`G`); `PD-023` **decidida** (opção A) |
| Checklist de Revisão de Simulados | Lista de tópicos por disciplina com status livre de revisão. | Aba 11 |
| Importação | Processo de carga do Excel histórico com cache como baseline, recálculo validado, alertas e idempotência por hash SHA-256 **por usuário** (mesmo hash retorna o job existente). | Transversal; `PD-030` **decidida** (opção A) |
| Alias / Fila de revisão de aliases | Correspondência explícita entre grafia legada e disciplina canônica; divergências não reconhecidas vão para fila de revisão na importação. | `PD-027` **decidida** (opção A) |
| Usuário (tenant) | Conta autenticada dona de todos os dados de estudo; `UsuarioId` isola leitura/escrita. | `PD-028` **decidida** (opções B + C) |
| OTP | Código numérico de 6 dígitos enviado por e-mail para confirmar a conta (15 min, 5 tentativas, cooldown de 60 s). | `CONTRATOS-API-AUTH.md` |
| Login social | Autenticação via Google ou Apple (OAuth 2.0/OIDC), com criação ou vínculo de conta. | `CONTRATOS-API-AUTH.md` |
| PWA instalável (sem escrita offline) | Shell e estáticos em cache; operações de escrita exigem conexão com a API. | `PD-029` **decidida** (opção A) |

---

## 4. Context Map

```mermaid
flowchart LR
    ID[IdentidadeAcesso\nUsuarioId / tenant] -->|Published Language\nUsuarioId| IMP
    ID -->|UsuarioId| CAT
    ID -->|UsuarioId| PLN
    ID -->|UsuarioId| ACOMP
    ID -->|UsuarioId| AVAL
    ID -->|UsuarioId| MAT
    ID -->|UsuarioId| DASH

    IMP[Importacao\nACL / staging] -->|publica dados traduzidos| CAT
    IMP -->|publica dados traduzidos| PLN[Planejamento]
    IMP -->|publica dados traduzidos| ACOMP[Acompanhamento]
    IMP -->|publica dados traduzidos| AVAL[Avaliacao]
    IMP -->|publica dados traduzidos| MAT[MateriaisLeitura]

    CAT -->|DisciplinaId / TopicoId\nPublished Language| PLN
    CAT -->|DisciplinaId / TopicoId| ACOMP
    CAT -->|DisciplinaId| AVAL
    CAT -->|DisciplinaId / alias| MAT

    PLN -->|MetaSemanal snapshot\nEstrategia ativa| ACOMP
    ACOMP -->|indicadores de execucao| DASH[Dashboard / Read Models]
    AVAL -->|indicadores de simulados| DASH
    MAT -->|indicadores de leitura| DASH
    CAT -->|snapshot Raio X| DASH
```

**Padrões:**

- `ConteudoProgramatico` é **upstream** dos demais contextos; publica uma linguagem de IDs canônicos e aliases (`PD-027`). Os contextos não compartilham tabelas de disciplina diretamente; referenciam `DisciplinaId`/`TopicoId`.
- `Planejamento` fornece a meta semanal e a estratégia ativa para `Acompanhamento`/dashboard como **snapshot** (mudanças posteriores no plano não reescrevem semanas históricas).
- `Importacao` atua como **camada anticorrupção (ACL)**: nomes sujos, células mescladas, fórmulas e anomalias ficam no staging/mapeamento; o domínio recebe dados limpos e alertas.
- `Dashboard` é um **read model** transversal, não um bounded context de domínio; não altera regras.
- `IdentidadeAcesso` (`PD-028` decidida) é um contexto genérico upstream que publica `UsuarioId` (tenant) para todos os demais contextos e para o dashboard; a autenticação emite o `UsuarioId` no token, e cada contexto aplica isolamento obrigatório por `UsuarioId` (Global Query Filter + RLS).
- `Importacao` mantém a **fila de revisão de aliases** (`PD-027`) como saída para o `ConteudoProgramatico`: divergências de grafia não reconhecidas pelo catálogo canônico + aliases não bloqueiam a importação e ficam pendentes de decisão do usuário.
- `Planejamento` publica a **versão ativa** da estratégia (`PD-008`) e a meta semanal; snapshots históricos (`PD-006`/`PD-007`) nunca são reescritos por mudanças posteriores de plano.

---

## 5. Modelo tático por contexto

> **Convenção de tenant (`PD-028`):** todo aggregate root abaixo possui `UsuarioId` (obrigatório, imutável após a criação), e todos os repositórios e domain services operam no escopo do usuário autenticado. Referências entre aggregates de contextos diferentes usam IDs públicos (ex.: `DisciplinaId`); quando um registro histórico não tem correspondência canônica, mantém-se o campo de texto original (`DisciplinaTexto`) e/ou alias.

### 5.1 Contexto `ConteudoProgramatico`

**Aggregate `Disciplina` (root)**
- Atributos: `DisciplinaId`, `Nome`, `NomeNormalizado`, `Sigla` (opcional), `OrdemEstrategia` (1..10), `Ativo`.
- Aliases: `DisciplinaAlias` (`Alias`, `AliasNormalizado`, `Origem`, `ConfirmadoPorUsuario`) — concilia grafias legadas (`PD-027`, opção A).
- Catálogo canônico inicial por usuário: 10 disciplinas (`LP`, `NDA`, `NDC`, `NDP`, `NDPP`, `LE`, `EST`, `RLM`, `INF`, `CG`) com aliases explícitos (`LP`, `NDA`, `NDC`, `NDP`, `NDPP`, `LE`, `EST`, `RLM`, `INF`, `CG`), criado/atualizado na transação de confirmação da importação.
- Fila de revisão: `AliasPendente` (`TextoOriginal`, `TextoNormalizado`, `AbaOrigem`, `CelulaOrigem`, `DisciplinaSugeridaId?`, `Status`: `PENDENTE`/`CONFIRMADO`/`IGNORADO`) — divergências não reconhecidas automaticamente vão para revisão do usuário, preservando o texto original.
- Invariantes: `Nome` não vazio; `NomeNormalizado` único entre disciplinas ativas do mesmo `UsuarioId`; `AliasNormalizado` único por usuário; `OrdemEstrategia` única quando informada (proposto); não excluir fisicamente disciplina com histórico (soft delete).
- Observação: “matéria” e “disciplina” convergem para esta entidade; `Sigla` só é preenchida quando a fonte a define. A normalização (caixa/acento/espaço) é usada apenas para comparação; o texto original nunca é sobrescrito.

**Aggregate `TopicoProgramatico` (root)**
- Atributos: `TopicoId`, `DisciplinaId`, `Nome`, `NomeNormalizado`, `Ordem`, `Ativo`.
- Invariantes: nome não vazio; ordem > 0; unicidade de `NomeNormalizado` por disciplina (proposto); pertence a uma disciplina existente.
- Motivo para ser root separado: o catálogo pode ter centenas de tópicos e é editado individualmente; evita carregar uma coleção gigante em `Disciplina`.

**Aggregate `SnapshotRaioX` (root)**
- Entidade `ItemRaioX`: `Ordem`, `TopicoId` (opcional), `TopicoTexto`, `Quantidade` (nullable), `Percentual` (decimal 0..1, 2 casas), `PercentualAcumulado` (nullable), `RevisaoTexto`, `RevisaoData` (nullable).
- Value Objects: `PercentualIncidencia`, `PercentualAcumulado`, `QuantidadeQuestoes`, `RevisaoConteudo`.
- Invariantes: snapshot não vazio; `Quantidade ≥ 0` quando presente; `Percentual` entre 0 e 1; se `Quantidade` presente, `Percentual` = arredondar(quantidade / total da disciplina, 2); acumulado = arredondar(soma bruta / total, 2) (quando recalculável); itens sem quantidade permitidos com alerta (`PD-021`).
- Serviço de domínio: `CalculadoraIncidenciaRaioX`.
- Observação: valores históricos são snapshot estático; recálculo dinâmico depende de `PD-022`.

**Repositórios:** `IDisciplinaRepository`, `ITopicoProgramaticoRepository`, `ISnapshotRaioXRepository`.

---

### 5.2 Contexto `Planejamento`

**Aggregate `PlanoEstudoSemanal` (root)**
- Entidades: `BlocoHorario` (`DiaSemana`, `HoraInicio`, `HoraFim`, `TipoAtividade`, `DisciplinaId?`, `Descricao`, `Ordem`); `BlocoFoco` (`ItemFoco` independente — `Origem` = `POSICAO` | `DISCIPLINA_PRIORIZADA`, `Ordem`, `DisciplinaTexto`, `Carga`, `QuantidadeBlocos`, `DuracaoBloco`, `DisciplinaId?` opcional; `PD-009` opção C). No histórico, `H26:J33` produz 7 itens: 3 `POSICAO` + 4 `DISCIPLINA_PRIORIZADA` (Contabilidade 2h30/3×50min; Português 2h/3×40min; Informática 1h30/3×30min; RLM 1h30/3×30min).
- Value Objects: `DiaSemana` (1..7), `FaixaHoraria` (`Inicio < Fim`), `TipoAtividade` (`REVISAO`, `DISCIPLINA`, `ALMOCO`, `SIMULADO`, `CORRECAO`, `REDACAO`, `OUTRO`), `MetaHorasDia`, `CargaHoraria`, `MetaSemanal`.
- Invariantes:
  - um bloco pertence a um único dia; `HoraInicio < HoraFim` (evidenciado pela grade);
  - em **novos planos**, `MetaSemanal = Σ MetaHorasDia` dos 7 dias (consistência estrutural) e a meta é própria do plano, devendo estar alinhada à grade quando publicada (`PD-006` opção C, `PD-007` opções A + B);
  - em **planos históricos importados**, `MetaSemanalSnapshot` preserva 42h (`N25`) — e o snapshot diário de 50h (`B2:I2`) é preservado como atributo histórico — com **alertas informativos** de divergência frente a `CargaGrade` (67h) e a `I2` (42h), sem recálculo;
  - `CargaGrade = Σ durações dos blocos exceto ALMOCO` (derivada; 67h no plano importado);
  - sobreposição de blocos no mesmo dia é rejeitada (proposto, não evidenciado);
  - os itens de foco (`H26:N28` e `H30:J33`) são preservados como registros independentes (`ItemFoco`/`BlocoFoco`): não inferir vínculo entre as 4 disciplinas e as 3 posições nem com a grade (`PD-009`, opção C).
- Serviço de domínio: `CalculadoraCargaHoraria`.
- Repositório: `IPlanoEstudoSemanalRepository`.

**Aggregate `EstrategiaQuestoes` (root)**
- Entidades: `GrupoEstrategia` (`Numero`, `Nome`, `TotalQuestoes`), `ItemEstrategia` (`DisciplinaId?`, `DisciplinaTexto`, `OrdemGlobal`, `QuantidadeQuestoes`, `Dificuldade?`, `NoCiclo`, `OrdemCiclo`).
- Value Objects: `Dificuldade` (`I`, `II`, `III`), `QuantidadeQuestoes`, `CicloEstudo`.
- Invariantes: quantidades ≥ 0; ordem global única quando informada (proposto); totais por grupo/geral derivados; versões (`image2` 120q/10 disciplinas × `image3` 108q/5 disciplinas) são armazenadas separadamente, rotuladas e **nunca mescladas** (`PD-008`, opção C).
- Regra de transição (decidida): **apenas uma versão ativa por vez** por usuário; ativar uma versão desativa a anterior na mesma transação; o histórico de versões permanece consultável; indicadores/dashboard consomem somente a versão ativa.
- Serviço de domínio: `CalculadoraEstrategiaQuestoes`.
- Repositório: `IEstrategiaQuestoesRepository`.

**Fora do modelo até decisão:** `PlanejamentoMatérias` (imagens 4/5) não vira agregado; é anexo visual/planejamento não estruturado (`PD-010`).

---

### 5.3 Contexto `Acompanhamento`

**Aggregate `RegistroHorasSemanal` (root)**
- Entidades: `RegistroHorasDia` (`DiaSemana`, `Duracao`).
- Value Objects: `PeriodoSemana` (rótulo original, ano, início/fim quando deriváveis), `DuracaoEstudo` (segundos/minutos, nunca hora do relógio), `MetaSemanalSnapshot`, `PercentualCumprimento`, `AlertaMeta`.
- Invariantes: 7 dias por semana (0..7 preenchidos, ausência = zero); `Duracao ≥ 0` (proposto); `HorasCumpridas = Σ`; `Percentual = HorasCumpridas ÷ Meta` (nulo se meta = 0); `AlertaMeta = Percentual < 0,90`.
- Semana histórica: meta snapshot = 42h; se a meta do plano mudar depois, o histórico não muda.
- Serviço de domínio: `CalculadoraControleHoras`.
- Repositório: `IRegistroHorasSemanalRepository`.

**Aggregate `DesempenhoTopico` (root)**
- Identidade: `DesempenhoTopicoId`, referências `TopicoId`, `DisciplinaId`.
- Atributos: `StatusTexto` (`PD-012`, opção A evoluível — texto livre com tamanho validado, até 60 caracteres, e sugestões na UI; evolução futura para enum configurável por usuário no SaaS), `TotalQuestoes`, `Certas`, `Erradas`, `Brancas` (entradas independentes, como na aba 3), `Rendimento` (derivado), `MarcasRevisao` (coleção de `MarcaRevisao` 1..5).
- Value Objects: `ContagemQuestoes`, `Rendimento`, `StatusTopico` (value object de texto não vazio, ≤ 60 caracteres, sem enum fechado no MVP), `MarcaRevisao` (`Numero`, `Concluida`, `Data?`).
- Invariantes: contagens inteiras ≥ 0; `Rendimento = Certas ÷ Total` (nulo se total = 0); no máximo 5 marcas, números únicos 1..5; `Brancas` não é calculada por subtração neste contexto (diferença importante em relação a Simulado).
- Serviço de domínio: `CalculadoraDesempenhoTopico`; `AvaliadorAlertaRendimento` (ativo somente se `PD-013` confirmar).
- Repositório: `IDesempenhoTopicoRepository`.

**Aggregate `RegistroAula` (root)**
- Atributos: `RegistroAulaId`, `Data`, `DiaOriginal` (rótulo importado), `VideoAula` (duração), `TotalAula` (padrão 10h), `Concluido` (derivado), `Questoes` (nullable), `PontosLiquidos` (nullable), `RepoAula` (derivado quando ativo), `HorasLiquidas` (nullable), `HorasEstudadas` (nullable).
- Value Objects: `DuracaoAula`, `TotalAula`, `PontosLiquidos`, `RepoAula`, `DiaAula`.
- Invariantes: data única por usuário (proposto); `VideoAula ≥ 0`; `TotalAula > 0`; `Concluido = VideoAula >= TotalAula` (inferido); `RepoAula = VideoAula − TotalAula`; `Questoes = 0 → PontosLiquidos = 0` automático (não editável); para `Questoes > 0`, `PontosLiquidos` é **campo manual opcional** (positivo, zero ou negativo), sem fórmula automática, preservando os 18 pares históricos (`F > 0`) — `PD-023`, opção A; `HorasLiquidas`/`HorasEstudadas` opcionais sem cálculo até `PD-024`.
- Serviço de domínio: `CalculadoraRegistroAula`.
- Repositório: `IRegistroAulaRepository`.

---

### 5.4 Contexto `Avaliação`

**Aggregate `Simulado` (root)**
- Entidades: `ResultadoDisciplina` (`Ordem`, `DisciplinaId?`, `DisciplinaTexto`, `TotalQuestoes`, `Certas`, `Erradas`, `EmBranco`, `Rendimento`, `Nivel`).
- Value Objects: `TituloSimulado`, `Percentual`, `NivelDesempenho` (`1`, `2`, `3`), `TotalSimulado`, `ExcecaoLimiteNivel` (para preservar `H11` com 51%, se `PD-002` mantiver).
- Invariantes (evidenciadas):
  - `EmBranco = TotalQuestoes − Certas − Erradas` por linha e no total;
  - `Rendimento = Certas ÷ TotalQuestoes` por linha e no total;
  - `Nivel = "3"` se `Rendimento >= 80%`, `"1"` se `Rendimento < 50%` (ou `< 51%` na exceção histórica), senão `"2"`;
  - totais `Σ Total`, `Σ Certas`, `Σ Erradas`; `Rendimento total = Σ Certas ÷ Σ Total`; `Nível total` pela mesma regra;
  - até 20 resultados por simulado (limite do layout; proposto manter).
- Invariantes propostas: contagens inteiras ≥ 0; `Certas + Erradas ≤ TotalQuestoes`; uma disciplina por linha; título não vazio.
- Serviço de domínio: `CalculadoraRendimentoSimulado`.
- Repositório: `ISimuladoRepository`.

**Aggregate `ChecklistRevisaoSimulado` (root)**
- Entidades: `ItemRevisaoSimulado` (`Ordem`, `DisciplinaId?`, `DisciplinaTexto`, `TopicoTexto`, `StatusTexto`, `Observacao`).
- Value Objects: `StatusRevisaoTexto` (texto livre com tamanho validado, até 60 caracteres, com sugestões (datalist) das grafias conhecidas; sem enum fechado), `ObservacaoChecklist`.
- Invariantes: itens pertencem ao checklist; ordem > 0; na importação, o status é preservado **literalmente** (as 13 grafias originais, incluindo `CPC 16`, mantidas distintas — `PD-025`, opções A + C); em novos registros/edições, aceita qualquer texto validado, com sugestões na UI; a observação “20 Questões de cada assunto” é atributo do checklist (`PD-026`, aberta), sem cálculo.
- Serviço de domínio: nenhum cálculo; sem normalização automática de grafias importadas.
- Repositório: `IChecklistRevisaoSimuladoRepository`.

---

### 5.5 Contexto `MateriaisLeitura`

**Aggregate `MaterialEstudo` (root)**
- Atributos: `MaterialId`, `DisciplinaId?`, `DisciplinaTexto`, `Tipo`, `Titulo`, `AutorProfessor`, `Editora`, `Ano`.
- Invariantes: `Titulo` e `Tipo` não vazios (proposto); `Ano` plausível (proposto); disciplina pode ser texto livre na importação (`PD-020`).
- Repositório: `IMaterialEstudoRepository`.

**Aggregate `ProgressoLeituraPDF` (root)**
- Entidades: `ItemProgressoPDF` (`Ordem`, `DisciplinaId?`, `DisciplinaTexto`, `TotalPDFs`, `Lidos`, `UltimaLeitura?`, `PendentesImportado?`).
- Value Objects: `TotalPDFs`, `PDFsLidos`, `PercentualProgresso`, `PendentesPDF` (calculado), `PendentesImportadoPDF` (snapshot fiel do arquivo), `IndicadorTotalQueFaltamLegado` (56,94%), `IndicadorPendentesReais` (102/147 = 69,39%).
- Invariantes: `TotalPDFs ≥ 0`; `0 ≤ Lidos ≤ TotalPDFs` (proposto); `Pendentes = TotalPDFs − Lidos` (regra, calculado na leitura) e `PendentesImportado` é preservado **sem alteração** (em Arquivologia, `PendentesImportado = 0` e `Pendentes = 11`; divergência gera alerta — `PD-018`, opção C); `Progresso = Lidos ÷ TotalPDFs` (nulo se total = 0); o aggregate expõe **dois indicadores**: `IndicadorTotalQueFaltamLegado = 1 − média(progressos)` = 56,94% (KPI legado rotulado) e `IndicadorPendentesReais = Σ(TotalPDFs − Lidos) ÷ ΣTotalPDFs` = 102/147 = 69,39% (indicador principal/ponderado) — `PD-017`, opção A + métrica complementar.
- Serviço de domínio: `CalculadoraProgressoPDF`.
- Repositório: `IProgressoLeituraPDFRepository`.

**Aggregate `AnaliseMateria` (root)**
- Atributos: `AnaliseMateriaId`, `TemaPDF`, `DisciplinaId?`, `DisciplinaTexto`, `DataInicio?`, `DataTermino?`, `StatusTexto`, `UltimaRevisao?`, `Observacoes`.
- Invariantes: tema/disciplina não vazios (proposto); `DataTermino ≥ DataInicio` quando ambas presentes (proposto); status texto livre.
- Repositório: `IAnaliseMateriaRepository`.

---

### 5.6 Contexto `Importacao`

**Aggregate `ImportacaoExcel` (root)**
- Entidades: `AlertaImportacao` (`Aba`, `Celula`, `Codigo`, `Tipo`, `Severidade`, `Mensagem`, `RegraRelacionada`, `PendenciaRelacionada`).
- Value Objects: `HashArquivo`, `StatusImportacao` (`PROCESSANDO`, `AGUARDANDO_CONFIRMACAO`, `CONCLUIDA`, `FALHOU`, `CANCELADA`), `TipoAlerta` (`DEFEITO`, `DIVERGENCIA`, `PENDENCIA`, `RESIDUO`, `VALIDACAO`), `SeveridadeAlerta` (`INFO`, `ATENCAO`, `BLOQUEANTE`), `ContagemImportacao`.
- Invariantes: hash SHA-256 registrado e único **por `UsuarioId`** (`(usuario_id, hash_sha256)`); status só transita nas direções previstas; uso do **cache da planilha como baseline histórico** com recálculo validado e alerta de divergência (`PD-030`, opção A); mesmo hash, para o mesmo usuário, **não cria novo job nem duplica dados** — retorna o job existente (`200`); a promoção (dados + catálogo canônico + aliases do usuário) é transacional com rollback total; a **fila de revisão de aliases** (`PD-027`) recebe divergências não reconhecidas, preservando o texto original; arquivo original não é alterado.
- Serviço de domínio/application: `ImportadorPlanilha` (orquestra leitura/staging via ACL), `MapeadorLegado` (catálogo canônico + aliases + fila de revisão).
- Repositório: `IImportacaoExcelRepository`.

### 5.7 Contexto `IdentidadeAcesso`

**Aggregate `Usuario` (root)**
- Atributos: `UsuarioId`, `Nome`, `UserName`, `Email`, `EmailConfirmed`, `PasswordHash` (nulo para contas exclusivamente sociais), `Status` (`ATIVO`, `PENDENTE`, `BLOQUEADO`), `ConsentimentoLgpdEm?`.
- Entidades: `CodigoVerificacaoEmail` (`CodigoHash`, `ExpiraEm`, `Tentativas`, `UsadoEm?`), `RefreshToken` (`TokenHash`, `ExpiraEm`, `RevogadoEm?`, `SubstituidoPorId?`), `VinculoLoginExterno` (`Provedor` = `GOOGLE` | `APPLE`, `ProvedorUserId`, `EmailProvedor?`).
- Value Objects: `UserName`, `Email`, `SenhaForte` (validação de política), `CodigoOTP` (6 dígitos), `HashSeguro`, `StatusUsuario`.
- Invariantes: `UserName` e `Email` únicos globalmente (comparação case-insensitive); cadastro local cria `Status = PENDENTE` e `EmailConfirmed = false`; OTP válido por 15 min, máximo 5 tentativas, uso único e cooldown de 60 s para reenvio; confirmação promove a `ATIVO` e emite tokens; login local exige `EmailConfirmed = true` (senão `EMAIL_NOT_CONFIRMED`); `BLOQUEADO` bloqueia login e refresh; login social cria `ATIVO` com `EmailConfirmed = true` ou vincula conta de mesmo e-mail; refresh token é de uso único com rotação e reutilização de token rotacionado revoga a família; senha/OTP/tokens nunca são armazenados em texto puro.
- Serviços de domínio: `PoliticaSenha`, `PoliticaCodigoOTP`, `PoliticaRefreshToken`.
- Repositórios: `IUsuarioRepository`, `ICodigoVerificacaoEmailRepository`, `IRefreshTokenRepository`.
- Contrato: `CONTRATOS-API-AUTH.md` (`/api/v1/auth/*`).

---

## 6. Domain Services

| Serviço | Contexto | Responsabilidade | Regras |
|---|---|---|---|
| `CalculadoraRendimentoSimulado` | Avaliação | Em branco, rendimento, nível, totais e exceção `H11` | RN-AF-02..05 |
| `CalculadoraIncidenciaRaioX` | Conteúdo | Percentual e acumulado por disciplina; tratamento de item sem quantidade | RN-RX-02, RN-RX-03 |
| `CalculadoraCargaHoraria` | Planejamento | Meta semanal, carga da grade, alertas de divergência e snapshots históricos (42h/50h × 67h) | RN-PE-02, RN-PE-03; PD-006/PD-007 |
| `CalculadoraEstrategiaQuestoes` | Planejamento | Totais por grupo/geral | RN-PE-06..08 |
| `CalculadoraControleHoras` | Acompanhamento | Horas cumpridas, percentual, alerta <90%, total geral | RN-CH-03, RN-CH-04 |
| `CalculadoraDesempenhoTopico` | Acompanhamento | Rendimento do tópico e do bloco | RN-GE-02, RN-GE-03 |
| `CalculadoraRegistroAula` | Acompanhamento | Concluído, repo aula, pontos líquidos automáticos apenas quando `questoes = 0`; manual opcional quando `questoes > 0` (`PD-023`) | RN-AA-02..04 |
| `CalculadoraProgressoPDF` | Materiais | Pendentes calculados, `pendentesImportado`, progresso, KPI legado 56,94% e indicador principal “Pendentes reais” 69,39% | RN-RP-01..03; PD-017/PD-018 |
| `MapeadorLegado` | Importação | Catálogo canônico + aliases explícitos, normalização para comparação, fila de revisão e detecção de divergências | RN-CT-02, PD-027 |
| `PoliticaSenha`, `PoliticaCodigoOTP`, `PoliticaRefreshToken` | IdentidadeAcesso | Validação de senha, geração/validação de OTP (15 min, 5 tentativas, cooldown 60 s) e rotação/revogação de refresh tokens | RN-CT-04; `CONTRATOS-API-AUTH.md` |

---

## 7. Domain Events

| Evento | Contexto | Quando ocorre | Reação/uso |
|---|---|---|---|
| `SimuladoRegistrado` | Avaliação | Novo simulado salvo | Atualizar read models/dashboard |
| `ResultadoSimuladoAtualizado` | Avaliação | Linha/total alterado | Recalcular totais, nível e gráfico |
| `NivelSimuladoAlterado` | Avaliação | Nível muda por alteração de rendimento | Registrar histórico/auditoria |
| `PlanoEstudoPublicado` | Planejamento | Plano marcado como ativo | Disponibilizar meta semanal ao Acompanhamento |
| `EstrategiaQuestoesAtivada` | Planejamento | Versão marcada como ativa (outra é desativada) | Atualizar planejamento/dashboard |
| `RegistroHorasSemanalSalvo` | Acompanhamento | Semana criada/alterada | Recalcular totais por ano/geral |
| `MetaSemanalNaoAtingida` | Acompanhamento | Percentual < 90% ao salvar semana | Exibir alerta/notificar (canal a definir) |
| `DesempenhoTopicoAtualizado` | Acompanhamento | Contagens/status alterados | Recalcular rendimento e totais do bloco |
| `RevisaoTopicoMarcada` | Acompanhamento | Marca de revisão 1..5 alterada | Atualizar checklist/visão do tópico |
| `AlertaRendimentoTopico` | Acompanhamento | Rendimento < 50% (se `PD-013` confirmar) | Destacar tópico |
| `RegistroAulaSalvo` | Acompanhamento | Aula criada/alterada | Recalcular concluído/repo/totais |
| `AulaConcluida` | Acompanhamento | `VideoAula >= TotalAula` | Atualizar indicadores |
| `ChecklistRevisaoAtualizado` | Avaliação | Item/status alterado | Atualizar contagens e filtros |
| `ProgressoPDFAtualizado` | Materiais | Lidos/total/última leitura alterados | Recalcular progresso/KPI |
| `MaterialCadastrado` | Materiais | Novo material | Atualizar catálogo |
| `AnaliseMateriaRegistrada` | Materiais | Nova análise | Atualizar lista |
| `SnapshotRaioXImportado` | Conteúdo | Snapshot criado | Disponibilizar consulta/dashboard |
| `ImportacaoExcelConcluida` | Importação | Promoção transacional concluída | Atualizar read models e relatório |
| `DivergenciaImportacaoDetectada` | Importação | Alerta gerado no staging (cache × recálculo) | Exibir no relatório/decidir tratamento |
| `AliasPendenteRegistrado` | Importação | Grafia não reconhecida pelo catálogo canônico + aliases | Item na fila de revisão de aliases |
| `UsuarioRegistrado` | IdentidadeAcesso | Cadastro local criado como `PENDENTE` | Enviar OTP por e-mail transacional |
| `EmailConfirmado` | IdentidadeAcesso | OTP validado com sucesso | Ativar conta e emitir tokens |
| `LoginRealizado` | IdentidadeAcesso | Login local ou social bem-sucedido | Auditoria (sem PII) e emissão de tokens |
| `RefreshTokenRotacionado` | IdentidadeAcesso | Renovação de sessão | Revogar token anterior e encadear o novo |
| `ContaBloqueada` | IdentidadeAcesso | Usuário marcado como `BLOQUEADO` | Revogar refresh tokens ativos |

Eventos são internos ao processo (in-process) no MVP; não há necessidade de broker externo, salvo requisito futuro de integração.

---

## 8. Repositories (interfaces de domínio)

- `IDisciplinaRepository`, `ITopicoProgramaticoRepository`, `ISnapshotRaioXRepository`
- `IPlanoEstudoSemanalRepository`, `IEstrategiaQuestoesRepository`
- `IRegistroHorasSemanalRepository`, `IDesempenhoTopicoRepository`, `IRegistroAulaRepository`
- `ISimuladoRepository`, `IChecklistRevisaoSimuladoRepository`
- `IMaterialEstudoRepository`, `IProgressoLeituraPDFRepository`, `IAnaliseMateriaRepository`
- `IImportacaoExcelRepository`, `IAliasPendenteRepository`
- `IUsuarioRepository`, `ICodigoVerificacaoEmailRepository`, `IRefreshTokenRepository`

Implementações ficam em Infrastructure (EF Core/PostgreSQL); o domínio não referencia `DbContext`, EF ou ASP.NET Core. Todos os repositórios de domínio aplicam escopo por `UsuarioId` (tenant).

---

## 9. Decisões de modelagem e limites

1. **Uma aba não é uma entidade:** `PLANO DE ESTUDO` é visão de `PlanoEstudoSemanal` + blocos/itens de foco; `FINAL` é `RegistroAula`; `Revisão Simulados` é `ChecklistRevisaoSimulado`; `PLANEJAMENTO DAS MATERIAS` é anexo visual, não agregado.
2. **Disciplina ≠ Tópico:** catálogo canônico (10 disciplinas + aliases explícitos, `PD-027` decidida) separado do desempenho; `DesempenhoTopico` referencia `TopicoId`, mas pode existir tópico sem desempenho e desempenho histórico importado sem tópico canônico (resolver com alias/mapeamento na importação e fila de revisão).
3. **Em branco (Aferição) ≠ Brancas (Gerenciamento):** na Aferição, em branco é derivado; no Gerenciamento, brancas é campo de entrada independente, conforme as fórmulas originais.
4. **Snapshot histórico:** metas de horas (`42h`/`50h`), Raio X, exceção `H11`, `D13=0` (`pendentesImportado`) e valores em cache da importação são preservados como snapshots/atributos históricos, sem reescrever o passado quando regras/planos mudarem (`PD-006`, `PD-007`, `PD-018`, `PD-030`).
5. **Status livres:** `DesempenhoTopico.StatusTexto` e `ChecklistRevisaoSimulado.StatusTexto` permanecem texto livre validado (até 60 caracteres, com sugestões na UI) — `PD-012` e `PD-025` decididas; não criar enums fechados no MVP (evolução futura para enum configurável por usuário no SaaS).
6. **Estratégias versionadas (`PD-008`):** armazenar versões rotuladas (`image2`, `image3`) sem mesclagem; apenas uma ativa por vez, escolhida explicitamente.
7. **Importação como ACL (`PD-030`, `PD-027`):** cache como baseline + recálculo validado + alertas tipados; idempotência por hash SHA-256 por usuário (mesmo hash retorna o job existente); divergências de alias vão para fila de revisão.
8. **Multi-tenancy (`PD-028`):** todo aggregate carrega `UsuarioId`; nenhum repositório ou consulta cruza usuários; `IdentidadeAcesso` é contexto genérico separado.
9. **Pontos Líquidos (`PD-023`):** manual opcional quando `Questões > 0`; automático `0` apenas quando `Questões = 0`; sem fórmula automática para `F > 0`.
10. **Pendências:** `PD-001` a `PD-030` em `PENDENCIAS-E-DUVIDAS.md`; 13 decididas na Fase 0 (21/12/2026) e 17 abertas. Qualquer alteração de invariante depende de decisão registrada.
