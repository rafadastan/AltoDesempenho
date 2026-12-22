// DTOs espelhando StudySystem.Application/DTOs/Dtos.cs

export interface UsuarioOutput {
  id: string;
  nome: string;
  userName: string;
  email: string;
  emailConfirmed: boolean;
  status: string;
  createdAt: string;
}

export interface TokenOutput {
  accessToken: string;
  refreshToken: string;
  expiraEm: string;
  usuario: UsuarioOutput;
}

export interface CadastroInput {
  nome: string;
  userName: string;
  email: string;
  senha: string;
  aceiteLgpd: boolean;
}

export interface LoginInput {
  emailOuUserName: string;
  senha: string;
}

export interface ConfirmarEmailInput {
  email: string;
  codigo: string;
}

// Conteúdo programático
export interface DisciplinaInput {
  nome: string;
  sigla?: string | null;
  ordemEstrategia?: number | null;
}

export interface AliasOutput {
  id: string;
  alias: string;
  origem: string;
  confirmadoPorUsuario: boolean;
}

export interface DisciplinaOutput {
  id: string;
  nome: string;
  nomeNormalizado: string;
  sigla?: string | null;
  ordemEstrategia?: number | null;
  ativo: boolean;
  aliases: AliasOutput[];
}

export interface TopicoInput {
  disciplinaId: string;
  nome: string;
  ordem: number;
}

export interface TopicoOutput {
  id: string;
  disciplinaId: string;
  nome: string;
  nomeNormalizado: string;
  ordem: number;
  ativo: boolean;
}

export interface SnapshotRaioXInput {
  nome: string;
  descricao?: string | null;
  origem?: string | null;
  dataReferencia?: string | null;
}

export interface ItemRaioXInput {
  disciplinaTexto: string;
  ordem: number;
  topicoTexto: string;
  quantidade?: number | null;
  percentual?: number | null;
  percentualAcumulado?: number | null;
  revisaoTexto?: string | null;
  revisaoData?: string | null;
}

export interface ItemRaioXOutput {
  id: string;
  disciplinaTexto: string;
  ordem: number;
  topicoTexto: string;
  quantidade?: number | null;
  percentual?: number | null;
  percentualAcumulado?: number | null;
  revisaoTexto?: string | null;
  revisaoData?: string | null;
}

export interface SnapshotRaioXOutput {
  id: string;
  nome: string;
  descricao?: string | null;
  origem?: string | null;
  dataReferencia?: string | null;
  itens: ItemRaioXOutput[];
}

// Planejamento
export interface PlanoEstudoInput {
  nome: string;
  metaSemanalSegundos: number;
}

export interface MetaDiaOutput {
  diaSemana: number;
  metaSegundos: number;
}

export interface BlocoHorarioOutput {
  id: string;
  diaSemana: number;
  horaInicio: string;
  horaFim: string;
  tipoAtividade: string;
  disciplinaId?: string | null;
  descricao?: string | null;
  ordem: number;
}

export interface BlocoFocoOutput {
  id: string;
  origem: string;
  ordem: number;
  disciplinaTexto: string;
  carga?: string | null;
  quantidadeBlocos?: number | null;
  duracaoBlocoMinutos?: number | null;
}

export interface PlanoEstudoOutput {
  id: string;
  nome: string;
  metaSemanalSegundos: number;
  metaSemanalSnapshotSegundos?: number | null;
  metasDiariasInformadas?: number | null;
  cargaGradeSegundos: number;
  divergenciaMetaCarga: boolean;
  ativo: boolean;
  historico: boolean;
  metasDias: MetaDiaOutput[];
  blocosHorario: BlocoHorarioOutput[];
  blocosFoco: BlocoFocoOutput[];
}

export interface EstrategiaInput {
  nome: string;
  versao: string;
}

export interface GrupoEstrategiaOutput {
  id: string;
  numero: number;
  nome: string;
  totalQuestoes: number;
}

