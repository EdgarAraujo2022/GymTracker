import type { ExameLido } from './exame-bioimpedancia.service';

const DECIMAL = String.raw`(\d+(?:[.,]\d+)?)`;

/**
 * Lê o texto de um exame InBody emitido pela MyNutri, na ordem em que aparece no PDF.
 * Retorna `null` quando o documento não é desse modelo ou não traz data e peso.
 */
export function lerInBodyMyNutri(lines: readonly string[]): ExameLido | null {
  const text = lines.join(' ').normalize('NFC').replace(/\s+/g, ' ');
  if (!text.includes('Análise da Composição Corporal') || !text.includes('Pontuação InBody')) return null;

  const number = (pattern: string, source = text): number | null => {
    const match = new RegExp(pattern).exec(source);
    return match ? toNumber(match[1]) : null;
  };
  const date = /Data\/Hora (\d{2})\/(\d{2})\/(\d{4})/.exec(text);
  const weightKg = number(String.raw`A soma acima Peso \(kg\) ${DECIMAL}`);
  if (!date || weightKg === null) return null;

  const lean = /Análise da Massa Magra Segmentar (.*?) Análise da Gordura Segmentar/.exec(text)?.[1] ?? '';
  const segment = (label: string) => number(`${label} ${DECIMAL} ?kg`, lean);
  const bodyFatKg = number(String.raw`Massa de gordura \(kg\) ${DECIMAL}`);
  const bodyWaterL = number(String.raw`Água corporal total \(L\) ${DECIMAL}`);
  const protein = number(String.raw`Proteína \(kg\) ${DECIMAL}`);
  const minerals = number(String.raw`Minerais \(kg\) ${DECIMAL}`);
  const bodyFatPercent = chartValue(/Percentual de Gordura ([\d., ]+)/.exec(text)?.[1]);

  // O peso é a soma dos componentes; a folga cobre o arredondamento de cada parcela do exame.
  const sum = bodyWaterL !== null && protein !== null && minerals !== null && bodyFatKg !== null
    ? bodyWaterL + protein + minerals + bodyFatKg : null;
  const consistent = (sum === null || Math.abs(sum - weightKg) <= 0.3)
    && (bodyFatKg === null || bodyFatPercent === null || Math.abs(bodyFatKg / weightKg * 100 - bodyFatPercent) <= 0.5);

  return {
    measuredOn: `${date[3]}-${date[2]}-${date[1]}`,
    weightKg,
    consistent,
    values: {
      skeletalMuscleKg: chartValue(/Massa Muscular Esquelética \(kg\) ([\d., ]+)/.exec(text)?.[1]),
      bodyFatKg,
      bodyFatPercent,
      visceralFatLevel: number(String.raw`Nível de Gordura Visceral (\d+)`),
      bodyWaterL,
      basalMetabolicRateKcal: number(String.raw`Taxa metabólica basal (\d+) ?kcal`),
      score: number(String.raw`Pontuação InBody (\d+) ?/`),
      leanRightArmKg: segment('Braço direito'),
      leanLeftArmKg: segment('Braço esquerdo'),
      leanTrunkKg: segment('Tronco'),
      leanRightLegKg: segment('Perna direita'),
      leanLeftLegKg: segment('Perna esquerda'),
    },
  };
}

function toNumber(text: string): number { return Number(text.replace(',', '.')); }

/**
 * Nos gráficos de barra, o valor vem misturado aos números da escala e em posição variável.
 * A escala tem passo constante, então o valor é o número que, removido, deixa a sequência regular.
 * Sequência já regular significa que o valor não está no texto.
 */
function chartValue(sequence: string | undefined): number | null {
  const numbers = (sequence?.trim().split(' ') ?? []).map(toNumber);
  if (numbers.length < 5 || isScale(numbers)) return null;
  const index = numbers.findIndex((_, candidate) => isScale(numbers.filter((__, position) => position !== candidate)));
  return index < 0 ? null : numbers[index];
}

function isScale(numbers: readonly number[]): boolean {
  const step = numbers[1] - numbers[0];
  return step > 0 && numbers.every((value, position) => position === 0 || value - numbers[position - 1] === step);
}
