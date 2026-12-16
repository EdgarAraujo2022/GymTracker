import { setPerformance, SetPerformance } from './set-performance';

describe('Comparação da série com o planejado', () => {
  it.each<[string, string, number | null, number, number, SetPerformance | null]>([
    ['igual ao planejado', '10', 60, 60, 10, 'target'],
    ['dentro da faixa', '8-12', 60, 60, 9, 'target'],
    ['mais carga com as repetições planejadas', '10', 60, 65, 10, 'above'],
    ['mais repetições com a carga planejada', '8 - 12', 60, 60, 13, 'above'],
    ['menos carga com as repetições planejadas', '10', 60, 55, 10, 'below'],
    ['menos repetições com a carga planejada', '10', 60, 60, 9, 'below'],
    ['mesmo volume com carga muito menor', '10', 60, 30, 20, 'below'],
    ['carga bem maior com poucas repetições a menos', '10', 60, 70, 8, 'above'],
    ['troca equivalente de repetição por carga', '10', 60, 62, 9, 'target'],
    ['sem peso sugerido, só repetições', '10', null, 5, 12, 'above'],
    ['peso do corpo', '10', 0, 0, 8, 'below'],
    ['peso do corpo com carga extra e menos repetições', '10', 0, 10, 8, 'above'],
    ['repetições em texto livre', 'até a falha', 60, 60, 10, null],
    ['faixa invertida', '12-8', 60, 60, 10, null],
  ])('%s', (_, repetitions, weight, load, done, expected) => {
    expect(setPerformance({ repetitions, weight }, { load, repetitions: done })).toBe(expected);
  });
});
