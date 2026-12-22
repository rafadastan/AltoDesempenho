# Especificação Funcional

**Sistema:** Alto Desempenho Concursos (nome de trabalho: `StudySystem`)  
**Fonte funcional:** `docs/PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx`  
**Documentos relacionados:** `REGRAS-DE-NEGOCIO.md`, `CASOS-DE-USO.md`, `MODELAGEM-DDD.md`, `CONTRATOS-API.md`, `CONTRATOS-API-AUTH.md`, `PENDENCIAS-E-DUVIDAS.md`  
**Status:** especificação documental; nenhuma funcionalidade foi implementada. **Fase 0 concluída em 21/12/2026:** as 13 decisões registradas em `PENDENCIAS-E-DUVIDAS.md` §6 estão incorporadas a esta especificação (SaaS multiusuário `PD-028`, PWA sem escrita offline `PD-029`, importação por hash `PD-030` e demais decisões de negócio).

---

## 1. Objetivo e limites

Transformar o comportamento da planilha em requisitos funcionais rastreáveis, preservando cálculos, nomenclaturas e dados históricos. O sistema será uma aplicação web responsiva (PWA, com preparação para WebView/Capacitor), com backend C#/ASP.NET Core, DDD + Clean Architecture, PostgreSQL e frontend Angular.

**Fora de escopo nesta etapa:** código, migrations, entidades persistidas, endpoints implementados, telas implementadas, deploy.

**Premissas técnicas (não são regras de negócio da planilha):**

- Erros do Excel como `#DIV/0!` em células sem dados são representados como ausência de resultado (`null`/“Sem dados”), nunca como erro de servidor.
- Validações de entrada propostas abaixo são necessárias para um sistema transacional, mas **não estão evidenciadas na planilha** (`RN-CT-04`). Devem ser confirmadas antes da implementação; onde podem alterar o comportamento original, estão marcadas como “validação proposta”.
- As 12 pendências bloqueantes e `PD-029` foram **decididas** em 21/12/2026 (Fase 0) e estão refletidas diretamente nos requisitos. As 17 pendências que permanecem abertas (`PD-001`..`PD-005`, `PD-010`, `PD-011`, `PD-013`..`PD-016`, `PD-019`..`PD-022`, `PD-024`, `PD-026`) continuam registradas com o requisito indicando o aviso/parametrização até a decisão.

---

## 2. Atores e papéis

| Ator | Descrição | Observação |
|---|---|---|
| Estudante (usuário autenticado) | Pessoa que planeja, registra e acompanha os estudos; é o **tenant** do sistema: todos os dados de domínio pertencem a exatamente um `usuario_id` | Conta criada por cadastro local (login + OTP) ou login social (Google/Apple) |
| Importador/Administrador | Responsável por importar o arquivo Excel histórico e revisar alertas de importação e a fila de aliases | Pode ser o mesmo Estudante (papel acumulado) em seu próprio escopo; não existe visão global de dados de terceiros |
| Sistema | Autentica, isola dados por usuário, recalcula indicadores, valida invariantes, emite alertas e registra importações | Auth em `M00` (`CONTRATOS-API-AUTH.md`) |

**Decisão (`PD-028`, 21/12/2026 — opções B + C):** SaaS **multiusuário** com isolamento estrito por `usuario_id` em todas as tabelas de domínio (Global Query Filter no EF Core + Row-Level Security no PostgreSQL). Cada usuário se cadastra com `nome`, `userName`, `email` e senha (armazenada apenas como hash forte), confirma o e-mail por **OTP de 6 dígitos** (validade de 15 min, máximo de 5 tentativas, cooldown de 60 s para reenvio) e passa a acessar o sistema; também pode entrar com **Google** ou **Apple** (OAuth 2.0/OIDC). A sessão usa JWT de acesso curto (`expiresIn` 3600 s) + refresh token rotativo revogável no logout. Nenhum dado é compartilhado entre contas; o acesso a registro de outro usuário retorna “não encontrado”.

**Fluxos e telas de identidade (M00 / S16 — Autenticação):** cadastro local, confirmação de e-mail por OTP, reenvio de código, login local (`userName` ou e-mail + senha), login social Google/Apple, renovação de sessão e logout. Login local com e-mail não confirmado retorna `403 EMAIL_NOT_CONFIRMED` e redireciona o usuário à confirmação. Contratos detalhados em `CONTRATOS-API-AUTH.md`.

---

## 3. Mapa de módulos, telas e origem

| Módulo | Nome | Abas de origem | Telas previstas | Casos de uso |
|---|---|---|---|---|
| M00 | Identidade e acesso (Auth SaaS) | Transversal (não existe na planilha) | S16 Autenticação (cadastro, login, OTP, botões sociais) | UC-17 |
| M01 | Importação e administração de dados | Todas as abas (importação) | S01 Importar planilha; S14 Histórico de importações | UC-01 |
| M02 | Catálogo e Gerenciamento de tópicos | `GERENCIAMENTO`; catálogo de disciplinas | S03 Gerenciamento de tópicos | UC-02, UC-03, UC-04 |
| M03 | Planejamento de estudos e estratégia | `PLANO DE ESTUDO`; `PLANEJAMENTO DAS MATERIAS` (imagens) | S04 Plano semanal; S05 Estratégia de questões | UC-05, UC-16 |
| M04 | Controle de horas | `CONTROLE DE HORAS` | S06 Controle de horas | UC-06 |
| M05 | Aferição de Rendimento / Simulados | `AFERIÇÃO DE RENDIMENTO` | S07 Simulados; S08 Detalhe e gráfico | UC-07, UC-08 |
| M06 | Revisão de Simulados | `Revisão Simulados` | S09 Checklist de revisão | UC-14 |
| M07 | Conteúdo programático e Raio X PF | `RAIO X PF` | S10 Raio X PF | UC-12 |
| M08 | Materiais, leitura de PDFs e análise de matérias | `MATERIAL DE ESTUDO`; `REVISÃO PDF PROJETO MISSÃO`; `ANÁLISE DE MATÉRIAS` | S11 Materiais; S12 Progresso PDFs; S13 Análise de matérias | UC-09, UC-10, UC-11 |
| M09 | Diário de aulas | `FINAL` | S15 Diário de aulas | UC-13 |
| M10 | Dashboard e indicadores | Indicadores derivados das abas | S02 Dashboard | UC-15 |

