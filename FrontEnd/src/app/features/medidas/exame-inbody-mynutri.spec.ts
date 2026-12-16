import { lerInBodyMyNutri } from './exame-inbody-mynutri';

/** Mesmo layout do PDF, com pessoa e valores fictícios. */
const exam = [
  'ID', 'Pessoa Exemplo', 'Altura', '170cm', 'Idade', '30 anos', 'Sexo', 'Feminino', 'Data/Hora', '05/03/2026 às 00:00',
  'Análise da Composição Corporal', 'Água corporal total (L)', '40.2 (35~42)', 'Proteína (kg)', '10.8 (9~11)',
  'Minerais (kg)', '4 (3~4)', 'Massa de gordura (kg)', '15 (10~16)', 'A soma acima', 'Peso (kg)', '70 (55~75)',
  'Análise Músculo-Gordura', 'Peso', '(kg)', '55', '70', '85', '100', '115', '70', '130', '%',
  'Massa Muscular', 'Esquelética', '(kg)', '70', '80', '90', '30.50', '100', '110', '120', '130', '140', '150', '160', '170', '%',
  'Massa de Gordura', '(kg)', '40', '60', '15', '80', '%',
  'Análise de Obesidade', 'PGC', '(%)', 'Percentual de Gordura', '0', '5', '10', '15', '20', '25', '30', '35', '40', '45', '50', '21.40',
  'Análise da Massa Magra Segmentar', 'Braço', 'direito', '2.51kg', 'Braço', 'esquerdo', '2.48kg', 'Tronco', '22.10kg',
  'Perna', 'direita', '8kg', 'Perna', 'esquerda', '8.05kg',
  'Análise da Gordura Segmentar', 'Braço', 'direito', '1.00kg', 'Braço', 'esquerdo', '1.10kg', 'Tronco', '7.00kg',
  'Histórico da Composição Corporal', 'Massa Muscular', 'Esquelética', '(kg)', '29', '30',
  'Pontuação InBody', '80/', '100 pontos', 'Taxa metabólica basal', '1550kcal', 'Nível de Gordura Visceral', '5', '(1~9)',
];
const replace = (from: string, to: string) => exam.map(line => line === from ? to : line);

describe('Leitura do exame InBody - MyNutri', () => {
  it('extrai data, peso e todos os dados', () => {
    expect(lerInBodyMyNutri(exam)).toEqual({
      measuredOn: '2026-03-05', weightKg: 70, consistent: true,
      values: {
        skeletalMuscleKg: 30.5, bodyFatKg: 15, bodyFatPercent: 21.4, visceralFatLevel: 5, bodyWaterL: 40.2,
        basalMetabolicRateKcal: 1550, score: 80, leanRightArmKg: 2.51, leanLeftArmKg: 2.48, leanTrunkKg: 22.1,
        leanRightLegKg: 8, leanLeftLegKg: 8.05,
      },
    });
  });

  it('separa o valor da escala do gráfico mesmo quando coincide com uma marca', () => {
    expect(lerInBodyMyNutri(replace('21.40', '50'))!.values.bodyFatPercent).toBe(50);
    expect(lerInBodyMyNutri(replace('30.50', '90'))!.values.skeletalMuscleKg).toBe(90);
  });

  it('deixa vazio o que não encontra e aponta valores que não fecham', () => {
    const missing = lerInBodyMyNutri(exam.filter(line => line !== '21.40' && line !== '1550kcal'))!;
    expect(missing.values.bodyFatPercent).toBeNull();
    expect(missing.values.basalMetabolicRateKcal).toBeNull();
    expect(lerInBodyMyNutri(replace('40.2 (35~42)', '48.2 (35~42)'))!.consistent).toBe(false);
    expect(lerInBodyMyNutri(replace('21.40', '31.40'))!.consistent).toBe(false);
  });

  it('recusa outros documentos ou exame sem data', () => {
    expect(lerInBodyMyNutri(['Outro documento', 'Peso (kg)', '70'])).toBeNull();
    expect(lerInBodyMyNutri(replace('05/03/2026 às 00:00', ''))).toBeNull();
    expect(lerInBodyMyNutri([])).toBeNull();
  });
});
