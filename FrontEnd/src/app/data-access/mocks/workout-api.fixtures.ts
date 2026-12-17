import { HomeResponse, WorkoutExecutionResponse, WorkoutResponse } from '../models/workout-api.model';

export const TEST_GROUPS = [{ id: 1, name: 'Rotina', description: null, isActive: true, isCurrent: true }];
export const TEST_EXERCISES = [{ id: 11, muscleGroupId: 1, muscleGroupName: 'Peito', name: 'Supino',
  description: null, isActive: true, imageReference: null }];
export const TEST_WORKOUT: WorkoutResponse = {
  id: 7, workoutGroupId: 1, workoutGroupName: 'Rotina', name: 'Treino A', description: 'Peito', order: 1, isActive: true,
  exercises: [{ id: 21, exerciseId: 11, exerciseName: 'Supino', exerciseDescription: null,
    imageReference: null, order: 1, sets: 2, repetitions: '8-10', restSeconds: 60, observation: null, suggestedWeight: null }],
};
export const TEST_EXECUTION: WorkoutExecutionResponse = {
  id: 31, workoutId: 7, workoutName: 'Treino A original', workoutGroupName: 'Rotina',
  startedAt: '2026-12-02T10:00:00Z', finishedAt: null, status: 'InProgress',
  exercises: [{ id: 41, exerciseId: 11, exerciseName: 'Supino original', exerciseDescription: null,
    imageReference: null, order: 1, plannedSets: 2, plannedRepetitions: '8-10', plannedRestSeconds: 60,
    plannedObservation: 'Preservada', plannedWeight: null, sets: [] }],
};
export const TEST_HOME: HomeResponse = {
  currentWorkoutGroup: { id: 1, name: 'Rotina', description: null, workoutCount: 6, cycleNumber: 1 },
  workoutSequence: [{ id: 7, name: 'Treino A', description: null, order: 1, exerciseCount: 1,
    isCompleted: true, latestCompletion: '2026-12-02T10:00:00Z', isInProgress: true, activeExecutionId: 31 }],
  calendar: [{ executionId: 30, workoutName: 'Treino anterior', completedAt: '2026-12-01T00:30:00Z' }],
  canResetCycle: false,
  canAdvanceCycle: false,
};
