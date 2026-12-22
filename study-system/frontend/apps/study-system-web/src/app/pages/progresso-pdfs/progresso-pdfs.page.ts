import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { formatarData, formatarPercentual, mensagemErro } from '../../core/format';
import { StudyApiService } from '../../core/study-api.service';
import { ItemProgressoPdfOutput, ProgressoPdfOutput } from '../../core/models';

@Component({
  selector: 'app-progresso-pdfs-page',
  imports: [FormsModule],
  templateUrl: './progresso-pdfs.page.html',
})
export class ProgressoPdfsPage implements OnInit {
  private readonly api = inject(StudyApiService);

  readonly progressos = signal<ProgressoPdfOutput[]>([]);
  readonly selecionadoId = signal<string | null>(null);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly sucesso = signal<string | null>(null);
  readonly editandoItem = signal<ItemProgressoPdfOutput | null>(null);

  readonly selecionado = computed(
    () => this.progressos().find((p) => p.id === this.selecionadoId()) ?? this.progressos()[0] ?? null,
  );

  novo = { nome: '' };
  item = { ordem: 1, disciplinaTexto: '', totalPDFs: 10, lidos: 0, ultimaLeitura: '' };
  edicao = { totalPDFs: 0, lidos: 0, ultimaLeitura: '' };

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.api.listarProgressosPdf().subscribe({
      next: (lista) => {
        this.progressos.set(lista);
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
      this.erro.set('Informe o nome do controle de PDFs.');
      return;
    }
    this.salvando.set(true);
    this.api.criarProgressoPdf(this.novo.nome.trim()).subscribe({
      next: (p) => {
        this.salvando.set(false);
        this.sucesso.set('Controle de PDFs criado.');
        this.novo = { nome: '' };
        this.selecionadoId.set(p.id);
        this.carregar();
      },
      error: (e) => {
        this.salvando.set(false);
        this.erro.set(mensagemErro(e));
      },
    });
  }

  adicionarItem(): void {
    const progresso = this.selecionado();
    if (!progresso) return;
    this.limpar();
    if (!this.item.disciplinaTexto.trim()) {
      this.erro.set('Informe a disciplina.');
      return;
    }
    this.api
      .adicionarItemProgressoPdf(progresso.id, {
        ordem: Number(this.item.ordem) || 1,
        disciplinaTexto: this.item.disciplinaTexto.trim(),
        totalPDFs: Number(this.item.totalPDFs) || 0,
        lidos: Number(this.item.lidos) || 0,
        ultimaLeitura: this.item.ultimaLeitura || null,
      })
      .subscribe({
        next: () => {
          this.sucesso.set('Item adicionado. Pendentes = total − lidos.');
          this.item = { ...this.item, ordem: this.item.ordem + 1, disciplinaTexto: '', lidos: 0, ultimaLeitura: '' };
          this.carregar();
        },
        error: (e) => this.erro.set(mensagemErro(e)),
      });
  }

  abrirEdicao(i: ItemProgressoPdfOutput): void {
    this.limpar();
    this.editandoItem.set(i);
    this.edicao = { totalPDFs: i.totalPDFs, lidos: i.lidos, ultimaLeitura: i.ultimaLeitura ?? '' };
  }

  salvarEdicao(): void {
    const progresso = this.selecionado();
    const item = this.editandoItem();
    if (!progresso || !item) return;
    this.limpar();
    this.api
      .atualizarItemProgressoPdf(progresso.id, item.id, {
        totalPDFs: Number(this.edicao.totalPDFs) || 0,
        lidos: Number(this.edicao.lidos) || 0,
        ultimaLeitura: this.edicao.ultimaLeitura || null,
      })
      .subscribe({
        next: () => {
          this.sucesso.set('Item atualizado.');
          this.editandoItem.set(null);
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
