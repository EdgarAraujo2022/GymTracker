export interface WorkoutPrescription {
  order: number;
  sets: number;
  repetitions: string;
  restSeconds: number;
  observation: string | null;
  suggestedWeight: number | null;
}

export interface WorkoutExerciseResponse extends WorkoutPrescription {
  id: number;
  exerciseId: number;
  exerciseName: string;
  exerciseDescription: string | null;
  imageReference: string | null;
}

export interface WorkoutResponse {
  id: number;
  workoutGroupId: number;
  workoutGroupName: string;
  name: string;
  description: string | null;
  order: number;
  isActive: boolean;
  exercises: WorkoutExerciseResponse[];
}

export interface WorkoutMetadata {
  name: string;
  description: string | null;
  order: number;
}

export interface WorkoutSetResponse {
  number: number;
  load: number;
  repetitions: number;
  recordedAt: string;
  observation: string | null;
}

export interface ExecutionExerciseResponse {
  id: number;
  exerciseId: number;
  exerciseName: string;
  exerciseDescription: string | null;
  imageReference: string | null;
  order: number;
  plannedSets: number;
  plannedRepetitions: string;
  plannedRestSeconds: number;
  plannedObservation: string | null;
  plannedWeight: number | null;
  sets: WorkoutSetResponse[];
}

export interface WorkoutExecutionResponse {
  id: number;
  workoutId: number;
  workoutName: string;
  workoutGroupName: string;
  startedAt: string;
  finishedAt: string | null;
  status: 'InProgress' | 'Completed';
  exercises: ExecutionExerciseResponse[];
  /** Presente somente em execuções concluídas com séries e peso corporal registrado. */
  estimatedCalories?: number | null;
}

export interface ExerciseHistoryResponse {
  executionId: number;
  number: number;
  load: number;
  repetitions: number;
  recordedAt: string;
  observation: string | null;
}

export interface HomeActivity { executionId: number; workoutName: string; completedAt: string; type?: 'Workout' | 'Cardio'; }
export interface HomeResponse {
  currentWorkoutGroup: {
    id: number; name: string; description: string | null; workoutCount: number; cycleNumber: number;
  } | null;
  workoutSequence: {
    id: number; name: string; description: string | null; order: number; exerciseCount: number;
    isCompleted: boolean; latestCompletion: string | null; isInProgress: boolean; activeExecutionId: number | null;
  }[];
  calendar: HomeActivity[];
  canResetCycle: boolean;
  canAdvanceCycle: boolean;
}
