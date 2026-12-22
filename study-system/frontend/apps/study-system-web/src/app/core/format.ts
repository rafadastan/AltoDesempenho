export const DIAS_SEMANA: { valor: number; nome: string }[] = [
  { valor: 1, nome: 'Segunda' },
  { valor: 2, nome: 'Terça' },
  { valor: 3, nome: 'Quarta' },
  { valor: 4, nome: 'Quinta' },
  { valor: 5, nome: 'Sexta' },
  { valor: 6, nome: 'Sábado' },
  { valor: 7, nome: 'Domingo' },
];

export function nomeDia(dia: number): string {
  return DIAS_SEMANA.find((d) => d.valor === dia)?.nome ?? `Dia ${dia}`;
}

/** Segundos -> "3h 20min" */
export function formatarSegundos(segundos: number | null | undefined): string {
  if (segundos === null || segundos === undefined) return '—';
  const sinal = segundos < 0 ? '-' : '';
  const total = Math.abs(Math.round(segundos));
  const h = Math.floor(total / 3600);
  const m = Math.floor((total % 3600) / 60);
  if (h === 0) return `${sinal}${m}min`;
  return `${sinal}${h}h ${String(m).padStart(2, '0')}min`;
}

/** "3h 20min" ou "90" (minutos) -> segundos */
export function parseDuracaoParaSegundos(valor: string | number | null | undefined): number {
  if (valor === null || valor === undefined || valor === '') return 0;
  if (typeof valor === 'number') return Math.round(valor * 60);
  const texto = valor.trim().toLowerCase();
  if (/^\d+$/.test(texto)) return Number(texto) * 60;
  const h = /(\d+)\s*h/.exec(texto);
  const m = /(\d+)\s*(min|m)/.exec(texto);
  return (h ? Number(h[1]) * 3600 : 0) + (m ? Number(m[1]) * 60 : 0);
}

/** "08:00" -> segundos desde meia-noite */
export function horaParaSegundos(hora: string | null | undefined): number {
  if (!hora) return 0;
  const partes = hora.split(':').map(Number);
  return (partes[0] ?? 0) * 3600 + (partes[1] ?? 0) * 60 + (partes[2] ?? 0);
}

export function formatarPercentual(valor: number | null | undefined): string {
  if (valor === null || valor === undefined) return '—';
  return `${(valor * 100).toFixed(1).replace('.', ',')}%`;
}

export function formatarData(valor: string | null | undefined): string {
  if (!valor) return '—';
  const [ano, mes, dia] = valor.substring(0, 10).split('-');
  return dia && mes && ano ? `${dia}/${mes}/${ano}` : valor;
}

export function formatarHora(valor: string | null | undefined): string {
  if (!valor) return '—';
  return valor.substring(0, 5);
}

export function textoNivel(nivel: string | null | undefined): string {
  switch (nivel) {
    case 'Nivel1':
      return 'Nível 1';
    case 'Nivel2':
      return 'Nível 2';
    case 'Nivel3':
      return 'Nível 3';
    default:
      return nivel ?? '—';
  }
}

export function mensagemErro(erro: unknown): string {
  const e = erro as { status?: number; error?: unknown; message?: string };
  if (e?.status === 0) return 'Não foi possível conectar ao servidor. Verifique sua conexão.';
  const corpo = e?.error as Record<string, unknown> | string | null;
  if (typeof corpo === 'string' && corpo.trim()) return corpo;
  if (corpo && typeof corpo === 'object') {
    const detail = corpo['detail'];
    if (typeof detail === 'string' && detail.trim()) return detail;
    const errors = corpo['errors'] as Record<string, string[] | string> | undefined;
    if (errors) {
      const primeiro = Object.values(errors).flat()[0];
      if (primeiro) return String(primeiro);
    }
    const title = corpo['title'];
    if (typeof title === 'string' && title.trim()) return title;
  }
  if (e?.status === 401) return 'Sessão expirada. Faça login novamente.';
  return e?.message || 'Ocorreu um erro inesperado.';
}
