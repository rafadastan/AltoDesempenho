import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin, of, catchError } from 'rxjs';
import { DIAS_SEMANA, mensagemErro, formatarPercentual, formatarSegundos, textoNivel } from '../../core/format';
import { StudyApiService } from '../../core/study-api.service';
import {
  DesempenhoTopicoOutput,
  DisciplinaOutput,
  EstrategiaOutput,
  PlanoEstudoOutput,
  ProgressoPdfOutput,
  RegistroAulaOutput,
  RegistroHorasOutput,
  SimuladoOutput,
  TopicoOutput,
} from '../../core/models';

interface BarraDia {
  dia: number;
  nome: string;
  segundos: number;
  largura: number;
}

interface BarraDesempenho {
  id: string;
  rotulo: string;
  contexto: string;
  valor: number;
  largura: number;
  alerta: boolean;
}

@Component({
  selector: 'app-dashboard-page',
  imports: [RouterLink],
  templateUrl: './dashboard.page.html',
})
export class DashboardPage implements OnInit {
  private readonly api = inject(StudyApiService);

  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);

  readonly disciplinas = signal<DisciplinaOutput[]>([]);
  readonly topicos = signal<TopicoOutput[]>([]);
  readonly horas = signal<RegistroHorasOutput[]>([]);
  readonly simulados = signal<SimuladoOutput[]>([]);
  readonly pdfs = signal<ProgressoPdfOutput[]>([]);
  readonly desempenhos = signal<DesempenhoTopicoOutput[]>([]);
  readonly aulas = signal<RegistroAulaOutput[]>([]);
  readonly planos = signal<PlanoEstudoOutput[]>([]);
  readonly estrategias = signal<EstrategiaOutput[]>([]);

  readonly planoAtivo = computed(() => this.planos().find((p) => p.ativo) ?? null);
  readonly estrategiaAtiva = computed(() => this.estrategias().find((e) => e.ativa) ?? null);

  /** Registro da semana mais recente, independente da ordem retornada pela API. */
  readonly registroHorasRecente = computed(() => {
    const lista = [...this.horas()];
    lista.sort(
      (a, b) =>
        b.ano - a.ano ||
        b.periodoSemana.localeCompare(a.periodoSemana, 'pt-BR', { numeric: true }),
    );
    return lista[0] ?? null;
  });

  /** Horas estudadas por dia da semana no registro mais recente (dados reais). */
  readonly horasPorDia = computed<BarraDia[]>(() => {
    const registro = this.registroHorasRecente();
    if (!registro) return [];
    const porDia = new Map(registro.dias.map((d) => [d.diaSemana, d.duracaoSegundos]));
    const valores = DIAS_SEMANA.map((d) => Math.max(0, porDia.get(d.valor) ?? 0));
    const maximo = Math.max(0, ...valores);
    return DIAS_SEMANA.map((d, indice) => ({
      dia: d.valor,
      nome: d.nome,
      segundos: valores[indice],
      largura: maximo > 0 ? Math.round((valores[indice] / maximo) * 100) : 0,
    }));
  });

  readonly totalQuestoesSimulados = computed(() => this.simulados().reduce((acc, s) => acc + s.totalQuestoes, 0));
  readonly rendimentoMedioSimulados = computed(() => {
    const total = this.totalQuestoesSimulados();
    if (total === 0) return null;
    const certas = this.simulados().reduce((acc, s) => acc + s.totalCertas, 0);
    return certas / total;
  });

  /** Indicador ponderado global: Σ pendentes ÷ Σ total de PDFs de todos os controles. */
  readonly pendentesPdf = computed(() => {
    const lista = this.pdfs();
    if (lista.length === 0) return null;
    let total = 0;
    let pendentes = 0;
    for (const progresso of lista) {
      for (const item of progresso.itens) {
        total += item.totalPDFs;
        pendentes += item.pendentes ?? Math.max(0, item.totalPDFs - item.lidos);
      }
    }
    if (total > 0) return pendentes / total;
    return lista.reduce((acc, p) => acc + p.indicadorPendentesReais, 0) / lista.length;
  });

  readonly topicosEmAlerta = computed(() => this.desempenhos().filter((d) => d.alertaRendimentoBaixo).length);
  readonly aulasConcluidas = computed(() => this.aulas().filter((a) => a.concluido).length);

  /** Rendimento por tópico acompanhado, com nomes reais de tópico e disciplina. */
  readonly desempenhoPorTopico = computed<BarraDesempenho[]>(() => {
    const mapaTopicos = new Map(this.topicos().map((t) => [t.id, t]));
    const mapaDisciplinas = new Map(this.disciplinas().map((d) => [d.id, d]));
    return this.desempenhos()
      .filter((d) => d.rendimento !== null && d.rendimento !== undefined)
      .map((d) => {
        const valor = Math.max(0, Math.min(1, d.rendimento ?? 0));
        const topico = mapaTopicos.get(d.topicoId);
        const disciplina = mapaDisciplinas.get(d.disciplinaId);
        return {
          id: d.id,
          rotulo: topico?.nome ?? 'Tópico',
          contexto: disciplina?.sigla || disciplina?.nome || '',
          valor,
          largura: Math.round(valor * 100),
          alerta: d.alertaRendimentoBaixo,
        };
      })
      .sort((a, b) => b.valor - a.valor);
  });

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.erro.set(null);
    forkJoin({
      disciplinas: this.api.listarDisciplinas().pipe(catchError(() => of([]))),
      topicos: this.api.listarTopicos().pipe(catchError(() => of([]))),
      horas: this.api.listarHoras().pipe(catchError(() => of([]))),
      simulados: this.api.listarSimulados().pipe(catchError(() => of([]))),
      pdfs: this.api.listarProgressosPdf().pipe(catchError(() => of([]))),
      desempenhos: this.api.listarDesempenhos().pipe(catchError(() => of([]))),
      aulas: this.api.listarRegistrosAula().pipe(catchError(() => of([]))),
      planos: this.api.listarPlanos().pipe(catchError(() => of([]))),
      estrategias: this.api.listarEstrategias().pipe(catchError(() => of([]))),
    }).subscribe({
      next: (r) => {
        this.disciplinas.set(r.disciplinas);
        this.topicos.set(r.topicos);
        this.horas.set(r.horas);
        this.simulados.set(r.simulados);
        this.pdfs.set(r.pdfs);
        this.desempenhos.set(r.desempenhos);
        this.aulas.set(r.aulas);
        this.planos.set(r.planos);
        this.estrategias.set(r.estrategias);
        this.carregando.set(false);
      },
      error: (e) => {
        this.erro.set(mensagemErro(e));
        this.carregando.set(false);
      },
    });
  }

  protected readonly formatarPercentual = formatarPercentual;
  protected readonly formatarSegundos = formatarSegundos;
  protected readonly textoNivel = textoNivel;
}
