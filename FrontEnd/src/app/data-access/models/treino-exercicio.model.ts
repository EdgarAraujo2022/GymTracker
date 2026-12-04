export interface TreinoExercicio {
  id: number;
  workoutId: number;
  exerciseId: number;
  order: number;
  series: number;
  repetitions: string;
  restSeconds: number;
  observation: string;
}

export interface HistoricoSerieExercicio {
  exerciseId: number;
  date: string;
  seriesNumber: number;
  weightKg: number;
  repetitions: number;
  time: string;
  observation: string;
}