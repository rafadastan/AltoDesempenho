import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { formatarPercentual, mensagemErro } from '../../core/format';
import { StudyApiService } from '../../core/study-api.service';
import { DesempenhoTopicoOutput, DisciplinaOutput, TopicoOutput } from '../../core/models';

@Component({
  selector: 'app-desempenho-page',
  imports: [FormsModule],
  templateUrl: './desempenho.page.html',
})
export class DesempenhoPage implements OnInit {
  private readonly api = inject(StudyApiService);

  readonly disciplinas = signal<DisciplinaOutput[]>([]);
  readonly topicos = signal<TopicoOutput[]>([]);
  readonly desempenhos = signal<DesempenhoTopicoOutput[]>([]);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly sucesso = signal<string | null>(null);
  readonly filtroDisciplinaId = signal('');
  readonly editandoId = signal<string | null>(null);

  readonly revisoes = [1, 2, 3, 4, 5];

  topicosDaDisciplina(): TopicoOutput[] {
    return this.topicos().filter((t) => !this.form.disciplinaId || t.disciplinaId === this.form.disciplinaId);
  }

  form = {
    disciplinaId: '',
    topicoId: '',
    totalQuestoes: 0,
    certas: 0,
    erradas: 0,
    brancas: 0,
    statusTexto: '',
  };

  ngOnInit(): void {
    this.api.listarDisciplinas().subscribe({
      next: (lista) => {
        this.disciplinas.set(lista);
        if (lista.length > 0) this.form.disciplinaId = lista[0].id;
        this.api.listarTopicos().subscribe({
          next: (topicos) => {
            this.topicos.set(topicos);
            if (topicos.length > 0 && !this.form.topicoId) this.form.topicoId = topicos[0].id;
            this.carregar();
          },
          error: (e) => {
            this.erro.set(mensagemErro(e));
            this.carregar();
          },
        });
      },
      error: (e) => {
        this.erro.set(mensagemErro(e));
        this.carregando.set(false);
      },
    });
  }

  carregar(): void {
    this.carregando.set(true);
    this.api.listarDesempenhos(this.filtroDisciplinaId() || undefined).subscribe({
      next: (lista) => {
        this.desempenhos.set(lista);
        this.carregando.set(false);
      },
      error: (e) => {
        this.erro.set(mensagemErro(e));
        this.carregando.set(false);
      },
    });
  }

  nomeDisciplina(id: string): string {
    return this.disciplinas().find((d) => d.id === id)?.nome ?? '—';
  }

  nomeTopico(id: string): string {
    return this.topicos().find((t) => t.id === id)?.nome ?? '—';
  }

  salvar(): void {
    this.limpar();
    if (!this.form.topicoId || !this.form.disciplinaId) {
      this.erro.set('Selecione a disciplina e o tópico.');
      return;
    }
    const body = {
      topicoId: this.form.topicoId,
      disciplinaId: this.form.disciplinaId,
      totalQuestoes: Number(this.form.totalQuestoes) || 0,
      certas: Number(this.form.certas) || 0,
      erradas: Number(this.form.erradas) || 0,
      brancas: Number(this.form.brancas) || 0,
      statusTexto: this.form.statusTexto.trim() || null,
    };
    this.salvando.set(true);
    const id = this.editandoId();
    const req = id ? this.api.atualizarDesempenho(id, body) : this.api.criarDesempenho(body);
    req.subscribe({
      next: () => {
        this.salvando.set(false);
        this.sucesso.set(id ? 'Desempenho atualizado.' : 'Desempenho registrado.');
        this.cancelarEdicao();
        this.carregar();
      },
      error: (e) => {
        this.salvando.set(false);
        this.erro.set(mensagemErro(e));
      },
    });
  }

  editar(d: DesempenhoTopicoOutput): void {
    this.limpar();
    this.editandoId.set(d.id);
    this.form = {
      disciplinaId: d.disciplinaId,
      topicoId: d.topicoId,
      totalQuestoes: d.totalQuestoes,
      certas: d.certas,
      erradas: d.erradas,
      brancas: d.brancas,
      statusTexto: d.statusTexto ?? '',
    };
  }

  cancelarEdicao(): void {
    this.editandoId.set(null);
    this.form = {
      disciplinaId: this.form.disciplinaId,
      topicoId: this.form.topicoId,
      totalQuestoes: 0,
      certas: 0,
      erradas: 0,
      brancas: 0,
      statusTexto: '',
    };
  }

  revisaoConcluida(d: DesempenhoTopicoOutput, numero: number): boolean {
    return d.revisoes.find((r) => r.numero === numero)?.concluida ?? false;
  }

  alternarRevisao(d: DesempenhoTopicoOutput, numero: number): void {
    this.limpar();
    const concluida = !this.revisaoConcluida(d, numero);
    const hoje = new Date().toISOString().substring(0, 10);
    this.api.marcarRevisao(d.id, numero, { concluida, data: concluida ? hoje : null }).subscribe({
      next: () => {
        this.sucesso.set(`Revisão ${numero} ${concluida ? 'marcada' : 'desmarcada'}.`);
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  protected readonly formatarPercentual = formatarPercentual;

  private limpar(): void {
    this.erro.set(null);
    this.sucesso.set(null);
  }
}
