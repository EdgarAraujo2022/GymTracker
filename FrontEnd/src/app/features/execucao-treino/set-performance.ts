export type SetPerformance = 'below' | 'target' | 'above';

/** Diferença de esforço estimado considerada equivalente ao planejado. */
const TOLERANCE = 0.025;

/** Carga máxima estimada (Epley): permite comparar séries com cargas e repetições diferentes. */
const estimatedMax = (load: number, repetitions: number) => load * (1 + repetitions / 30);

/** Retorna null quando as repetições planejadas não são um número ou uma faixa válida. */
export function setPerformance(
  planned: { repetitions: string; weight: number | null },
  done: { load: number; repetitions: number },
): SetPerformance | null {
  const match = planned.repetitions.trim().match(/^(\d+)(?:\s*-\s*(\d+))?$/);
  if (!match) return null;
  const min = Number(match[1]);
  const max = Number(match[2] ?? match[1]);
  if (min <= 0 || max < min) return null;

  const repetitions = done.repetitions < min ? -1 : done.repetitions > max ? 1 : 0;
  const load = planned.weight === null ? 0 : Math.sign(done.load - planned.weight);
  let result = Math.sign(repetitions + load);
  if (planned.weight !== null && repetitions * load < 0) {
    // Um subiu e o outro caiu: decide pelo esforço, usando o limite da faixa mais próximo do realizado.
    const ratio = estimatedMax(done.load, done.repetitions) / estimatedMax(planned.weight, repetitions < 0 ? min : max);
    result = ratio > 1 + TOLERANCE ? 1 : ratio < 1 - TOLERANCE ? -1 : 0;
  }
  return result > 0 ? 'above' : result < 0 ? 'below' : 'target';
}
