import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartPoint, niceTicks, plot, PlotArea, toPath } from './chart-scale';
import { ComparacaoExames } from './comparacao-exames';
import {
  BODY_METRICS, BodyMeasurement, BodyMetricKey, COMPOSITION_METRICS, CompositionKey,
  formatChange, formatDate, formatNumber, formatValue, MedidasDataService,
} from './medidas-data.service';

const WIDTH = 400;
const AREA: PlotArea = { left: 44, right: 388, top: 12, bottom: 160 };
const SPARK: PlotArea = { left: 5, right: 115, top: 5, bottom: 23 };

type View = 'measurements' | 'composition';
interface EvolutionMetric { key: BodyMetricKey | CompositionKey; label: string; unit: string; value: (item: BodyMeasurement) => number | null; }
const METRICS: Record<View, EvolutionMetric[]> = {
  measurements: BODY_METRICS.map(metric => ({ ...metric, value: item => item[metric.key] })),
  composition: COMPOSITION_METRICS.map(metric => ({ ...metric, value: item => item.composition?.[metric.key] ?? null })),
};

@Component({
  selector: 'app-evolucao-corporal',
  imports: [ComparacaoExames, RouterLink],
  templateUrl: './evolucao-corporal.html',
  styleUrl: './evolucao-corporal.scss',
})
export class EvolucaoCorporal {
  readonly data = inject(MedidasDataService);
  readonly area = AREA;
  readonly formatDate = formatDate;
  readonly formatNumber = formatNumber;
  readonly formatValue = formatValue;
  readonly views: { key: View; label: string }[] = [{ key: 'measurements', label: 'Peso e medidas' }, { key: 'composition', label: 'Composição corporal' }];
  readonly view = signal<View>('measurements');
  private readonly chosen = signal<EvolutionMetric['key'] | null>(null);

  readonly series = computed(() => {
    const chronological = [...this.data.measurements()].reverse();
    return METRICS[this.view()].map(metric => {
      const points = chronological.flatMap<ChartPoint>(item => {
        const value = metric.value(item);
        return value === null ? [] : [{ date: item.measuredOn, value }];
      });
      const values = points.map(point => point.value);
      const spark = plot(points, SPARK, Math.min(...values), Math.max(...values));
      const latest = points.at(-1);
      return {
        ...metric, points, latest, spark: toPath(spark), sparkEnd: spark.at(-1),
        change: latest && points.length > 1 ? formatChange(latest.value - points[0].value, metric.unit) : null,
      };
    });
  });
  /** Medida escolhida; sem escolha, a primeira medida da aba que tenha registros. */
  readonly selected = computed(() => {
    const available = this.series().filter(item => item.points.length);
    return available.find(item => item.key === this.chosen()) ?? available[0];
  });
  readonly chart = computed(() => {
    const series = this.selected();
    if (!series) return null;
    const ticks = niceTicks(series.points.map(point => point.value));
    const low = ticks[0];
    const high = ticks[ticks.length - 1];
    const points = plot(series.points, AREA, low, high);
    return {
      points, path: toPath(points),
      ticks: ticks.map(value => ({ value, y: AREA.bottom - (value - low) / (high - low) * (AREA.bottom - AREA.top) })),
    };
  });
  /** Ponto em foco; volta ao mais recente quando os dados ou a medida mudam. */
  readonly activeIndex = linkedSignal(() => (this.chart()?.points.length ?? 0) - 1);
  readonly active = computed(() => this.chart()?.points[this.activeIndex()]);

  select(key: EvolutionMetric['key']): void { this.chosen.set(key); }

  focusNearest(event: PointerEvent): void {
    const points = this.chart()?.points ?? [];
    const bounds = (event.currentTarget as Element).getBoundingClientRect();
    if (!points.length || !bounds.width) return;
    const x = (event.clientX - bounds.left) / bounds.width * WIDTH;
    this.activeIndex.set(points.reduce((best, point, index) => Math.abs(point.x - x) < Math.abs(points[best].x - x) ? index : best, 0));
  }

  move(event: Event, offset: number): void {
    event.preventDefault();
    const last = (this.chart()?.points.length ?? 1) - 1;
    this.activeIndex.update(index => Math.min(last, Math.max(0, index + offset)));
  }

  /** No toque, mantém o ponto escolhido depois que o dedo sai da tela. */
  leave(event: PointerEvent): void {
    if (event.pointerType === 'mouse') this.activeIndex.set((this.chart()?.points.length ?? 0) - 1);
  }
}