**Navegação prevista:** Acesso (M00 — S16: login/cadastro/OTP), Dashboard, Planejamento (Plano + Estratégia), Estudos (Gerenciamento, Horas, Aulas), Avaliação (Simulados, Revisão de Simulados), Materiais (Materiais, PDFs, Análise), Conteúdo (Raio X PF), Importação. Em telas pequenas, menu lateral colapsável e tabelas com rolagem horizontal/colunas prioritárias. O shell autenticado só é acessível após login; o menu do usuário exibe nome/e-mail e logout.

---

## 4. M01 — Importação e administração de dados

### 4.1 Objetivo e origem
Importar os dados históricos do arquivo `PLANILHA-DE-ALTO-DESEMPENHO-2023.xlsx` sem alterar o original, preservando valores em cache como linha de base e registrando alertas de inconsistência. Origem: todas as abas; o arquivo não possui macros.

### 4.2 Entradas e saídas
- **Entrada:** arquivo `.xlsx` (até 10 MB proposto), opção de confirmar após pré-visualização.
- **Saídas:** job de importação com status, contagem por aba/recurso, hash SHA-256, lista de alertas por aba/célula (com `tipo` e `severidade`), dados importados em staging e promovidos após confirmação.

### 4.3 Comportamento
1. Upload do arquivo; calcular SHA-256; rejeitar arquivo que não seja `.xlsx` ou que contenha macro (`vbaProject`).
2. Criar `ImportacaoExcel` do usuário autenticado com status `PROCESSANDO`; o hash SHA-256 é único **por `usuario_id`** (`ux_importacoes_hash` em `(usuario_id, hash_sha256)`).
3. Ler todas as 11 abas usando o **cache da planilha como baseline histórico**, gerar pré-visualização e alertas tipados (`tipo`: `DEFEITO`/`DIVERGENCIA`/`PENDENCIA`/`RESIDUO`/`VALIDACAO`; `severidade`: `INFO`/`ATENCAO`/`BLOQUEANTE`) — ex.: `D13` constante, gráficos inválidos, lacuna de semanas, dia 55 ausente, nomes divergentes.
4. Recalcular os derivados no domínio com validação e registrar alerta de divergência quando o recálculo diferir do cache (ex.: `D13 = 0` × `pendentes = 11`); o valor em cache é preservado como histórico (`PD-030`, opção A).
5. Permitir confirmar (`AGUARDANDO_CONFIRMACAO` → `CONCLUIDA`) ou cancelar (`CANCELADA`).
6. Promover dados para as tabelas de domínio em uma única transação, incluindo a criação/atualização do **catálogo canônico** (`disciplinas`/`disciplinas_alias`) do usuário; em caso de falha, rollback total (tabelas de domínio em 0).
7. **Idempotência por hash (`PD-030`):** se o mesmo usuário enviar arquivo com hash SHA-256 já registrado, a API **não duplica** dados e retorna `200 OK` com o job existente (`id`, `status`, `hashSha256`); não há reimportação forçada no MVP.
8. **Fila de revisão de aliases (`PD-027`):** divergências de disciplina/tópico não reconhecidas pelo catálogo canônico + aliases são registradas como alertas e itens da fila de revisão; o texto original é preservado.
9. Nunca executar fórmulas do arquivo; apenas ler valores e fórmulas como texto para auditoria.

### 4.4 Validações e exceções
- Arquivo inválido/corrompido → 400/422 com `ProblemDetails`.
- Arquivo com macro → 422 `ARQUIVO_COM_MACRO`.
- Divergências de dados → não bloqueiam a importação, mas geram alertas; decisões de negócio pendentes ficam registradas.
- Falha no meio da promoção → rollback da transação; job `FALHOU` com detalhe.

### 4.5 Critérios de aceite
- `CA-M01-01`: importar o arquivo original preserva os 17 simulados preenchidos, 67 semanas, 12 linhas de PDF, 174 tópicos do Raio X, 84 aulas e 107 tópicos do checklist, com contagens conferidas.
- `CA-M01-02`: o hash do arquivo importado é exibido e o arquivo original não é alterado.
- `CA-M01-03`: todos os alertas conhecidos (`PD-001` a `PD-030` aplicáveis) aparecem no relatório de importação com aba/célula.
- `CA-M01-04`: reenvio do mesmo arquivo (mesmo hash SHA-256) pelo mesmo usuário retorna o job existente (`200`), sem criar nova importação nem duplicar registros; outro usuário pode importar o mesmo arquivo com seu próprio job.

### 4.6 Dependências
`PD-027` (catálogo/aliases — **decidida**, opção A), `PD-028` (isolamento por usuário — **decidida**), `PD-030` (estratégia de importação — **decidida**, opção A). Testes: `TE-22`..`TE-25` (importação) e `TE-33`..`TE-37` (auth/isolamento).

---

## 5. M02 — Catálogo e Gerenciamento de tópicos

### 5.1 Objetivo e origem
Manter disciplinas, tópicos, desempenho em exercícios e revisões (1ª a 5ª). Origem: aba `GERENCIAMENTO`; catálogo auxiliar em `PLANO DE ESTUDO` (`Q3:S13`).

### 5.2 Entradas e saídas
- **Disciplina:** nome canônico, sigla, ordem de estratégia, ativo.
- **Tópico:** disciplina, nome, ordem, ativo.
- **Desempenho:** `status_texto` (texto livre validado, com sugestões na UI — `PD-012`), total de questões, certas, erradas, brancas, rendimento, revisões 1..5.
- **Saídas:** bloco por disciplina com tópicos, totais e rendimento; alerta de rendimento abaixo de 50% (se `PD-013` confirmar).

