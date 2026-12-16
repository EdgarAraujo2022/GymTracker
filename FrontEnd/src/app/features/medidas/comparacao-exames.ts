import { Component, computed, inject, signal } from '@angular/core';
import { BodyMeasurement, COMPOSITION_METRICS, formatChange, formatDate, formatValue, LEAN_METRICS, MedidasDataService } from './medidas-data.service';

interface Row { label: string; unit: string; before: number | null; after: number | null; }

/** Compara dois exames de bioimpedância; começa pelos dois mais recentes. */
@Component({
  selector: 'app-comparacao-exames',
  templateUrl: './comparacao-exames.html',
  styleUrl: './comparacao-exames.scss',
})
export class ComparacaoExames {
  private readonly data = inject(MedidasDataService);
  private readonly beforeId = signal<number | null>(null);
  private readonly afterId = signal<number | null>(null);
  readonly formatDate = formatDate;

  /** Do mais recente ao mais antigo. */
  private readonly exams = computed(() => this.data.measurements().filter(item => item.composition));
  readonly afterOptions = computed(() => this.exams().slice(0, -1));
  readonly after = computed(() => this.afterOptions().find(item => item.id === this.afterId()) ?? this.afterOptions().at(0));
  /** Só exames anteriores ao escolhido, para a diferença seguir a ordem do tempo. */
  readonly beforeOptions = computed(() => {
    const after = this.after();
    return after ? this.exams().filter(item => item.measuredOn < after.measuredOn) : [];
  });
  readonly before = computed(() => this.beforeOptions().find(item => item.id === this.beforeId()) ?? this.beforeOptions().at(0));
  readonly comparison = computed(() => {
    const before = this.before();
    const after = this.after();
    if (!before || !after) return null;
    const row = (label: string, unit: string, value: (item: BodyMeasurement) => number | null): Row =>
      ({ label, unit, before: value(before), after: value(after) });
    const sections = [
      { title: 'Corpo inteiro', rows: [
        row('Peso', 'kg', item => item.weightKg),
        ...COMPOSITION_METRICS.map(metric => row(metric.label, metric.unit, item => item.composition![metric.key])),
      ] },
      { title: 'Massa magra por segmento', rows: LEAN_METRICS.map(metric => row(metric.label, metric.unit, item => item.composition![metric.key])) },
    ].map(section => ({ ...section, rows: section.rows.filter(item => item.before !== null || item.after !== null) }))
      .filter(section => section.rows.length);
    return { before, after, sections };
  });

  chooseBefore(event: Event): void { this.beforeId.set(Number((event.target as HTMLSelectElement).value)); }
  chooseAfter(event: Event): void { this.afterId.set(Number((event.target as HTMLSelectElement).value)); }
  text(value: number | null, unit: string): string { return value === null ? '—' : formatValue(value, unit); }
  change(row: Row): string { return row.before === null || row.after === null ? '—' : formatChange(row.after - row.before, row.unit); }
}
