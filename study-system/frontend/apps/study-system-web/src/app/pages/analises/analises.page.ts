import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { formatarData, mensagemErro } from '../../core/format';
import { StudyApiService } from '../../core/study-api.service';
import { AnaliseMateriaOutput } from '../../core/models';

@Component({
  selector: 'app-analises-page',
  imports: [FormsModule],
  templateUrl: './analises.page.html',
})
export class AnalisesPage implements OnInit {
  private readonly api = inject(StudyApiService);

  readonly analises = signal<AnaliseMateriaOutput[]>([]);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly sucesso = signal<string | null>(null);
  readonly editandoId = signal<string | null>(null);

  form = {
    temaPDF: '',
    disciplinaTexto: '',
    dataInicio: '',
    dataTermino: '',
    statusTexto: '',
    ultimaRevisao: '',
    observacoes: '',
  };

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.api.listarAnalises().subscribe({
      next: (lista) => {
        this.analises.set(lista);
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
    if (!this.form.temaPDF.trim() || !this.form.disciplinaTexto.trim()) {
      this.erro.set('Informe o tema do PDF e a disciplina.');
      return;
    }
    const body = {
      temaPDF: this.form.temaPDF.trim(),
      disciplinaTexto: this.form.disciplinaTexto.trim(),
      dataInicio: this.form.dataInicio || null,
      dataTermino: this.form.dataTermino || null,
      statusTexto: this.form.statusTexto.trim() || null,
      ultimaRevisao: this.form.ultimaRevisao || null,
      observacoes: this.form.observacoes.trim() || null,
    };
    this.salvando.set(true);
    const id = this.editandoId();
    const req = id ? this.api.atualizarAnalise(id, body) : this.api.criarAnalise(body);
    req.subscribe({
      next: () => {
        this.salvando.set(false);
        this.sucesso.set(id ? 'Análise atualizada.' : 'Análise registrada.');
        this.cancelarEdicao();
        this.carregar();
      },
      error: (e) => {
        this.salvando.set(false);
        this.erro.set(mensagemErro(e));
      },
    });
  }

  editar(a: AnaliseMateriaOutput): void {
    this.limpar();
    this.editandoId.set(a.id);
    this.form = {
      temaPDF: a.temaPDF,
      disciplinaTexto: a.disciplinaTexto,
      dataInicio: a.dataInicio ?? '',
      dataTermino: a.dataTermino ?? '',
      statusTexto: a.statusTexto ?? '',
      ultimaRevisao: a.ultimaRevisao ?? '',
      observacoes: a.observacoes ?? '',
    };
  }

  cancelarEdicao(): void {
    this.editandoId.set(null);
    this.form = {
      temaPDF: '',
      disciplinaTexto: '',
      dataInicio: '',
      dataTermino: '',
      statusTexto: '',
      ultimaRevisao: '',
      observacoes: '',
    };
  }

  remover(a: AnaliseMateriaOutput): void {
    if (!confirm(`Remover a análise "${a.temaPDF}"?`)) return;
    this.limpar();
    this.api.removerAnalise(a.id).subscribe({
      next: () => {
        this.sucesso.set('Análise removida.');
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  protected readonly formatarData = formatarData;

  private limpar(): void {
    this.erro.set(null);
    this.sucesso.set(null);
  }
}