### 5.3 Cálculos
- `Em branco` não é campo de entrada explícito? Na planilha, `F` é calculado por `C-D-E`? Atenção: em `GERENCIAMENTO`, as colunas são `D TOTAL DE QUESTÕES`, `E C`, `F E`, `G B` (brancas) — **não há fórmula para G**; os dados estão vazios e os totais somam C–G. Portanto, no Gerenciamento, `E`, `F` e `G` são entradas independentes (certas, erradas, brancas), diferentemente da aba de Aferição, onde “Em branco” é calculado. Isso é uma diferença importante entre abas e deve ser preservada. A conferir no modelo: `DesempenhoTopico` armazena total, certas, erradas, brancas e calcula `H = E/D`; não calcular G por subtração, salvo decisão explícita.
- `Rendimento do tópico = Certas ÷ Total` (`E/D`).
- `Total do bloco`: `Σ total`, `Σ certas`, `Σ erradas`, `Σ brancas`; `Rendimento total = Σ certas ÷ Σ total`.
- Revisões: 5 marcas por tópico, sem cálculo de data/atraso.

### 5.4 Validações propostas
- Nomes de disciplina/tópico obrigatórios, não vazios, normalizados para comparação; unicidade por contexto após `PD-027`.
- `total`, `certas`, `erradas`, `brancas` inteiros ≥ 0; `certas + erradas + brancas ≤ total` (proposto; na planilha não há validação e não há garantia de igualdade). Se a decisão for preservar inconsistências históricas, importar com alerta e permitir correção.
- Revisão 1..5 booleana/data conforme `PD-014`.

### 5.5 Estados e fluxo
- Tópico: `ativo`/`inativo` (soft delete); `status_texto` é texto livre com tamanho validado (até 60 caracteres) e sugestões de preenchimento (datalist) — `PD-012`, opção A evoluível; futura parametrização como enum configurável por usuário no SaaS.
- Fluxo: cadastrar disciplina → cadastrar tópicos → registrar desempenho → marcar revisões → consultar totais.

### 5.6 Critérios de aceite
- `CA-M02-01`: 10 disciplinas nomeadas e 77 tópicos ativos importados do `GERENCIAMENTO`.
- `CA-M02-02`: para dados sintéticos `D=10, E=7`, rendimento = 70,0%; total do bloco com dois tópicos `D=10/E=7` e `D=20/E=12` = 19/30 = 63,3% (não média de 70% e 60%).
- `CA-M02-03`: sem dados (`D=0`), rendimento é “Sem dados”, sem erro.
- `CA-M02-04`: marcas de revisão 1..5 são persistidas e exibidas por tópico, sem cálculo automático de datas enquanto `PD-014` não for decidido.

### 5.7 Dependências
`PD-012` (**decidida**, opção A), `PD-027` (**decidida**, opção A), e ainda abertas `PD-013`, `PD-014`, `PD-015`. Testes: `TE-08`..`TE-10`.

---

## 6. M03 — Planejamento de estudos e estratégia

### 6.1 Objetivo e origem
Representar a grade semanal, metas de horas, ordem das disciplinas, blocos de foco e as duas propostas visuais de estratégia de questões. Origem: `PLANO DE ESTUDO`, `PLANEJAMENTO DAS MATERIAS`.

### 6.2 Plano de estudo semanal
- **Entradas:** nome do plano, vigência, blocos com dia da semana, hora de início, hora de fim, tipo de atividade, disciplina (opcional), descrição; metas diárias de horas.
- **Saídas:** grade semanal, carga total da grade (soma das durações das atividades de estudo, excluindo almoço), meta semanal (soma das metas diárias em novos planos), alerta quando carga da grade ≠ meta semanal, `metaSemanalSnapshot`/`metaDiariaSnapshot` dos planos históricos.
- **Cálculos:** `metaSemanal = Σ metaDiaria[dia]` (como `N25`, em novos planos); `cargaGrade = Σ (horaFim − horaInicio)` por dia, excluindo `ALMOCO`.
- **Regras e decisões:** `RN-PE-01` a `RN-PE-04`. **`PD-006` (opção C) e `PD-007` (opções A + B):** novos planos mantêm consistência estrutural (`meta semanal = soma das diárias`) e definem meta própria alinhada à grade; planos/semanas históricos importados preservam os **snapshots** de **42h** (`N25`) e **50h** (`B2:I2`) com **alertas informativos** de divergência frente a **67h** (carga da grade) e à meta `I2` (42h), sem recálculo do histórico.
- **Validações propostas:** `horaFim > horaInicio`; sem sobreposição de blocos no mesmo dia; dia entre 1 e 7; duração máxima 24h/dia; meta diária ≥ 0.

### 6.3 Estratégia de questões
- **Entradas:** nome/versão da estratégia, grupos, itens (disciplina, ordem global, quantidade de questões, dificuldade I/II/III, posição no ciclo), observações.
- **Saídas:** total de questões por grupo e geral, ordem global, ciclo de revisão; lista de versões com indicação da versão **ativa**; comparação entre versões (`image2` × `image3`).
- **Regras e decisões:** `RN-PE-05` a `RN-PE-08`. **`PD-008` (opção C):** estratégias são **versionadas** e apenas **uma** pode estar ativa por usuário; ambas as versões históricas (`image2`, 120 questões/10 disciplinas; `image3`, 108 questões/5 disciplinas) são importadas e rotuladas separadamente, **sem mesclagem**. A versão ativa é a única consumida por indicadores/dashboard; a troca de versão ativa é uma ação explícita (`POST /estrategias-questoes/{id}/ativar`). **`PD-009` (opção C):** os blocos de foco são **N itens independentes** (`DisciplinaTexto`, `Carga`, `Blocos`, `DuracaoBloco`, `Ordem`), preservando as 4 disciplinas importadas sem vínculo obrigatório à grade; no histórico, `H26:J33` gera 7 registros (3 `POSICAO` + 4 `DISCIPLINA_PRIORIZADA`). O planejamento visual (`image4`/`image5`) continua sem dados estruturados (`PD-010`, aberta).

