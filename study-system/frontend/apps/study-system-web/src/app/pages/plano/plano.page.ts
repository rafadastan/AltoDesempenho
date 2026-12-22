import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  DIAS_SEMANA,
  formatarHora,
  formatarSegundos,
  horaParaSegundos,
  mensagemErro,
  nomeDia,
  parseDuracaoParaSegundos,
} from '../../core/format';
import { StudyApiService } from '../../core/study-api.service';
import { PlanoEstudoOutput } from '../../core/models';

@Component({
  selector: 'app-plano-page',
  imports: [FormsModule],
  templateUrl: './plano.page.html',
})
export class PlanoPage implements OnInit {
  private readonly api = inject(StudyApiService);

  readonly planos = signal<PlanoEstudoOutput[]>([]);
  readonly selecionadoId = signal<string | null>(null);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly sucesso = signal<string | null>(null);

  readonly selecionado = computed(() => this.planos().find((p) => p.id === this.selecionadoId()) ?? this.planos()[0] ?? null);

  readonly dias = DIAS_SEMANA;
  readonly tiposAtividade = ['DISCIPLINA', 'REVISAO', 'SIMULADO', 'CORRECAO', 'REDACAO', 'ALMOCO', 'OUTRO'];
  readonly origensFoco = ['POSICAO', 'DISCIPLINA_PRIORIZADA'];

  novoPlano = { nome: '', meta: '40h' };
  metaDia = { diaSemana: 1, duracao: '2h' };
  blocoHorario = { diaSemana: 1, horaInicio: '08:00', horaFim: '10:00', tipoAtividade: 'DISCIPLINA', descricao: '' };
  blocoFoco = { origem: 'POSICAO', ordem: 1, disciplinaTexto: '', carga: '', quantidadeBlocos: 2, duracaoBlocoMinutos: 50 };

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.api.listarPlanos().subscribe({
      next: (lista) => {
        this.planos.set(lista);
        if (!this.selecionadoId() && lista.length > 0) this.selecionadoId.set(lista[0].id);
        this.carregando.set(false);
      },
      error: (e) => {
        this.erro.set(mensagemErro(e));
        this.carregando.set(false);
      },
    });
  }

  criarPlano(): void {
    this.limpar();
    if (!this.novoPlano.nome.trim()) {
      this.erro.set('Informe o nome do plano.');
      return;
    }
    const meta = parseDuracaoParaSegundos(this.novoPlano.meta);
    if (meta <= 0) {
      this.erro.set('Informe uma meta semanal válida (ex.: 40h ou 30h 30min).');
      return;
    }
    this.salvando.set(true);
    this.api.criarPlano({ nome: this.novoPlano.nome.trim(), metaSemanalSegundos: meta }).subscribe({
      next: (plano) => {
        this.salvando.set(false);
        this.sucesso.set('Plano criado.');
        this.novoPlano = { nome: '', meta: '40h' };
        this.selecionadoId.set(plano.id);
        this.carregar();
      },
      error: (e) => {
        this.salvando.set(false);
        this.erro.set(mensagemErro(e));
      },
    });
  }

  adicionarMetaDia(): void {
    const plano = this.selecionado();
    if (!plano) return;
    this.limpar();
    const segundos = parseDuracaoParaSegundos(this.metaDia.duracao);
    if (segundos <= 0) {
      this.erro.set('Informe a meta diária (ex.: 3h ou 90min).');
      return;
    }
    this.api.adicionarMetaDia(plano.id, { diaSemana: Number(this.metaDia.diaSemana), metaSegundos: segundos }).subscribe({
      next: () => {
        this.sucesso.set('Meta diária adicionada.');
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  adicionarBlocoHorario(): void {
    const plano = this.selecionado();
    if (!plano) return;
    this.limpar();
    const inicio = horaParaSegundos(this.blocoHorario.horaInicio);
    const fim = horaParaSegundos(this.blocoHorario.horaFim);
    if (fim <= inicio) {
      this.erro.set('O horário final deve ser posterior ao inicial.');
      return;
    }
    this.api
      .adicionarBlocoHorario(plano.id, {
        diaSemana: Number(this.blocoHorario.diaSemana),
        horaInicio: this.blocoHorario.horaInicio,
        horaFim: this.blocoHorario.horaFim,
        tipoAtividade: this.blocoHorario.tipoAtividade,
        descricao: this.blocoHorario.descricao.trim() || null,
      })
      .subscribe({
        next: () => {
          this.sucesso.set('Bloco de horário adicionado.');
          this.carregar();
        },
        error: (e) => this.erro.set(mensagemErro(e)),
      });
  }

  removerBlocoHorario(blocoId: string): void {
    const plano = this.selecionado();
    if (!plano) return;
    this.limpar();
    this.api.removerBlocoHorario(plano.id, blocoId).subscribe({
      next: () => {
        this.sucesso.set('Bloco removido.');
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  adicionarBlocoFoco(): void {
    const plano = this.selecionado();
    if (!plano) return;
    this.limpar();
    if (!this.blocoFoco.disciplinaTexto.trim()) {
      this.erro.set('Informe a disciplina do bloco de foco.');
      return;
    }
    this.api
      .adicionarBlocoFoco(plano.id, {
        origem: this.blocoFoco.origem,
        ordem: Number(this.blocoFoco.ordem) || 1,
        disciplinaTexto: this.blocoFoco.disciplinaTexto.trim(),
        carga: this.blocoFoco.carga.trim() || null,
        quantidadeBlocos: this.blocoFoco.quantidadeBlocos ?? null,
        duracaoBlocoMinutos: this.blocoFoco.duracaoBlocoMinutos ?? null,
      })
      .subscribe({
        next: () => {
          this.sucesso.set('Bloco de foco adicionado.');
          this.blocoFoco.disciplinaTexto = '';
          this.blocoFoco.carga = '';
          this.carregar();
        },
        error: (e) => this.erro.set(mensagemErro(e)),
      });
  }

  publicar(): void {
    const plano = this.selecionado();
    if (!plano) return;
    this.limpar();
    this.api.publicarPlano(plano.id).subscribe({
      next: () => {
        this.sucesso.set('Plano publicado e ativado.');
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  desativar(): void {
    const plano = this.selecionado();
    if (!plano) return;
    this.limpar();
    this.api.desativarPlano(plano.id).subscribe({
      next: () => {
        this.sucesso.set('Plano desativado.');
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  protected readonly formatarSegundos = formatarSegundos;
  protected readonly formatarHora = formatarHora;
  protected readonly nomeDia = nomeDia;

  private limpar(): void {
    this.erro.set(null);
    this.sucesso.set(null);
  }
}
