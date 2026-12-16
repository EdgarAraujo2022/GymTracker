# Estimativa de Calorias

**Versão:** 1.0  
**Status:** Implementado no frontend e backend, integrado à API

## 1. Objetivo

Mostrar uma estimativa do gasto calórico ao concluir um treino de musculação ou um cardio. É um valor aproximado para acompanhamento pessoal, e não uma medição: ritmo, idade, sexo, composição corporal e amplitude dos movimentos não são considerados.

## 2. Fórmula

```text
kcal = MET × peso corporal (kg) × tempo (horas)
```

MET representa a intensidade da atividade em relação ao repouso. O resultado é o gasto total, incluindo o que seria gasto em repouso no mesmo período, e é arredondado para um número inteiro.

### 2.1. Peso corporal

É usado o peso mais recente registrado em [Peso e Medidas](medidasCorporais.md) até a data de conclusão da atividade (UTC). Se não houver, é usado o primeiro peso registrado depois dela. Sem nenhum peso registrado, não há estimativa e a tela sugere registrá-lo.

### 2.2. Musculação

```text
volume = soma de (carga × repetições) de todas as séries salvas
MET    = 3,5 + volume ÷ (peso corporal × minutos ativos), limitado a 6
```

- 3,5 e 6 são referências usuais para musculação moderada e intensa. A interpolação pelo volume é uma regra própria do aplicativo, sem validação científica.
- Os minutos ativos somam os intervalos desde o início até cada série salva, contando no máximo 5 minutos por intervalo. Assim, pausas longas ou um treino esquecido aberto não aumentam a estimativa.
- Se esse tempo for menor que o ritmo previsto, vale o ritmo previsto: 3 segundos por repetição mais o descanso planejado, até 5 minutos por série. Isso atende quem registra todas as séries de uma vez.
- Séries sem carga contam pelo tempo, mas não aumentam a intensidade. O peso do próprio corpo não é somado à carga.
- Sem séries salvas, não há estimativa.

Exemplo: pessoa de 80 kg, 30 minutos ativos e 10 séries de 10 repetições com 24 kg. O volume é 2.400 kg, o MET é 3,5 + 2.400 ÷ (80 × 30) = 4,5 e a estimativa é 4,5 × 80 × 0,5 = 180 kcal.

### 2.3. Cardio

O tempo é a duração da atividade, sem as pausas.

| Exercício | MET |
|---|---|
| Esteira sem distância | 4,3 (caminhada rápida) |
| Esteira com distância, abaixo de 7 km/h | (0,1 × v + 3,5) ÷ 3,5 |
| Esteira com distância, a partir de 7 km/h | (0,2 × v + 3,5) ÷ 3,5 |
| Bicicleta | 7 |
| Elíptico | 5 |
| Escada | 9 |
| Outros exercícios do grupo Cardio | 5 |

Na esteira, `v` é a velocidade média em metros por minuto, limitada a 20 km/h, sem considerar inclinação. Informar a distância torna a estimativa mais precisa. Nos demais exercícios, a distância não altera o valor.

## 3. Apresentação

- Ao finalizar um treino, a Home mostra um resumo com a estimativa, que pode ser fechado e não reaparece ao recarregar.
- Um treino concluído aberto pelo calendário também mostra a estimativa.
- O cardio mostra a estimativa na tela de atividade concluída, após finalizar ou registrar manualmente.
- Não há estimativa durante uma atividade em andamento.

## 4. Backend

- `estimatedCalories` (inteiro ou `null`) é retornado nas respostas de execução de treino e de cardio.
- O valor é calculado na consulta e não é gravado. Por isso, atividades anteriores também têm estimativa, e corrigir um peso ou alterar a regra atualiza os valores exibidos.
- A regra fica em `CalorieEstimator`, no Domain.

## 5. Critérios de aceite

- [x] Mostrar a estimativa ao finalizar um treino.
- [x] Mostrar a estimativa no cardio concluído.
- [x] Considerar peso corporal, carga, repetições e tempo.
- [x] Orientar o registro do peso quando ele não existir.