### 6.4 Critérios de aceite
- `CA-M03-01`: plano histórico importado exibe 7 dias, blocos de segunda a domingo, metas diárias de 06:00 e `metaSemanal` = 42:00 como snapshot preservado; novo plano calcula `metaSemanal` como soma das diárias e valida alinhamento com a grade.
- `CA-M03-02`: o sistema calcula e exibe separadamente a carga da grade (67:00 no plano importado) e a meta semanal (42:00), com alerta informativo da divergência para planos históricos; no plano histórico da aba 4, o snapshot de 50h é exibido com alerta de divergência frente a `I2` (42:00).
- `CA-M03-03`: estratégia “imagem 2” totaliza 120 questões e 10 itens; estratégia “imagem 3” totaliza 108 questões e 5 itens; ambas coexistem como versões rotuladas, com apenas uma ativa por vez e sem mesclagem (`PD-008`).
- `CA-M03-04`: os 7 registros de blocos de foco (3 `POSICAO` + 4 `DISCIPLINA_PRIORIZADA`) são exibidos como itens independentes (Contabilidade 2h30/3×50min; Português 2h/3×40min; Informática 1h30 e RLM 1h30/3×30min), sem inferir automaticamente vínculo com a grade.

### 6.5 Dependências
`PD-006`, `PD-007`, `PD-008`, `PD-009` (**decididas**); `PD-010`, `PD-011` (abertas). Testes: `TE-06`, `TE-07`.

---

## 7. M04 — Controle de horas

### 7.1 Objetivo e origem
Registrar horas estudadas por dia/semana e acompanhar meta e percentual. Origem: `CONTROLE DE HORAS`.

### 7.2 Entradas e saídas
- **Entradas:** ano, rótulo/período, segunda a domingo em horas (formato `HH:mm` ou duração em minutos/segundos), meta semanal (`metaSemanalSnapshot`: 42h no histórico importado; meta do plano vigente em novas semanas).
- **Saídas:** horas cumpridas da semana, percentual, alerta `< 90%`, total por ano e total geral.

### 7.3 Cálculos e regras
- `horasCumpridas = Σ horasDia` (`J`).
- `percentual = horasCumpridas ÷ metaSemanal` (`K`).
- `alerta = percentual < 0,90` (`RN-CH-04`).
- `totalGeral = Σ horasCumpridas` das semanas (`M5 = 1.633,45h` no histórico).
- `RN-CH-01` a `RN-CH-05`.
- **Histórico (`PD-006`/`PD-007`):** as 67 semanas importadas mantêm o denominador de 42h (`I2`); a linha de metas diárias divergente (50h) é preservada como snapshot com alerta frente a `I2`; a carga da grade (67h) gera alerta informativo, sem alterar percentuais históricos.

### 7.4 Validações propostas
- Horas por dia ≥ 0 e ≤ 24:00 (proposto).
- `metaSemanal > 0` para calcular percentual; se zero, percentual nulo.
- Rótulo e ano obrigatórios; período coerente com o ano.

### 7.5 Estados e exceções
- Semana `rascunho`/`fechada`? Não evidenciado; manter apenas edição direta, com auditoria. Exceção histórica: semana com `H71='PROVA FINAL'` importada como 7 dias de horas, ignorando o texto; lacuna temporal e rótulos inválidos geram alerta (`PD-016`).
- Excesso de meta (`K > 100%`) é permitido e exibido sem erro (13 casos históricos).

### 7.6 Critérios de aceite
- `CA-M04-01`: semana com 6h em cada dia totaliza 42h e 100%; 3h em um dia e zero nos demais totaliza 3h e 7,14%.
- `CA-M04-02`: semana abaixo de 90% exibe alerta; exatamente 90% não exibe.
- `CA-M04-03`: total geral das 67 semanas importadas = 1.633,45h; por ano: 304,40h (2023), 357,43h (2024), 971,62h (2025).
- `CA-M04-04`: metas exibidas divergentes (6 + 4×8 + 6 + 6 = 50h) não são silenciosamente corrigidas; a UI mostra a meta semanal de 42h (`I2`) nos percentuais históricos e alerta a divergência frente ao snapshot de 50h e à grade de 67h.

### 7.7 Dependências
`PD-006`, `PD-007` (**decididas**); `PD-016` (aberta). Testes: `TE-11`..`TE-14`.

---

## 8. M05 — Aferição de Rendimento / Simulados

### 8.1 Objetivo e origem
Registrar simulados, resultados por disciplina, rendimento, nível e histórico visual. Origem: `AFERIÇÃO DE RENDIMENTO`.

### 8.2 Entradas e saídas
- **Entradas:** título, ordem/data (data não existe na planilha; campo opcional proposto), resultados por disciplina com `Nº de Questões`, `Certas`, `Erradas`.
- **Saídas:** `Em Branco`, `Rendimento`, `Nível` por linha e totais; gráfico de rendimento por disciplina; histórico de simulados.

### 8.3 Cálculos e regras
- `emBranco = totalQuestoes − certas − erradas` (`RN-AF-02`; exceção do bloco inicial apenas na importação).
- `rendimento = certas ÷ totalQuestoes` (`RN-AF-03`).
- `nivel = "3"` se `rendimento >= 0,80`; `"1"` se `rendimento < 0,50`; `"2"` caso contrário (`RN-AF-04`); exceção histórica de `H11` configurável/registrada (`PD-002`).
- Totais: `Σ total`, `Σ certas`, `Σ erradas`; `emBranco = total − certas − erradas`; `rendimento = Σ certas ÷ Σ total`; nível pela mesma regra (`RN-AF-05`).
- Histórico e gráficos: cada simulado gera sua própria série; não reproduzir referências quebradas (`RN-AF-07`, `PD-004`).

