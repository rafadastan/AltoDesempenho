import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { formatarData, formatarPercentual, mensagemErro } from '../../core/format';
import { StudyApiService } from '../../core/study-api.service';
import { SnapshotRaioXOutput } from '../../core/models';

@Component({
  selector: 'app-raio-x-page',
  imports: [FormsModule],
  templateUrl: './raio-x.page.html',
})
export class RaioXPage implements OnInit {
  private readonly api = inject(StudyApiService);

  readonly snapshots = signal<SnapshotRaioXOutput[]>([]);
  readonly selecionadoId = signal<string | null>(null);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly sucesso = signal<string | null>(null);

  readonly selecionado = computed(
    () => this.snapshots().find((s) => s.id === this.selecionadoId()) ?? this.snapshots()[0] ?? null,
  );

  novo = { nome: '', descricao: '', origem: '', dataReferencia: '' };
  item = {
    disciplinaTexto: '',
    ordem: 1,
    topicoTexto: '',
    quantidade: null as number | null,
    revisaoTexto: '',
    revisaoData: '',
  };

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.api.listarSnapshots().subscribe({
      next: (lista) => {
        this.snapshots.set(lista);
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
    if (!this.novo.nome.trim()) {
      this.erro.set('Informe o nome do snapshot.');
      return;
    }
    this.salvando.set(true);
    this.api
      .criarSnapshot({
        nome: this.novo.nome.trim(),
        descricao: this.novo.descricao.trim() || null,
        origem: this.novo.origem.trim() || null,
        dataReferencia: this.novo.dataReferencia || null,
      })
      .subscribe({
        next: (s) => {
          this.salvando.set(false);
          this.sucesso.set('Snapshot criado.');
          this.novo = { nome: '', descricao: '', origem: '', dataReferencia: '' };
          this.selecionadoId.set(s.id);
          this.carregar();
        },
        error: (e) => {
          this.salvando.set(false);
          this.erro.set(mensagemErro(e));
        },
      });
  }

  adicionarItem(): void {
    const snap = this.selecionado();
    if (!snap) return;
    this.limpar();
    if (!this.item.disciplinaTexto.trim() || !this.item.topicoTexto.trim()) {
      this.erro.set('Informe a disciplina e o tópico.');
      return;
    }
    this.api
      .adicionarItemSnapshot(snap.id, {
        disciplinaTexto: this.item.disciplinaTexto.trim(),
        ordem: Number(this.item.ordem) || 1,
        topicoTexto: this.item.topicoTexto.trim(),
        quantidade: this.item.quantidade ?? null,
        revisaoTexto: this.item.revisaoTexto.trim() || null,
        revisaoData: this.item.revisaoData || null,
      })
      .subscribe({
        next: () => {
          this.sucesso.set('Item adicionado. Use "Recalcular percentuais" para atualizar a incidência.');
          this.item.topicoTexto = '';
          this.item.quantidade = null;
          this.item.revisaoTexto = '';
          this.item.revisaoData = '';
          this.carregar();
        },
        error: (e) => this.erro.set(mensagemErro(e)),
      });
  }

  recalcular(): void {
    const snap = this.selecionado();
    if (!snap) return;
    this.limpar();
    this.api.recalcularSnapshot(snap.id).subscribe({
      next: () => {
        this.sucesso.set('Percentuais recalculados.');
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  protected readonly formatarData = formatarData;
  protected readonly formatarPercentual = formatarPercentual;

  private limpar(): void {
    this.erro.set(null);
    this.sucesso.set(null);
  }
}
