import { niceTicks, plot } from './chart-scale';

describe('Escala do gráfico de medidas', () => {
  it('usa passos redondos que contêm todos os valores', () => {
    expect(niceTicks([78.4, 82.1])).toEqual([78, 80, 82, 84]);
    expect(niceTicks([80.1, 80.4])).toEqual([80.1, 80.2, 80.3, 80.4]);
    expect(niceTicks([80])).toEqual([79, 80, 81]);
  });

  it('posiciona as datas proporcionalmente ao tempo', () => {
    const area = { left: 0, right: 100, top: 0, bottom: 10 };
    const points = plot([
      { date: '2026-01-01', value: 80 }, { date: '2026-01-02', value: 81 }, { date: '2026-01-11', value: 82 },
    ], area, 80, 82);
    expect(points.map(point => Math.round(point.x))).toEqual([0, 10, 100]);
    expect(points.map(point => point.y)).toEqual([10, 5, 0]);
    expect(plot([{ date: '2026-01-01', value: 80 }], area, 80, 80)[0]).toMatchObject({ x: 50, y: 5 });
  });
});