### 8.4 Validações propostas
- Título obrigatório; pelo menos 1 disciplina; no máximo 20 por simulado (limite do layout).
- `totalQuestoes`, `certas`, `erradas` inteiros ≥ 0; `certas + erradas ≤ totalQuestoes` (para permitir em branco ≥ 0). Se violar, 422.
- Disciplina obrigatória; duplicidade de disciplina no mesmo simulado: bloquear (proposto) ou permitir com alerta? Não há evidência de duplicidade; propor bloqueio.
- `totalQuestoes = 0` → rendimento/nível nulos; totais zero tratados como “sem dados”.

### 8.5 Estados e fluxo
- Simulado `ativo`; sem estados de aprovação. Fluxo: criar simulado → adicionar resultados → revisar totais/níveis → consultar histórico/gráfico.
- Exceção de importação: bloco 1 com `F=0` constante, `H11` (Raciocínio Lógico) com 51% e simulado sem data.

### 8.6 Critérios de aceite
- `CA-M05-01`: simulado com total 120, certas 63, erradas 57 → em branco 0, rendimento 52,5%, nível 2.
- `CA-M05-02`: simulado total 120, certas 96, erradas 22 → em branco 2, rendimento 80,0%, nível 3.
- `CA-M05-03`: simulado total 120, certas 60, erradas 44 → em branco 16, rendimento 50,0%, nível 2 (limite inferior não é `< 50%`).
- `CA-M05-04`: totais dos 17 simulados importados conferem com a tabela da análise §3.3.
- `CA-M05-05`: gráfico de cada simulado usa somente as disciplinas daquele simulado; templates vazios não geram gráfico.

### 8.7 Dependências
`PD-001` a `PD-005`.

---

## 9. M06 — Revisão de Simulados

### 9.1 Objetivo e origem
Acompanhar tópicos de revisão por disciplina, com status livre e observação de 20 questões por assunto. Origem: `Revisão Simulados`.

### 9.2 Entradas e saídas
- **Entradas:** checklist (versão), itens (disciplina, ordem, tópico, status, observação).
- **Saídas:** lista de tópicos por disciplina, filtro por status e pendências; contagem de itens; exibição da observação “20 Questões de cada assunto”.

### 9.3 Regras e pendências
- 10 blocos, 107 tópicos (`RN-AS-01`).
- Status é texto livre (`RN-AS-02`). **`PD-025` (opções A + C):** na **importação**, as 13 grafias originais são preservadas exatamente (`Ok` 15, `Revisar` 6, `ESTUDAR**` 5, `OK` 4, `ok` 2, `Estudar` 2, `Terminar` 2, `Revisar > 100` 2, `Revisar > 50` 1, `Estudar**` 1, `estudar hj` 1, `Estudar 10x mais` 1, `CPC 16` 1), sem normalização forçada; em **novos registros/edições**, o status é texto livre com sugestões (datalist) das grafias conhecidas.
- `CPC 16` é preservado como texto importado (sem remapeamento) e sinalizado para revisão na UI; não é tratado como status canônico.
- Observação `20 Questões` é apenas exibida/registrada; não gera cálculo (`PD-026`, aberta).

### 9.4 Critérios de aceite
- `CA-M06-01`: importar 107 tópicos em 10 blocos, preservando exatamente as 13 grafias de status e suas contagens.
- `CA-M06-02`: editar o status de um item persiste o novo texto (validado o tamanho, até 60 caracteres) e a UI oferece sugestões (datalist) com as grafias conhecidas; filtro por texto encontra valores exatos sem alterar o armazenado.
- `CA-M06-03`: nenhum status importado é remapeado ou mesclado automaticamente (`Ok`/`OK`/`ok` permanecem distintos); `CPC 16` é exibido fielmente ao arquivo e marcado para revisão.

### 9.5 Dependências
`PD-025` e `PD-027` (**decididas**); `PD-026` (aberta). Testes: `TE-31`.

---

## 10. M07 — Conteúdo programático e Raio X PF

### 10.1 Objetivo e origem
Consultar e manter a distribuição histórica de questões por tópico (snapshot Raio X PF). Origem: `RAIO X PF`.

### 10.2 Entradas e saídas
- **Entradas:** snapshot (nome/fonte/data), itens por disciplina (ordem, tópico, quantidade, revisão); percentuais e acumulados calculados ou preservados conforme `PD-022`.
- **Saídas:** tabela por disciplina com quantidade, percentual, percentual acumulado, revisão; total de questões por disciplina e geral.

### 10.3 Cálculos e regras
- `percentual = quantidade ÷ total da disciplina`, 2 casas (`RN-RX-02`).
- `acumulado = Σ quantidades até a linha ÷ total`, 2 casas (`RN-RX-03`).
- Snapshot estático; não é previsão (`RN-RX-04`).
- Exceção: LP linha 74 sem quantidade → `quantidade = null`, `percentual` importado 0,13, `acumulado = null`; alerta `PD-021`.

### 10.4 Validações propostas
- Quantidade ≥ 0; percentual entre 0 e 1; acumulado monotônico não decrescente quando recalculado; revisão aceita data ou texto (modelo deve comportar ambos até decisão).
- Se `PD-022` optar por recálculo dinâmico, usar arredondamento half-up (equivalente ao Excel) e comparar com o snapshot.

### 10.5 Critérios de aceite
- `CA-M07-01`: importar 174 tópicos em 10 disciplinas; somas de quantidades: 187, 261, 855, 1.970, 183, 333, 793, 544, 806, 418; total 6.350.
- `CA-M07-02`: para todos os 173 tópicos com quantidade, percentual e acumulado calculados conferem com os valores estáticos (tolerância 0,005 ponto percentual).
- `CA-M07-03`: LP linha 74 é exibida com alerta de dado incompleto, sem quebrar a disciplina.
- `CA-M07-04`: `E61='Data mining 30/05'` é preservado como texto de revisão, não convertido em data.

