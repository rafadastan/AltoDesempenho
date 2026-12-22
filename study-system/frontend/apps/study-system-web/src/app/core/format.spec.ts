import {
  formatarData,
  formatarHora,
  formatarPercentual,
  formatarSegundos,
  horaParaSegundos,
  nomeDia,
  parseDuracaoParaSegundos,
  textoNivel,
} from './format';

describe('format', () => {
  it('formata segundos em horas e minutos', () => {
    expect(formatarSegundos(3600)).toBe('1h 00min');
    expect(formatarSegundos(3 * 3600 + 20 * 60)).toBe('3h 20min');
    expect(formatarSegundos(90)).toBe('1min');
    expect(formatarSegundos(-600)).toBe('-10min');
    expect(formatarSegundos(null)).toBe('—');
  });

  it('interpreta durações informadas pelo usuário', () => {
    expect(parseDuracaoParaSegundos('2h')).toBe(7200);
    expect(parseDuracaoParaSegundos('1h 30min')).toBe(5400);
    expect(parseDuracaoParaSegundos('90')).toBe(5400);
    expect(parseDuracaoParaSegundos('45min')).toBe(2700);
    expect(parseDuracaoParaSegundos('')).toBe(0);
  });

  it('converte horários e formata percentuais', () => {
    expect(horaParaSegundos('08:30')).toBe(8 * 3600 + 30 * 60);
    expect(formatarHora('08:30:00')).toBe('08:30');
    expect(formatarPercentual(0.8)).toBe('80,0%');
    expect(formatarPercentual(null)).toBe('—');
  });

  it('formata datas e níveis de desempenho', () => {
    expect(formatarData('2026-12-22')).toBe('22/12/2026');
    expect(textoNivel('Nivel1')).toBe('Nível 1');
    expect(textoNivel('Nivel2')).toBe('Nível 2');
    expect(textoNivel('Nivel3')).toBe('Nível 3');
    expect(nomeDia(1)).toBe('Segunda');
    expect(nomeDia(7)).toBe('Domingo');
  });
});
