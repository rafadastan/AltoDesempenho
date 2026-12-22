import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { formatarData, formatarPercentual, mensagemErro, textoNivel } from '../../core/format';
import { StudyApiService } from '../../core/study-api.service';
import { DisciplinaOutput, SimuladoOutput } from '../../core/models';

@Component({
  selector: 'app-simulados-page',
  imports: [FormsModule],
  templateUrl: './simulados.page.html',
})
export class SimuladosPage implements OnInit {
  private readonly api = inject(StudyApiService);

  readonly simulados = signal<SimuladoOutput[]>([]);
  readonly disciplinas = signal<DisciplinaOutput[]>([]);
  readonly selecionadoId = signal<string | null>(null);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly sucesso = signal<string | null>(null);

  readonly selecionado = computed(
    () => this.simulados().find((s) => s.id === this.selecionadoId()) ?? this.simulados()[0] ?? null,
  );

  hoje = new Date().toISOString().substring(0, 10);
  novo = { titulo: '', data: this.hoje };
  resultado = {
    ordem: 1,
    disciplinaTexto: '',
    disciplinaId: '',
    totalQuestoes: 10,
    certas: 0,
    erradas: 0,
    usarExcecaoLimite51: false,
  };

  ngOnInit(): void {
    this.api.listarDisciplinas().subscribe({
      next: (lista) => this.disciplinas.set(lista),
      error: () => undefined,
    });
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.api.listarSimulados().subscribe({
      next: (lista) => {
        this.simulados.set(lista);
        if (!this.selecionadoId() && lista.length > 0) this.selecionadoId.set(lista[0].id);
        this.carregando.set(false);
      },
      error: (e) => {
        this.erro.set(mensagemErro(e));
        this.carregando.set(false);
      },
    });
  }

  criar(): void {
    this.limpar();
    if (!this.novo.titulo.trim()) {
      this.erro.set('Informe o título do simulado.');
      return;
    }
    this.salvando.set(true);
    this.api.criarSimulado({ titulo: this.novo.titulo.trim(), data: this.novo.data || null }).subscribe({
      next: (s) => {
        this.salvando.set(false);
        this.sucesso.set('Simulado criado.');
        this.novo = { titulo: '', data: this.hoje };
        this.selecionadoId.set(s.id);
        this.carregar();
      },
      error: (e) => {
        this.salvando.set(false);
        this.erro.set(mensagemErro(e));
      },
    });
  }

  adicionarResultado(): void {
    const sim = this.selecionado();
    if (!sim) return;
    this.limpar();
    if (!this.resultado.disciplinaTexto.trim()) {
      this.erro.set('Informe a disciplina do resultado.');
      return;
    }
    this.api
      .adicionarResultadoSimulado(sim.id, {
        ordem: Number(this.resultado.ordem) || 1,
        disciplinaTexto: this.resultado.disciplinaTexto.trim(),
        totalQuestoes: Number(this.resultado.totalQuestoes) || 0,
        certas: Number(this.resultado.certas) || 0,
        erradas: Number(this.resultado.erradas) || 0,
        disciplinaId: this.resultado.disciplinaId || null,
        usarExcecaoLimite51: this.resultado.usarExcecaoLimite51,
      })
      .subscribe({
        next: () => {
          this.sucesso.set('Resultado adicionado.');
          this.resultado = {
            ...this.resultado,
            ordem: this.resultado.ordem + 1,
            disciplinaTexto: '',
            certas: 0,
            erradas: 0,
            usarExcecaoLimite51: false,
          };
          this.carregar();
        },
        error: (e) => this.erro.set(mensagemErro(e)),
      });
  }

  remover(): void {
    const sim = this.selecionado();
    if (!sim) return;
    if (!confirm(`Excluir o simulado "${sim.titulo}"?`)) return;
    this.limpar();
    this.api.removerSimulado(sim.id).subscribe({
      next: () => {
        this.sucesso.set('Simulado removido.');
        this.selecionadoId.set(null);
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  protected readonly formatarData = formatarData;
  protected readonly formatarPercentual = formatarPercentual;
  protected readonly textoNivel = textoNivel;

  private limpar(): void {
    this.erro.set(null);
    this.sucesso.set(null);
  }
}