### 10.6 Dependências
`PD-021`, `PD-022`, `PD-027`.

---

## 11. M08 — Materiais, leitura de PDFs e análise de matérias

### 11.1 Materiais de estudo
- **Origem:** `MATERIAL DE ESTUDO` (1 registro).
- **Entradas:** disciplina (texto ou referência), tipo de material, título, autor/professor, editora, ano.
- **Saídas:** lista pesquisável de materiais.
- **Regra:** `RN-ME-01`; sem campos calculados. Disciplina composta (`Português\nVariados: ...`) importada como texto original e alias/preview; separar em disciplina + assunto depende de `PD-020`/`PD-027`.
- **Validação proposta:** título e tipo obrigatórios; ano entre 1900 e ano atual + 1.

### 11.2 Progresso de leitura de PDFs
- **Origem:** `REVISÃO PDF PROJETO MISSÃO`.
- **Entradas:** disciplina, total de PDFs, lidos, última leitura (data opcional).
- **Saídas:** `pendentesImportado` (preservado do arquivo), `pendentes` (calculado), progresso por linha, totais (total de PDFs, lidos, pendentes reais), **KPI legado** `totalQueFaltamLegado` e **indicador principal** `pendentesReaisPercentual` (“Pendentes reais”).
- **Cálculos:** `pendentes = totalPdfs − lidos` (`RN-RP-01`); `progresso = lidos ÷ totalPdfs` (`RN-RP-02`); `totalQueFaltamLegado = 1 − média(progresso)` = **56,94%** (`RN-RP-03`, fórmula legada); `pendentesReais = Σ(totalPdfs − lidos)` = **102/147 = 69,39%** (`0.6939`, indicador principal/ponderado).
- **Decisões (`PD-017` e `PD-018`, 21/12/2026):** a API/dashboard expõe **os dois indicadores** — o legado (56,94%) rotulado como “TOTAL QUE FALTAM (fórmula legada)” e o principal “Pendentes reais: 102/147 (69,39%)”; para Arquivologia, `pendentesImportado = 0` (`D13`) é preservado para auditoria e `pendentes` é calculado como `B − C = 11`, com **alerta de divergência** (`DIVERGENCIA`). A soma de `D` permanece 91 (valor importado); a soma de `pendentes` calculados é 102. Nenhum valor histórico é “corrigido” silenciosamente.
- **Validação proposta:** `0 ≤ lidos ≤ totalPdfs`, `totalPdfs > 0`; última leitura ≤ hoje (aviso, não bloqueio); se `pendentesImportado` divergir de `pendentes`, registrar alerta e preservar ambos.
- **Critérios de aceite:** `CA-M08-01` importar 12 linhas; totais B=147, C=45, soma de `D` importado=91 (com `D13=0` preservado), soma de `pendentes` calculados=102, progresso médio 43,06%, KPI legado 56,94% e indicador principal 69,39% (102/147), com alerta de divergência em Arquivologia; `CA-M08-02` editar lidos recalcula `pendentes`, progresso, KPI legado e indicador principal; `CA-M08-03` `totalPdfs=0` não gera exceção (progresso nulo).

### 11.3 Análise de matérias
- **Origem:** `ANÁLISE DE MATÉRIAS` (3 registros).
- **Entradas:** PDF/tema, disciplina, data de início, data de término, status, última revisão, observações.
- **Saídas:** lista de análises com filtros por disciplina/status.
- **Regra:** `RN-AM-01`; status texto livre; `concluido` sem acento; sem fórmula.
- **Validação proposta:** tema/disciplina obrigatórios; `dataFim ≥ dataInicio` quando ambas preenchidas.
- **Critério de aceite:** `CA-M08-04` importar 3 registros preservando `'Contabilidade '` e `'concluido'`; não normalizar silenciosamente.

---

## 12. M09 — Diário de aulas (`FINAL`)

### 12.1 Objetivo e origem
Registrar videoaulas assistidas, conclusão, questões, pontos líquidos e reposição. Origem: aba `FINAL`.

### 12.2 Entradas e saídas
- **Entradas:** data, videoaula (horas), total (padrão 10), questões, pontos líquidos (`pontosLiquidos` manual opcional — `PD-023` decidida), demais campos opcionais.
- **Saídas:** lista cronológica, `Concluído`, `Repo Aula`, indicadores de horas, totais de questões/pontos.

### 12.3 Cálculos e regras
- `Concluído = "sim"` se `videoAula >= total` (`RN-AA-02`, inferida); `total` permanece 10 por padrão, editável.
- `repoAula = videoAula − total` (`RN-AA-03`, inferida).
- `pontosLiquidos` (`PD-023`, opção A): quando `questoes = 0` → `G = 0` automático (campo não informado); quando `questoes > 0` → **campo manual opcional**, aceitando valores positivos, zero ou negativos (ex.: `14`, `-4`, `-6` em `F > 0`), sem fórmula automática; os 18 pares históricos (`F > 0`) são preservados exatamente como importados.
- `Horas Líquidas` e `Horas estudadas`: campos opcionais, sem cálculo automático até `PD-024`.
- `dia` é rótulo importado; a chave temporal é `data`; o dia 55 ausente não é criado automaticamente (`RN-AA-06`).

### 12.4 Validações propostas
- Data obrigatória e única; `videoAula` entre 0 e 24h; `total` > 0; `questoes` inteiro ≥ 0; `repoAula` calculado (não editável) quando o campo estiver ativo; `pontosLiquidos` numérico (pode ser negativo).
- Se `videoAula >= total` e usuário marcar `não`, alertar inconsistência (proposto); importação preserva o valor original e registra divergência.

