import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { mensagemErro } from '../../core/format';
import { StudyApiService } from '../../core/study-api.service';
import { ChecklistOutput } from '../../core/models';

@Component({
  selector: 'app-checklists-page',
  imports: [FormsModule],
  templateUrl: './checklists.page.html',
})
export class ChecklistsPage implements OnInit {
  private readonly api = inject(StudyApiService);

  readonly checklists = signal<ChecklistOutput[]>([]);
  readonly selecionadoId = signal<string | null>(null);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly sucesso = signal<string | null>(null);

  readonly selecionado = computed(
    () => this.checklists().find((c) => c.id === this.selecionadoId()) ?? this.checklists()[0] ?? null,
  );

  novo = { nome: '', observacao: '' };
  item = { ordem: 1, disciplinaTexto: '', topicoTexto: '', statusTexto: '', observacao: '' };
  statusEdicao = new Map<string, string>();

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.api.listarChecklists().subscribe({
      next: (lista) => {
        this.checklists.set(lista);
        if (!this.selecionadoId() && lista.length > 0) this.selecionadoId.set(lista[0].id);
        for (const c of lista) {
          for (const i of c.itens) {
            if (!this.statusEdicao.has(i.id)) this.statusEdicao.set(i.id, i.statusTexto ?? '');
          }
        }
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
    if (!this.novo.nome.trim()) {
      this.erro.set('Informe o nome do checklist.');
      return;
    }
    this.salvando.set(true);
    this.api.criarChecklist({ nome: this.novo.nome.trim(), observacao: this.novo.observacao.trim() || null }).subscribe({
      next: (c) => {
        this.salvando.set(false);
        this.sucesso.set('Checklist criado.');
        this.novo = { nome: '', observacao: '' };
        this.selecionadoId.set(c.id);
        this.carregar();
      },
      error: (e) => {
        this.salvando.set(false);
        this.erro.set(mensagemErro(e));
      },
    });
  }

  adicionarItem(): void {
    const checklist = this.selecionado();
    if (!checklist) return;
    this.limpar();
    if (!this.item.disciplinaTexto.trim() || !this.item.topicoTexto.trim()) {
      this.erro.set('Informe a disciplina e o tópico.');
      return;
    }
    this.api
      .adicionarItemChecklist(checklist.id, {
        ordem: Number(this.item.ordem) || 1,
        disciplinaTexto: this.item.disciplinaTexto.trim(),
        topicoTexto: this.item.topicoTexto.trim(),
        statusTexto: this.item.statusTexto.trim() || null,
        observacao: this.item.observacao.trim() || null,
      })
      .subscribe({
        next: () => {
          this.sucesso.set('Item adicionado ao checklist.');
          this.item = { ...this.item, ordem: this.item.ordem + 1, topicoTexto: '', statusTexto: '', observacao: '' };
          this.carregar();
        },
        error: (e) => this.erro.set(mensagemErro(e)),
      });
  }

  atualizarStatus(checklist: ChecklistOutput, itemId: string): void {
    this.limpar();
    const texto = this.statusEdicao.get(itemId) ?? '';
    this.api.atualizarStatusItemChecklist(checklist.id, itemId, texto.trim() || null).subscribe({
      next: () => {
        this.sucesso.set('Status atualizado.');
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  remover(): void {
    const checklist = this.selecionado();
    if (!checklist) return;
    if (!confirm(`Excluir o checklist "${checklist.nome}"?`)) return;
    this.limpar();
    this.api.removerChecklist(checklist.id).subscribe({
      next: () => {
        this.sucesso.set('Checklist removido.');
        this.selecionadoId.set(null);
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  statusDoItem(itemId: string): string {
    return this.statusEdicao.get(itemId) ?? '';
  }

  definirStatus(itemId: string, valor: string): void {
    this.statusEdicao.set(itemId, valor);
  }

  private limpar(): void {
    this.erro.set(null);
    this.sucesso.set(null);
  }
}
