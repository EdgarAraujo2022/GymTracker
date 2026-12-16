export interface ChartPoint { date: string; value: number; }
export interface PlottedPoint extends ChartPoint { x: number; y: number; }
export interface PlotArea { left: number; right: number; top: number; bottom: number; }

/** Escala com passos redondos (1, 2 ou 5 × 10ⁿ) que contém todos os valores. */
export function niceTicks(values: readonly number[]): number[] {
  const min = Math.min(...values);
  const max = Math.max(...values);
  const rough = (max - min) / 3 || 1;
  const magnitude = 10 ** Math.floor(Math.log10(rough));
  const step = [1, 2, 5, 10].map(factor => factor * magnitude).find(candidate => candidate >= rough * 0.999) ?? rough;
  let first = Math.floor(min / step + 1e-9);
  let last = Math.ceil(max / step - 1e-9);
  if (first === last) { first--; last++; }
  return Array.from({ length: last - first + 1 }, (_, index) => Number(((first + index) * step).toFixed(3)));
}

/** Posiciona os pontos proporcionalmente ao tempo; recebe os pontos em ordem cronológica. */
export function plot(points: readonly ChartPoint[], area: PlotArea, low: number, high: number): PlottedPoint[] {
  if (!points.length) return [];
  const start = Date.parse(points[0].date);
  const duration = Date.parse(points[points.length - 1].date) - start;
  return points.map(point => ({
    ...point,
    x: duration ? area.left + (Date.parse(point.date) - start) / duration * (area.right - area.left) : (area.left + area.right) / 2,
    y: high === low ? (area.top + area.bottom) / 2 : area.bottom - (point.value - low) / (high - low) * (area.bottom - area.top),
  }));
}

export function toPath(points: readonly PlottedPoint[]): string {
  return points.map((point, index) => `${index ? 'L' : 'M'}${point.x.toFixed(1)} ${point.y.toFixed(1)}`).join(' ');
}