### 12.5 Critérios de aceite
- `CA-M09-01`: importar 84 registros com datas contíguas, 12 `sim`, 72 `não`, 355h de videoaula, 418 questões, 99 pontos líquidos e -245 de repo aula.
- `CA-M09-02`: registro com `videoAula=10, total=10` → concluído `sim`, repo aula 0; com `videoAula=6` → `não`, repo aula -4.
- `CA-M09-03`: `questoes=0` → pontos líquidos 0; `questoes=20` mantém o valor manual informado (ex.: 14) sem tentar derivá-lo.
- `CA-M09-04`: a ausência do dia 55 não desloca as datas; a linha 59 (dia 56, data 29/03/2024) mantém ambos os valores importados.

### 12.6 Dependências
`PD-023` (**decidida**, opção A); `PD-024` (aberta). Testes: `TE-28`..`TE-30`.

---

## 13. M10 — Dashboard e indicadores

### 13.1 Objetivo
Consolidar indicadores já definidos pelas regras, sem inventar novas fórmulas de negócio. Origem: indicadores das abas 1, 3, 4, 5, 9 e 10.

### 13.2 Indicadores mínimos
- Aferição: total de simulados, último rendimento, nível do último simulado, evolução por simulado (calculada a partir de totais).
- Plano: meta semanal (42h no snapshot histórico; meta própria em novos planos) × carga da grade (67h) com alerta de divergência; no histórico da aba 4, snapshot de 50h sinalizado frente a `I2` (42h).
- Horas: total geral, média semanal, percentual da última semana, semanas abaixo de 90%.
- Gerenciamento: total de tópicos, rendimento agregado por disciplina (quando houver dados).
- PDFs: total de PDFs (147), lidos (45), **Pendentes reais 102/147 = 69,39%** (indicador principal/ponderado) e **KPI legado 56,94%** (“TOTAL QUE FALTAM (fórmula legada)”), ambos com fonte, data de referência (`pdfs = 2025-07-23`) e rótulo explícito (`PD-017`/`PD-018`); Arquivologia exibe `pendentesImportado = 0` e `pendentes = 11` com alerta de divergência.
- Raio X: total de questões do snapshot (6.350) e distribuição por disciplina.
- Aulas: videoaulas concluídas, total de questões e pontos líquidos.

### 13.3 Critérios de aceite
- `CA-M10-01`: cada indicador exibe a fonte (aba/célula/regra) e a data de referência.
- `CA-M10-02`: para indicadores decididos na Fase 0 (PDFs, metas, pontos líquidos, `D13`), o dashboard exibe o valor decidido e os rótulos/fontes correspondentes (ex.: PDFs com indicador principal 69,39% e KPI legado 56,94%; alerta de divergência de `D13`); para indicadores ainda dependentes de pendência aberta, mostra o valor da fórmula original e um aviso “definição pendente PD-xxx”, sem escolher silenciosamente outra métrica.
- `CA-M10-03`: dashboard é responsivo e não depende de carregar todas as linhas de todas as abas.

---

## 14. Requisitos não funcionais

| Categoria | Requisito |
|---|---|
| Interface | Web responsiva, mobile-first quando apropriado, layout adaptável para desktop/tablet/mobile; tabelas com rolagem/colunas prioritárias; formulários acessíveis; idioma pt-BR. |
| Acessibilidade | Contraste adequado, navegação por teclado, labels, mensagens de erro claras; meta WCAG 2.1 AA (proposta). |
| Desempenho | Respostas comuns ≤ 2s em condições normais; listagens paginadas; dashboard sem N+1; índices nas FKs e filtros. |
| Segurança | HTTPS em produção, validação no backend, não expor segredos, logs sem dados sensíveis, upload restrito a `.xlsx` sem macros e limite de tamanho; senhas com hash forte (ASP.NET Core Identity/PBKDF2 ou Argon2id), OTP e refresh tokens armazenados apenas como hash; rate limit em login/OTP/refresh; mensagens que não revelem existência de conta. |
| Autenticação/Autorização (`PD-028`) | SaaS multiusuário com isolamento estrito por `usuario_id` em todas as tabelas de domínio (Global Query Filter no EF Core + RLS no PostgreSQL; registro de outro usuário = `404`). Login local (`userName` ou e-mail + senha) com confirmação de e-mail por OTP de 6 dígitos (15 min, 5 tentativas, cooldown 60 s), login social Google e Apple (OAuth 2.0/OIDC), JWT de acesso (1h) + refresh token rotativo revogável no logout; e-mail transacional; logs sem PII. Contrato em `CONTRATOS-API-AUTH.md`. |
| Disponibilidade/backup | Banco com backup e restauração documentados; migrações versionadas; operação reproduzível. |
| PWA (`PD-029`) | Instalável (manifest + service worker) com shell e estáticos em cache; **sem escrita offline no MVP** — operações de escrita exigem conexão com a API SaaS e token válidos; falha de rede gera erro de UI, sem fila local; cache de dados sensíveis proibido; implementação completa na Fase 7. |
| WebView/Capacitor | Preparação sem app nativo no MVP; mesma lógica no backend/frontend web; restringir navegação e plugins; sem expor APIs sensíveis. |
| Portabilidade | Backend e frontend independentes de infraestrutura local; configuração por variáveis de ambiente. |
| Observabilidade | Logs estruturados com `X-Correlation-Id`, health checks, auditoria de importações, erros e eventos de autenticação (sem PII/segredos). |
| LGPD (`PD-028`) | Base legal e consentimento no cadastro (`consentimento_lgpd_em`), minimização de dados, direito de exclusão/anonimização de conta, política de retenção de tokens/OTP e registro de solicitações do titular. |
| Testabilidade | Regras de domínio isoladas, testes de equivalência com a planilha, testes de API e E2E dos fluxos críticos. |

---

## 15. Matriz de rastreabilidade funcional

