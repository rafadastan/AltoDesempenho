import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  DIAS_SEMANA,
  formatarPercentual,
  formatarSegundos,
  mensagemErro,
  nomeDia,
  parseDuracaoParaSegundos,
} from '../../core/format';
import { StudyApiService } from '../../core/study-api.service';
import { RegistroHorasOutput } from '../../core/models';

@Component({
  selector: 'app-horas-page',
  imports: [FormsModule],
  templateUrl: './horas.page.html',
})
export class HorasPage implements OnInit {
  private readonly api = inject(StudyApiService);

  readonly registros = signal<RegistroHorasOutput[]>([]);
  readonly selecionadoId = signal<string | null>(null);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly sucesso = signal<string | null>(null);

  readonly selecionado = computed(
    () => this.registros().find((r) => r.id === this.selecionadoId()) ?? this.registros()[0] ?? null,
  );

  readonly dias = DIAS_SEMANA;

  novo = { periodoSemana: '', ano: new Date().getFullYear(), meta: '40h' };
  dia = { diaSemana: 1, duracao: '2h' };

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.api.listarHoras().subscribe({
      next: (lista) => {
        this.registros.set(lista);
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
    if (!this.novo.periodoSemana.trim()) {
      this.erro.set('Informe o período (ex.: 2026-W51).');
      return;
    }
    const meta = parseDuracaoParaSegundos(this.novo.meta);
    if (meta <= 0) {
      this.erro.set('Informe uma meta semanal válida (ex.: 40h).');
      return;
    }
    this.salvando.set(true);
    this.api
      .criarRegistroHoras({
        periodoSemana: this.novo.periodoSemana.trim(),
        ano: Number(this.novo.ano) || new Date().getFullYear(),
        metaSemanalSnapshotSegundos: meta,
      })
      .subscribe({
        next: (r) => {
          this.salvando.set(false);
          this.sucesso.set('Registro semanal criado.');
          this.novo = { periodoSemana: '', ano: new Date().getFullYear(), meta: '40h' };
          this.selecionadoId.set(r.id);
          this.carregar();
        },
        error: (e) => {
          this.salvando.set(false);
          this.erro.set(mensagemErro(e));
        },
      });
  }

  definirDia(): void {
    const reg = this.selecionado();
    if (!reg) return;
    this.limpar();
    const segundos = parseDuracaoParaSegundos(this.dia.duracao);
    if (segundos < 0) {
      this.erro.set('Duração inválida.');
      return;
    }
    this.api.definirDiaHoras(reg.id, { diaSemana: Number(this.dia.diaSemana), duracaoSegundos: segundos }).subscribe({
      next: () => {
        this.sucesso.set('Dia atualizado.');
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  salvar(): void {
    const reg = this.selecionado();
    if (!reg) return;
    this.limpar();
    this.api.salvarRegistroHoras(reg.id).subscribe({
      next: () => {
        this.sucesso.set('Registro salvo e consolidado.');
        this.carregar();
      },
      error: (e) => this.erro.set(mensagemErro(e)),
    });
  }

  duracaoDia(reg: RegistroHorasOutput, dia: number): number {
    return reg.dias.find((d) => d.diaSemana === dia)?.duracaoSegundos ?? 0;
  }

  protected readonly formatarSegundos = formatarSegundos;
  protected readonly formatarPercentual = formatarPercentual;
  protected readonly nomeDia = nomeDia;

  private limpar(): void {
    this.erro.set(null);
    this.sucesso.set(null);
  }
}
