import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { mensagemErro } from '../../core/format';
import { StudyApiService } from '../../core/study-api.service';
import { MaterialOutput } from '../../core/models';

@Component({
  selector: 'app-materiais-page',
  imports: [FormsModule],
  templateUrl: './materiais.page.html',
})
export class MateriaisPage implements OnInit {
  private readonly api = inject(StudyApiService);

  readonly materiais = signal<MaterialOutput[]>([]);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly sucesso = signal<string | null>(null);
  readonly editandoId = signal<string | null>(null);

  readonly tiposSugeridos = ['Livro', 'PDF', 'Videoaula', 'Apostila', 'Resumo', 'Legislação', 'Outro'];

  busca = '';
  form = { titulo: '', tipo: 'Livro', disciplinaTexto: '', autorProfessor: '', editora: '', ano: null as number | null };

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.api.listarMateriais(this.busca.trim() || undefined).subscribe({
      next: (lista) => {
        this.materiais.set(lista);
        this.carregando.set(false);
      },
      error: (e) => {
        this.erro.set(mensagemErro(e));
        this.carregando.set(false);
      },
    });
  }

  salvar(): void {
    this.limpar();
    if (!this.form.titulo.trim() || !this.form.tipo.trim()) {
      this.erro.set('Informe título e tipo do material.');
      return;
    }
    const body = {
      titulo: this.form.titulo.trim(),
      tipo: this.form.tipo.trim(),
      disciplinaTexto: this.form.disciplinaTexto.trim() || null,
      autorProfessor: this.form.autorProfessor.trim() || null,
      editora: this.form.editora.trim() || null,
      ano: this.form.ano ? Number(this.form.ano) : null,
    };
    this.salvando.set(true);
    const id = this.editandoId();
    const req = id ? this.api.atualizarMaterial(id, body) : this.api.criarMaterial(body);
    req.subscribe({
      next: () => {
        this.salvando.set(false);
        this.sucesso.set(id ? 'Material atualizado.' : 'Material cadastrado.');
        this.cancelarEdicao();
        this.carregar();
      },
      error: (e) => {
        this.salvando.set(false);
        this.erro.set(mensagemErro(e));
      },
    });
  }

  editar(m: MaterialOutput): void {
    this.limpar();
    this.editandoId.set(m.id);
    this.form = {
      titulo: m.titulo,
      tipo: m.tipo,
      disciplinaTexto: m.disciplinaTexto ?? '',
      autorProfessor: m.autorProfessor ?? '',
      editora: m.editora ?? '',
      ano: m.ano ?? null,
    };
  }

  cancelarEdicao(): void {
    this.editandoId.set(null);
    this.form = { titulo: '', tipo: 'Livro', disciplinaTexto: '', autorProfessor: '', editora: '', ano: null };
  }

  remover(m: MaterialOutput): void {
    if (!confirm(`Remover o material "${m.titulo}"?`)) return;
    this.limpar();
    this.api.removerMaterial(m.id).subscribe({
      next: () => {
        this.sucesso.set('Material removido.');
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  buscar(): void {
    this.carregar();
  }

  private limpar(): void {
    this.erro.set(null);
    this.sucesso.set(null);
  }
}