| Origem | Módulo | Regras | Casos de uso | Pendências (status em 21/12/2026) |
|---|---|---|---|---|
| Aba 1 | M05, M10 | RN-AF-01..07 | UC-07, UC-08, UC-15 | PD-001..005 (abertas) |
| Aba 2 | M03, M04, M10 | RN-PE-01..08, RN-CH-01..05 | UC-05, UC-06, UC-16 | PD-006..009 (**decididas**); PD-010, PD-011 (abertas) |
| Aba 3 | M02, M10 | RN-GE-01..06 | UC-02, UC-03, UC-04 | PD-012 (**decidida**); PD-013..015 (abertas) |
| Aba 4 | M04, M10 | RN-CH-01..05 | UC-06 | PD-006, PD-007 (**decididas**); PD-016 (aberta) |
| Aba 5 | M08, M10 | RN-RP-01..03 | UC-10 | PD-017, PD-018 (**decididas**); PD-019 (aberta) |
| Aba 6 | M08 | RN-ME-01 | UC-09 | PD-020 (aberta) |
| Aba 7 | M08 | RN-AM-01 | UC-11 | PD-020 (aberta) |
| Aba 8 | M03 | RN-PE-09 | UC-05, UC-16 | PD-010 (aberta) |
| Aba 9 | M07 | RN-RX-01..04 | UC-12 | PD-021, PD-022 (abertas) |
| Aba 10 | M09 | RN-AA-01..06 | UC-13 | PD-023 (**decidida**); PD-024 (aberta) |
| Aba 11 | M06 | RN-AS-01..03 | UC-14 | PD-025 (**decidida**); PD-026 (aberta) |
| Transversal | M00 | RN-CT-04 | UC-17 | PD-028, PD-029 (**decididas**) |
| Transversal | M01, todos | RN-CT-01..04 | UC-01, UC-15 | PD-027, PD-030 (**decididas**) |

---

## 16. Decisões da Fase 0 (resolvidas) e pendências remanescentes

As **12 pendências bloqueantes** e `PD-029` foram decididas pelo responsável do produto em **21/12/2026** (Fase 0 concluída). As decisões estão detalhadas em `PENDENCIAS-E-DUVIDAS.md` §3 e §6 e refletidas nos módulos acima e nos demais documentos.

| Bloqueio original | Pendências | Decisão adotada | Módulo afetado | Status |
|---|---|---|---|---|
| Metas de horas e carga semanal | PD-006 | Opção (C) — novos planos com meta própria alinhada à grade; histórico preserva 42h com alerta para 67h | M03, M04, M10 | **Decidida** |
| Metas diárias 6h/8h (50h) × 42h | PD-007 | Opções (A)+(B) — consistência em novos planos; histórico preserva snapshot de 50h com alerta frente a `I2` (42h) | M04, M10 | **Decidida** |
| Estratégia de questões vigente | PD-008 | Opção (C) — estratégias versionadas, apenas uma ativa; `image2` (120q) e `image3` (108q) importadas e rotuladas sem mesclagem | M03 | **Decidida** |
| Blocos de foco | PD-009 | Opção (C) — N itens independentes; 4 disciplinas sem vínculo obrigatório à grade; histórico 3 `POSICAO` + 4 `DISCIPLINA_PRIORIZADA` | M03 | **Decidida** |
| Taxonomia de status (tópicos) | PD-012 | Opção (A) evoluível — `status_texto` livre validado com sugestões na UI | M02 | **Decidida** |
| KPI de PDFs | PD-017 | Opção (A) + métrica complementar — KPI legado 56,94% + Pendentes reais 102/147 (69,39%) como principal | M08, M10 | **Decidida** |
| `D13 = 0` (Arquivologia) | PD-018 | Opção (C) — preserva `pendentes_importado = 0`; calcula `pendentes = 11` na leitura com alerta de divergência | M08, M10 | **Decidida** |
| Pontos Líquidos | PD-023 | Opção (A) — campo manual opcional (`G = 0` automático apenas quando `questoes = 0`) | M09, M10 | **Decidida** |
| Taxonomia de status (revisão de simulados) | PD-025 | Opções (A)+(C) — preserva as 13 grafias originais; novos registros com texto livre + sugestões (datalist) | M06 | **Decidida** |
| Catálogo canônico de disciplinas | PD-027 | Opção (A) — 10 disciplinas canônicas + aliases explícitos (`LP`, `NDA`, `NDC`, `NDP`, `NDPP`, `LE`, `EST`, `RLM`, `INF`, `CG`) + fila de revisão | M01 e todos | **Decidida** |
| Autenticação/escopo de uso | PD-028 | Opções (B)+(C) — SaaS multiusuário, `usuario_id` em todas as tabelas, login local + OTP 6 dígitos + Google/Apple, LGPD | transversal (M00) | **Decidida** |
| Política de importação e erros do Excel | PD-030 | Opção (A) — cache como baseline + recálculo validado + alerta de divergência; idempotência por SHA-256 | M01 | **Decidida** |
| Offline/PWA/WebView | PD-029 | Opção (A) — PWA instalável com shell/estáticos em cache, sem escrita offline no MVP | Frontend / Fase 7 | **Decidida** |

**Pendências abertas remanescentes (17, não bloqueantes de Fase 0):** `PD-001`..`PD-005` (legenda de níveis, exceção `H11`, `F3:F17`, gráficos, numeração de simulados — Fase 4), `PD-010`, `PD-011` (imagens da aba 8 e formatação condicional — Fase 5), `PD-013`..`PD-015` (formatação condicional, semântica das revisões e blocos-modelo — Fase 3), `PD-016` (lacuna de semanas — Fase 3), `PD-019`, `PD-020` (validação da aba 5 e escopo de materiais/análise — Fase 6), `PD-021`, `PD-022` (Raio X — Fase 2), `PD-024` (campos de horas e dia 55 — Fase 6) e `PD-026` (observação “20 Questões” — Fase 4). Elas permanecem documentadas com o dado/fórmula original preservado e alerta/parametrização até a decisão na fase indicada; nenhuma impede o início da Fase 1.
