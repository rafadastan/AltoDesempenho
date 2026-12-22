import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { formatarData, formatarSegundos, mensagemErro, parseDuracaoParaSegundos } from '../../core/format';
import { StudyApiService } from '../../core/study-api.service';
import { RegistroAulaOutput } from '../../core/models';

@Component({
  selector: 'app-aulas-page',
  imports: [FormsModule],
  templateUrl: './aulas.page.html',
})
export class AulasPage implements OnInit {
  private readonly api = inject(StudyApiService);

  readonly registros = signal<RegistroAulaOutput[]>([]);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly sucesso = signal<string | null>(null);
  readonly editando = signal<RegistroAulaOutput | null>(null);

  readonly concluidas = computed(() => this.registros().filter((r) => r.concluido).length);

  hoje = new Date().toISOString().substring(0, 10);
  novo = { data: this.hoje, diaOriginal: '', videoAula: '1h', totalAula: '10h' };

  edicao = {
    videoAula: '0h',
    questoes: null as number | null,
    pontosLiquidos: null as number | null,
    horasLiquidas: null as number | null,
    horasEstudadas: null as number | null,
  };

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.api.listarRegistrosAula().subscribe({
      next: (lista) => {
        this.registros.set(lista);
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
    if (!this.novo.data) {
      this.erro.set('Informe a data.');
      return;
    }
    const video = parseDuracaoParaSegundos(this.novo.videoAula);
    const total = parseDuracaoParaSegundos(this.novo.totalAula);
    if (total <= 0) {
      this.erro.set('Informe o total da aula (ex.: 10h).');
      return;
    }
    this.salvando.set(true);
    this.api
      .criarRegistroAula({
        data: this.novo.data,
        videoAulaSegundos: video,
        diaOriginal: this.novo.diaOriginal.trim() || null,
        totalAulaSegundos: total,
      })
      .subscribe({
        next: () => {
          this.salvando.set(false);
          this.sucesso.set('Registro de aula criado.');
          this.novo = { data: this.hoje, diaOriginal: '', videoAula: '1h', totalAula: '10h' };
          this.carregar();
        },
        error: (e) => {
          this.salvando.set(false);
          this.erro.set(mensagemErro(e));
        },
      });
  }

  abrirEdicao(r: RegistroAulaOutput): void {
    this.limpar();
    this.editando.set(r);
    this.edicao = {
      videoAula: formatarSegundos(r.videoAulaSegundos),
      questoes: r.questoes ?? null,
      pontosLiquidos: r.pontosLiquidos ?? null,
      horasLiquidas: r.horasLiquidas ?? null,
      horasEstudadas: r.horasEstudadas ?? null,
    };
  }

  fecharEdicao(): void {
    this.editando.set(null);
  }

  salvarEdicao(): void {
    const r = this.editando();
    if (!r) return;
    this.limpar();
    const video = parseDuracaoParaSegundos(this.edicao.videoAula);
    const questoes = this.edicao.questoes === null || (this.edicao.questoes as unknown) === '' ? null : Number(this.edicao.questoes);
    const pontos =
      questoes && questoes > 0 && this.edicao.pontosLiquidos !== null ? Number(this.edicao.pontosLiquidos) : questoes === 0 ? 0 : null;

    this.api.atualizarVideoAula(r.id, video).subscribe({
      next: () => {
        this.api.definirQuestoesAula(r.id, questoes, pontos).subscribe({
          next: () => {
            this.api
              .definirHorasAula(
                r.id,
                this.edicao.horasLiquidas === null ? null : Number(this.edicao.horasLiquidas),
                this.edicao.horasEstudadas === null ? null : Number(this.edicao.horasEstudadas),
              )
              .subscribe({
                next: () => {
                  this.sucesso.set('Registro de aula atualizado.');
                  this.editando.set(null);
                  this.carregar();
                },
                error: (e) => this.erro.set(mensagemErro(e)),
              });
          },
          error: (e) => this.erro.set(mensagemErro(e)),
        });
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  protected readonly formatarSegundos = formatarSegundos;
  protected readonly formatarData = formatarData;

  private limpar(): void {
    this.erro.set(null);
    this.sucesso.set(null);
  }
}
