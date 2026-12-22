import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import {
  AnaliseMateriaOutput,
  ChecklistOutput,
  DesempenhoTopicoOutput,
  DisciplinaOutput,
  EstrategiaOutput,
  ItemRaioXOutput,
  MaterialOutput,
  PlanoEstudoOutput,
  ProgressoPdfOutput,
  RegistroAulaOutput,
  RegistroHorasOutput,
  SimuladoOutput,
  SnapshotRaioXOutput,
  TopicoOutput,
} from './models';

@Injectable({ providedIn: 'root' })
export class StudyApiService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiUrl;

  // ----- Conteúdo programático -----
  listarDisciplinas(): Observable<DisciplinaOutput[]> {
    return this.http.get<DisciplinaOutput[]>(`${this.base}/disciplinas`);
  }
  criarDisciplina(body: { nome: string; sigla?: string | null; ordemEstrategia?: number | null }): Observable<DisciplinaOutput> {
    return this.http.post<DisciplinaOutput>(`${this.base}/disciplinas`, body);
  }
  atualizarDisciplina(id: string, body: { nome: string; sigla?: string | null; ordemEstrategia?: number | null }): Observable<DisciplinaOutput> {
    return this.http.put<DisciplinaOutput>(`${this.base}/disciplinas/${id}`, body);
  }
  desativarDisciplina(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/disciplinas/${id}`);
  }
  adicionarAlias(id: string, alias: string): Observable<unknown> {
    return this.http.post(`${this.base}/disciplinas/${id}/aliases`, { alias });
  }

  listarTopicos(disciplinaId?: string): Observable<TopicoOutput[]> {
    const query = disciplinaId ? `?disciplinaId=${disciplinaId}` : '';
    return this.http.get<TopicoOutput[]>(`${this.base}/topicos${query}`);
  }
  criarTopico(body: { disciplinaId: string; nome: string; ordem: number }): Observable<TopicoOutput> {
    return this.http.post<TopicoOutput>(`${this.base}/topicos`, body);
  }
  renomearTopico(id: string, nome: string): Observable<TopicoOutput> {
    return this.http.put<TopicoOutput>(`${this.base}/topicos/${id}/nome`, { nome });
  }
  desativarTopico(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/topicos/${id}`);
  }

  listarSnapshots(): Observable<SnapshotRaioXOutput[]> {
    return this.http.get<SnapshotRaioXOutput[]>(`${this.base}/raio-x-pf/snapshots`);
  }
  obterSnapshot(id: string): Observable<SnapshotRaioXOutput> {
    return this.http.get<SnapshotRaioXOutput>(`${this.base}/raio-x-pf/snapshots/${id}`);
  }
  criarSnapshot(snapshot: { nome: string; descricao?: string | null; origem?: string | null; dataReferencia?: string | null }, itens?: unknown[]): Observable<SnapshotRaioXOutput> {
    return this.http.post<SnapshotRaioXOutput>(`${this.base}/raio-x-pf/snapshots`, { snapshot, itens });
  }
  adicionarItemSnapshot(id: string, item: unknown): Observable<ItemRaioXOutput> {
    return this.http.post<ItemRaioXOutput>(`${this.base}/raio-x-pf/snapshots/${id}/itens`, item);
  }
  recalcularSnapshot(id: string): Observable<SnapshotRaioXOutput> {
    return this.http.post<SnapshotRaioXOutput>(`${this.base}/raio-x-pf/snapshots/${id}/recalcular`, {});
  }

  // ----- Planejamento -----
  listarPlanos(): Observable<PlanoEstudoOutput[]> {
    return this.http.get<PlanoEstudoOutput[]>(`${this.base}/planos-estudo`);
  }
  criarPlano(body: { nome: string; metaSemanalSegundos: number }): Observable<PlanoEstudoOutput> {
    return this.http.post<PlanoEstudoOutput>(`${this.base}/planos-estudo`, body);
  }
  adicionarMetaDia(planoId: string, body: { diaSemana: number; metaSegundos: number }): Observable<unknown> {
    return this.http.post(`${this.base}/planos-estudo/${planoId}/metas-dia`, body);
  }
  adicionarBlocoHorario(planoId: string, body: unknown): Observable<unknown> {
    return this.http.post(`${this.base}/planos-estudo/${planoId}/blocos-horario`, body);
  }
  removerBlocoHorario(planoId: string, blocoId: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/planos-estudo/${planoId}/blocos-horario/${blocoId}`);
  }
  adicionarBlocoFoco(planoId: string, body: unknown): Observable<unknown> {
    return this.http.post(`${this.base}/planos-estudo/${planoId}/blocos-foco`, body);
  }
  publicarPlano(planoId: string): Observable<PlanoEstudoOutput> {
    return this.http.post<PlanoEstudoOutput>(`${this.base}/planos-estudo/${planoId}/publicar`, {});
  }
  desativarPlano(planoId: string): Observable<void> {
    return this.http.post<void>(`${this.base}/planos-estudo/${planoId}/desativar`, {});
  }

  listarEstrategias(): Observable<EstrategiaOutput[]> {
    return this.http.get<EstrategiaOutput[]>(`${this.base}/estrategias-questoes`);
  }
  criarEstrategia(body: { nome: string; versao: string }): Observable<EstrategiaOutput> {
    return this.http.post<EstrategiaOutput>(`${this.base}/estrategias-questoes`, body);
  }
  adicionarGrupoEstrategia(id: string, body: unknown): Observable<unknown> {
    return this.http.post(`${this.base}/estrategias-questoes/${id}/grupos`, body);
  }
  adicionarItemEstrategia(id: string, body: unknown): Observable<unknown> {
    return this.http.post(`${this.base}/estrategias-questoes/${id}/itens`, body);
  }
  ativarEstrategia(id: string): Observable<EstrategiaOutput> {
    return this.http.post<EstrategiaOutput>(`${this.base}/estrategias-questoes/${id}/ativar`, {});
  }
  removerEstrategia(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/estrategias-questoes/${id}`);
  }

  // ----- Acompanhamento -----
  listarHoras(): Observable<RegistroHorasOutput[]> {
    return this.http.get<RegistroHorasOutput[]>(`${this.base}/controle-horas`);
  }
  criarRegistroHoras(body: unknown): Observable<RegistroHorasOutput> {
    return this.http.post<RegistroHorasOutput>(`${this.base}/controle-horas`, body);
  }
  definirDiaHoras(id: string, body: { diaSemana: number; duracaoSegundos: number }): Observable<RegistroHorasOutput> {
    return this.http.put<RegistroHorasOutput>(`${this.base}/controle-horas/${id}/dias`, body);
  }
  salvarRegistroHoras(id: string): Observable<RegistroHorasOutput> {
    return this.http.post<RegistroHorasOutput>(`${this.base}/controle-horas/${id}/salvar`, {});
  }

  listarDesempenhos(disciplinaId?: string): Observable<DesempenhoTopicoOutput[]> {
    const query = disciplinaId ? `?disciplinaId=${disciplinaId}` : '';
    return this.http.get<DesempenhoTopicoOutput[]>(`${this.base}/desempenhos-topico${query}`);
  }
  criarDesempenho(body: unknown): Observable<DesempenhoTopicoOutput> {
    return this.http.post<DesempenhoTopicoOutput>(`${this.base}/desempenhos-topico`, body);
  }
  atualizarDesempenho(id: string, body: unknown): Observable<DesempenhoTopicoOutput> {
    return this.http.put<DesempenhoTopicoOutput>(`${this.base}/desempenhos-topico/${id}`, body);
  }
  marcarRevisao(id: string, numero: number, body: { concluida: boolean; data?: string | null }): Observable<DesempenhoTopicoOutput> {
    return this.http.put<DesempenhoTopicoOutput>(`${this.base}/desempenhos-topico/${id}/revisoes/${numero}`, body);
  }

  listarRegistrosAula(): Observable<RegistroAulaOutput[]> {
    return this.http.get<RegistroAulaOutput[]>(`${this.base}/registros-aula`);
  }
  criarRegistroAula(body: unknown): Observable<RegistroAulaOutput> {
    return this.http.post<RegistroAulaOutput>(`${this.base}/registros-aula`, body);
  }
  atualizarVideoAula(id: string, videoAulaSegundos: number): Observable<RegistroAulaOutput> {
    return this.http.put<RegistroAulaOutput>(`${this.base}/registros-aula/${id}/videoaula`, { videoAulaSegundos });
  }
  definirQuestoesAula(id: string, questoes: number | null, pontosLiquidos: number | null): Observable<RegistroAulaOutput> {
    return this.http.put<RegistroAulaOutput>(`${this.base}/registros-aula/${id}/questoes`, { questoes, pontosLiquidos });
  }
  definirHorasAula(id: string, horasLiquidas: number | null, horasEstudadas: number | null): Observable<RegistroAulaOutput> {
    return this.http.put<RegistroAulaOutput>(`${this.base}/registros-aula/${id}/horas`, { horasLiquidas, horasEstudadas });
  }

  // ----- Avaliação -----
  listarSimulados(): Observable<SimuladoOutput[]> {
    return this.http.get<SimuladoOutput[]>(`${this.base}/simulados`);
  }
  criarSimulado(body: { titulo: string; data?: string | null }): Observable<SimuladoOutput> {
    return this.http.post<SimuladoOutput>(`${this.base}/simulados`, body);
  }
  adicionarResultadoSimulado(id: string, body: unknown): Observable<SimuladoOutput> {
    return this.http.post<SimuladoOutput>(`${this.base}/simulados/${id}/resultados`, body);
  }
  removerSimulado(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/simulados/${id}`);
  }

  listarChecklists(): Observable<ChecklistOutput[]> {
    return this.http.get<ChecklistOutput[]>(`${this.base}/checklists-revisao-simulado`);
  }
  criarChecklist(body: { nome: string; observacao?: string | null }): Observable<ChecklistOutput> {
    return this.http.post<ChecklistOutput>(`${this.base}/checklists-revisao-simulado`, body);
  }
  adicionarItemChecklist(id: string, body: unknown): Observable<ChecklistOutput> {
    return this.http.post<ChecklistOutput>(`${this.base}/checklists-revisao-simulado/${id}/itens`, body);
  }
  atualizarStatusItemChecklist(id: string, itemId: string, statusTexto: string | null): Observable<ChecklistOutput> {
    return this.http.put<ChecklistOutput>(`${this.base}/checklists-revisao-simulado/${id}/itens/${itemId}/status`, { statusTexto });
  }
  removerChecklist(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/checklists-revisao-simulado/${id}`);
  }

  // ----- Materiais / leitura -----
  listarMateriais(q?: string): Observable<MaterialOutput[]> {
    const query = q ? `?q=${encodeURIComponent(q)}` : '';
    return this.http.get<MaterialOutput[]>(`${this.base}/materiais-estudo${query}`);
  }
  criarMaterial(body: unknown): Observable<MaterialOutput> {
    return this.http.post<MaterialOutput>(`${this.base}/materiais-estudo`, body);
  }
  atualizarMaterial(id: string, body: unknown): Observable<MaterialOutput> {
    return this.http.put<MaterialOutput>(`${this.base}/materiais-estudo/${id}`, body);
  }
  removerMaterial(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/materiais-estudo/${id}`);
  }

  listarProgressosPdf(): Observable<ProgressoPdfOutput[]> {
    return this.http.get<ProgressoPdfOutput[]>(`${this.base}/progresso-pdfs`);
  }
  criarProgressoPdf(nome: string): Observable<ProgressoPdfOutput> {
    return this.http.post<ProgressoPdfOutput>(`${this.base}/progresso-pdfs`, { nome });
  }
  adicionarItemProgressoPdf(id: string, body: unknown): Observable<ProgressoPdfOutput> {
    return this.http.post<ProgressoPdfOutput>(`${this.base}/progresso-pdfs/${id}/itens`, body);
  }
  atualizarItemProgressoPdf(id: string, itemId: string, body: unknown): Observable<ProgressoPdfOutput> {
    return this.http.put<ProgressoPdfOutput>(`${this.base}/progresso-pdfs/${id}/itens/${itemId}`, body);
  }

  listarAnalises(): Observable<AnaliseMateriaOutput[]> {
    return this.http.get<AnaliseMateriaOutput[]>(`${this.base}/analises-materias`);
  }
  criarAnalise(body: unknown): Observable<AnaliseMateriaOutput> {
    return this.http.post<AnaliseMateriaOutput>(`${this.base}/analises-materias`, body);
  }
  atualizarAnalise(id: string, body: unknown): Observable<AnaliseMateriaOutput> {
    return this.http.put<AnaliseMateriaOutput>(`${this.base}/analises-materias/${id}`, body);
  }
  removerAnalise(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/analises-materias/${id}`);
  }
}
