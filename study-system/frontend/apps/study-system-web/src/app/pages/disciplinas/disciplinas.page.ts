import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { mensagemErro } from '../../core/format';
import { StudyApiService } from '../../core/study-api.service';
import { DisciplinaOutput } from '../../core/models';

@Component({
  selector: 'app-disciplinas-page',
  imports: [FormsModule],
  templateUrl: './disciplinas.page.html',
})
export class DisciplinasPage implements OnInit {
  private readonly api = inject(StudyApiService);

  readonly disciplinas = signal<DisciplinaOutput[]>([]);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly sucesso = signal<string | null>(null);
  readonly editandoId = signal<string | null>(null);
  readonly aliasDisciplinaId = signal<string | null>(null);

  form = { nome: '', sigla: '', ordemEstrategia: null as number | null };
  aliasTexto = '';

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.api.listarDisciplinas().subscribe({
      next: (lista) => {
        this.disciplinas.set(lista);
        this.carregando.set(false);
      },
      error: (e) => {
        this.erro.set(mensagemErro(e));
        this.carregando.set(false);
      },
    });
  }

  salvar(): void {
    this.limparMensagens();
    if (!this.form.nome.trim()) {
      this.erro.set('Informe o nome da disciplina.');
      return;
    }
    const body = {
      nome: this.form.nome.trim(),
      sigla: this.form.sigla.trim() || null,
      ordemEstrategia: this.form.ordemEstrategia ?? null,
    };
    this.salvando.set(true);
    const id = this.editandoId();
    const req = id ? this.api.atualizarDisciplina(id, body) : this.api.criarDisciplina(body);
    req.subscribe({
      next: () => {
        this.salvando.set(false);
        this.sucesso.set(id ? 'Disciplina atualizada.' : 'Disciplina criada.');
        this.cancelarEdicao();
        this.carregar();
      },
      error: (e: HttpErrorResponse) => {
        this.salvando.set(false);
        this.erro.set(mensagemErro(e));
      },
    });
  }

  editar(d: DisciplinaOutput): void {
    this.limparMensagens();
    this.editandoId.set(d.id);
    this.form = { nome: d.nome, sigla: d.sigla ?? '', ordemEstrategia: d.ordemEstrategia ?? null };
  }

  cancelarEdicao(): void {
    this.editandoId.set(null);
    this.form = { nome: '', sigla: '', ordemEstrategia: null };
  }

  desativar(d: DisciplinaOutput): void {
    if (!confirm(`Desativar a disciplina "${d.nome}"?`)) return;
    this.limparMensagens();
    this.api.desativarDisciplina(d.id).subscribe({
      next: () => {
        this.sucesso.set('Disciplina desativada.');
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  abrirAlias(id: string): void {
    this.aliasDisciplinaId.set(this.aliasDisciplinaId() === id ? null : id);
    this.aliasTexto = '';
  }

  adicionarAlias(d: DisciplinaOutput): void {
    this.limparMensagens();
    if (!this.aliasTexto.trim()) {
      this.erro.set('Informe o alias.');
      return;
    }
    this.api.adicionarAlias(d.id, this.aliasTexto.trim()).subscribe({
      next: () => {
        this.sucesso.set('Alias adicionado.');
        this.aliasTexto = '';
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  private limparMensagens(): void {
    this.erro.set(null);
    this.sucesso.set(null);
  }
}
