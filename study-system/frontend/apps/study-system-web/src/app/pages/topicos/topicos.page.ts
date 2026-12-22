import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { mensagemErro } from '../../core/format';
import { StudyApiService } from '../../core/study-api.service';
import { DisciplinaOutput, TopicoOutput } from '../../core/models';

@Component({
  selector: 'app-topicos-page',
  imports: [FormsModule],
  templateUrl: './topicos.page.html',
})
export class TopicosPage implements OnInit {
  private readonly api = inject(StudyApiService);

  readonly disciplinas = signal<DisciplinaOutput[]>([]);
  readonly topicos = signal<TopicoOutput[]>([]);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly sucesso = signal<string | null>(null);
  readonly filtroDisciplinaId = signal<string>('');
  readonly renomeandoId = signal<string | null>(null);

  form = { disciplinaId: '', nome: '', ordem: 1 };
  novoNome = '';

  ngOnInit(): void {
    this.api.listarDisciplinas().subscribe({
      next: (lista) => {
        this.disciplinas.set(lista);
        if (lista.length > 0 && !this.form.disciplinaId) this.form.disciplinaId = lista[0].id;
        this.carregar();
      },
      error: (e) => {
        this.erro.set(mensagemErro(e));
        this.carregando.set(false);
      },
    });
  }

  carregar(): void {
    this.carregando.set(true);
    this.api.listarTopicos(this.filtroDisciplinaId() || undefined).subscribe({
      next: (lista) => {
        this.topicos.set(lista);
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

  criar(): void {
    this.limpar();
    if (!this.form.disciplinaId) {
      this.erro.set('Selecione a disciplina.');
      return;
    }
    if (!this.form.nome.trim()) {
      this.erro.set('Informe o nome do tópico.');
      return;
    }
    this.salvando.set(true);
    this.api
      .criarTopico({
        disciplinaId: this.form.disciplinaId,
        nome: this.form.nome.trim(),
        ordem: Number(this.form.ordem) || 1,
      })
      .subscribe({
        next: () => {
          this.salvando.set(false);
          this.sucesso.set('Tópico criado.');
          this.form.nome = '';
          this.carregar();
        },
        error: (e) => {
          this.salvando.set(false);
          this.erro.set(mensagemErro(e));
        },
      });
  }

  iniciarRenomear(t: TopicoOutput): void {
    this.renomeandoId.set(t.id);
    this.novoNome = t.nome;
  }

  salvarRenomear(t: TopicoOutput): void {
    this.limpar();
    if (!this.novoNome.trim()) {
      this.erro.set('Informe o novo nome.');
      return;
    }
    this.api.renomearTopico(t.id, this.novoNome.trim()).subscribe({
      next: () => {
        this.sucesso.set('Tópico renomeado.');
        this.renomeandoId.set(null);
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  desativar(t: TopicoOutput): void {
    if (!confirm(`Desativar o tópico "${t.nome}"?`)) return;
    this.limpar();
    this.api.desativarTopico(t.id).subscribe({
      next: () => {
        this.sucesso.set('Tópico desativado.');
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  private limpar(): void {
    this.erro.set(null);
    this.sucesso.set(null);
  }
}