export interface ItemEstrategiaOutput {
  id: string;
  grupoId?: string | null;
  disciplinaTexto: string;
  ordemGlobal: number;
  quantidadeQuestoes: number;
  dificuldade?: string | null;
  noCiclo: boolean;
  ordemCiclo?: number | null;
}

export interface EstrategiaOutput {
  id: string;
  nome: string;
  versao: string;
  ativa: boolean;
  totalQuestoes: number;
  grupos: GrupoEstrategiaOutput[];
  itens: ItemEstrategiaOutput[];
}

// Acompanhamento
export interface DiaHorasOutput {
  diaSemana: number;
  duracaoSegundos: number;
}

export interface RegistroHorasOutput {
  id: string;
  periodoSemana: string;
  ano: number;
  metaSemanalSnapshotSegundos: number;
  horasCumpridasSegundos: number;
  percentualCumprimento?: number | null;
  alertaMeta: boolean;
  dias: DiaHorasOutput[];
}

export interface RevisaoOutput {
  numero: number;
  concluida: boolean;
  data?: string | null;
}

export interface DesempenhoTopicoOutput {
  id: string;
  topicoId: string;
  disciplinaId: string;
  statusTexto?: string | null;
  totalQuestoes: number;
  certas: number;
  erradas: number;
  brancas: number;
  rendimento?: number | null;
  alertaRendimentoBaixo: boolean;
  revisoes: RevisaoOutput[];
}

export interface RegistroAulaOutput {
  id: string;
  data: string;
  diaOriginal?: string | null;
  videoAulaSegundos: number;
  totalAulaSegundos: number;
  concluido: boolean;
  repoAulaSegundos: number;
  questoes?: number | null;
  pontosLiquidos?: number | null;
  horasLiquidas?: number | null;
  horasEstudadas?: number | null;
}

// Avaliação
export interface ResultadoDisciplinaOutput {
  id: string;
  ordem: number;
  disciplinaTexto: string;
  totalQuestoes: number;
  certas: number;
  erradas: number;
  emBranco: number;
  rendimento?: number | null;
  nivel?: string | null;
}

export interface SimuladoOutput {
  id: string;
  titulo: string;
  data?: string | null;
  totalQuestoes: number;
  totalCertas: number;
  totalErradas: number;
  totalEmBranco: number;
  rendimentoTotal?: number | null;
  nivelTotal?: string | null;
  resultados: ResultadoDisciplinaOutput[];
}

export interface ItemChecklistOutput {
  id: string;
  ordem: number;
  disciplinaTexto: string;
  topicoTexto: string;
  statusTexto?: string | null;
  observacao?: string | null;
}

export interface ChecklistOutput {
  id: string;
  nome: string;
  observacao?: string | null;
  itens: ItemChecklistOutput[];
}

// Materiais / Leitura
export interface MaterialOutput {
  id: string;
  titulo: string;
  tipo: string;
  disciplinaTexto: string;
  autorProfessor?: string | null;
  editora?: string | null;
  ano?: number | null;
}

export interface ItemProgressoPdfOutput {
  id: string;
  ordem: number;
  disciplinaTexto: string;
  totalPDFs: number;
  lidos: number;
  pendentes: number;
  pendentesImportado?: number | null;
  haDivergenciaPendentes: boolean;
  progresso?: number | null;
  ultimaLeitura?: string | null;
}

export interface ProgressoPdfOutput {
  id: string;
  nome: string;
  indicadorTotalQueFaltamLegado: number;
  indicadorPendentesReais: number;
  itens: ItemProgressoPdfOutput[];
}

export interface AnaliseMateriaOutput {
  id: string;
  temaPDF: string;
  disciplinaTexto: string;
  dataInicio?: string | null;
  dataTermino?: string | null;
  statusTexto?: string | null;
  ultimaRevisao?: string | null;
  observacoes?: string | null;
}
