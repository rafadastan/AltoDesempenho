import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { mensagemErro } from '../../core/format';
import { StudyApiService } from '../../core/study-api.service';
import { EstrategiaOutput } from '../../core/models';

@Component({
  selector: 'app-estrategias-page',
  imports: [FormsModule],
  templateUrl: './estrategias.page.html',
})
export class EstrategiasPage implements OnInit {
  private readonly api = inject(StudyApiService);

  readonly estrategias = signal<EstrategiaOutput[]>([]);
  readonly selecionadaId = signal<string | null>(null);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly sucesso = signal<string | null>(null);

  readonly selecionada = computed(
    () => this.estrategias().find((e) => e.id === this.selecionadaId()) ?? this.estrategias()[0] ?? null,
  );

  readonly dificuldades = ['', 'I', 'II', 'III'];

  nova = { nome: '', versao: '' };
  grupo = { numero: 1, nome: '', totalQuestoes: 0 };
  item = {
    disciplinaTexto: '',
    ordemGlobal: 1,
    quantidadeQuestoes: 10,
    grupoId: '',
    dificuldade: '',
    noCiclo: false,
    ordemCiclo: null as number | null,
  };

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.api.listarEstrategias().subscribe({
      next: (lista) => {
        this.estrategias.set(lista);
        if (!this.selecionadaId() && lista.length > 0) this.selecionadaId.set(lista[0].id);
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
    if (!this.nova.nome.trim() || !this.nova.versao.trim()) {
      this.erro.set('Informe nome e versão da estratégia.');
      return;
    }
    this.salvando.set(true);
    this.api.criarEstrategia({ nome: this.nova.nome.trim(), versao: this.nova.versao.trim() }).subscribe({
      next: (e) => {
        this.salvando.set(false);
        this.sucesso.set('Estratégia criada.');
        this.nova = { nome: '', versao: '' };
        this.selecionadaId.set(e.id);
        this.carregar();
      },
      error: (e) => {
        this.salvando.set(false);
        this.erro.set(mensagemErro(e));
      },
    });
  }

  adicionarGrupo(): void {
    const estrategia = this.selecionada();
    if (!estrategia) return;
    this.limpar();
    if (!this.grupo.nome.trim()) {
      this.erro.set('Informe o nome do grupo.');
      return;
    }
    this.api
      .adicionarGrupoEstrategia(estrategia.id, {
        numero: Number(this.grupo.numero),
        nome: this.grupo.nome.trim(),
        totalQuestoes: Number(this.grupo.totalQuestoes) || 0,
      })
      .subscribe({
        next: () => {
          this.sucesso.set('Grupo adicionado.');
          this.grupo = { numero: this.grupo.numero + 1, nome: '', totalQuestoes: 0 };
          this.carregar();
        },
        error: (e) => this.erro.set(mensagemErro(e)),
      });
  }

  adicionarItem(): void {
    const estrategia = this.selecionada();
    if (!estrategia) return;
    this.limpar();
    if (!this.item.disciplinaTexto.trim()) {
      this.erro.set('Informe a disciplina do item.');
      return;
    }
    this.api
      .adicionarItemEstrategia(estrategia.id, {
        disciplinaTexto: this.item.disciplinaTexto.trim(),
        ordemGlobal: Number(this.item.ordemGlobal),
        quantidadeQuestoes: Number(this.item.quantidadeQuestoes),
        grupoId: this.item.grupoId || null,
        dificuldade: this.item.dificuldade || null,
        noCiclo: this.item.noCiclo,
        ordemCiclo: this.item.ordemCiclo ?? null,
      })
      .subscribe({
        next: () => {
          this.sucesso.set('Item adicionado.');
          this.item.disciplinaTexto = '';
          this.item.ordemGlobal = this.item.ordemGlobal + 1;
          this.carregar();
        },
        error: (e) => this.erro.set(mensagemErro(e)),
      });
  }

  ativar(): void {
    const estrategia = this.selecionada();
    if (!estrategia) return;
    this.limpar();
    this.api.ativarEstrategia(estrategia.id).subscribe({
      next: () => {
        this.sucesso.set('Estratégia ativada.');
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  remover(): void {
    const estrategia = this.selecionada();
    if (!estrategia) return;
    if (!confirm(`Excluir a estratégia "${estrategia.nome}"?`)) return;
    this.limpar();
    this.api.removerEstrategia(estrategia.id).subscribe({
      next: () => {
        this.sucesso.set('Estratégia removida.');
        this.selecionadaId.set(null);
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  nomeGrupo(id: string | null | undefined): string {
    if (!id) return 'Sem grupo';
    return this.selecionada()?.grupos.find((g) => g.id === id)?.nome ?? 'Grupo';
  }

  private limpar(): void {
    this.erro.set(null);
    this.sucesso.set(null);
  }
}
