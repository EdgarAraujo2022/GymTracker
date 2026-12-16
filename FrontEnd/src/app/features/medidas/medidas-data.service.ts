import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable } from '@angular/core';
import { AuthService } from '../../core/auth/auth.service';
import { OwnedApiCollection } from '../../data-access/owned-api-collection';

export const BODY_METRICS = [
  { key: 'weightKg', label: 'Peso', unit: 'kg' },
  { key: 'neckCm', label: 'Pescoço', unit: 'cm' },
  { key: 'chestCm', label: 'Peitoral', unit: 'cm' },
  { key: 'abdomenCm', label: 'Abdômen', unit: 'cm' },
  { key: 'hipsCm', label: 'Quadril', unit: 'cm' },
  { key: 'thighCm', label: 'Coxa', unit: 'cm' },
  { key: 'bicepsCm', label: 'Bíceps', unit: 'cm' },
  { key: 'calfCm', label: 'Panturrilha', unit: 'cm' },
] as const;

export type BodyMetric = (typeof BODY_METRICS)[number];
export type BodyMetricKey = BodyMetric['key'];

export const EXAM_TYPES = [{ key: 'InBodyMyNutri', label: 'InBody - MyNutri' }] as const;
export type BodyExamType = (typeof EXAM_TYPES)[number]['key'];

export const COMPOSITION_METRICS = [
  { key: 'skeletalMuscleKg', label: 'Massa muscular', unit: 'kg' },
  { key: 'bodyFatKg', label: 'Massa de gordura', unit: 'kg' },
  { key: 'bodyFatPercent', label: 'Gordura corporal', unit: '%' },
  { key: 'visceralFatLevel', label: 'Gordura visceral', unit: 'nível' },
  { key: 'bodyWaterL', label: 'Água corporal', unit: 'L' },
  { key: 'basalMetabolicRateKcal', label: 'Metabolismo basal', unit: 'kcal' },
  { key: 'score', label: 'Pontuação', unit: 'pontos' },
] as const;
/** Massa magra por segmento do corpo. */
export const LEAN_METRICS = [
  { key: 'leanRightArmKg', label: 'Braço direito', unit: 'kg' },
  { key: 'leanLeftArmKg', label: 'Braço esquerdo', unit: 'kg' },
  { key: 'leanTrunkKg', label: 'Tronco', unit: 'kg' },
  { key: 'leanRightLegKg', label: 'Perna direita', unit: 'kg' },
  { key: 'leanLeftLegKg', label: 'Perna esquerda', unit: 'kg' },
] as const;
export type CompositionKey = (typeof COMPOSITION_METRICS)[number]['key'] | (typeof LEAN_METRICS)[number]['key'];
export type BodyComposition = { examType: BodyExamType } & Record<CompositionKey, number | null>;
/** `measuredOn` é uma data sem horário, no formato AAAA-MM-DD. */
export type BodyMeasurementInput = { measuredOn: string } & Record<BodyMetricKey, number | null> & { composition: BodyComposition | null };
export type BodyMeasurement = BodyMeasurementInput & { id: number };

const url = '/api/body-measurements';

@Injectable({ providedIn: 'root' })
export class MedidasDataService {
  private readonly http = inject(HttpClient);
  private readonly collection = new OwnedApiCollection<BodyMeasurement, BodyMeasurement>(
    this.http, inject(AuthService), url, measurement => measurement,
  );
  /** Registros do mais recente ao mais antigo. */
  readonly measurements = computed(() => [...this.collection.items()].sort((a, b) => b.measuredOn.localeCompare(a.measuredOn)));
  readonly loading = this.collection.loading;
  readonly error = this.collection.error;

  reload(): void { this.collection.reload(); }
  create(input: BodyMeasurementInput) { return this.collection.write(this.http.post<BodyMeasurement>(url, input)); }
  update(id: number, input: BodyMeasurementInput) { return this.collection.write(this.http.put<BodyMeasurement>(`${url}/${id}`, input)); }
}

const numberFormat = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 2 });
export function formatNumber(value: number): string { return numberFormat.format(value); }
/** Valor com unidade; o nível de gordura visceral aparece só com o número. */
export function formatValue(value: number, unit: string): string {
  return unit === '%' ? `${formatNumber(value)}%` : unit === 'nível' ? formatNumber(value) : `${formatNumber(value)} ${unit}`;
}
/** Diferença com sinal; a de percentuais é em pontos percentuais. */
export function formatChange(change: number, unit: string): string {
  const rounded = Math.round(change * 100) / 100;
  if (rounded === 0) return 'Sem variação';
  return `${rounded > 0 ? '+' : '−'}${formatValue(Math.abs(rounded), unit === '%' ? 'p.p.' : unit)}`;
}
export function formatDate(date: string): string { return date.split('-').reverse().join('/'); }
