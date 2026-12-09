import { WorkoutPrescription } from '../../data-access/models/workout-api.model';

export function estimatedMinutes(exercises: Pick<WorkoutPrescription, 'sets' | 'repetitions' | 'restSeconds'>[]): number | null {
  if (!exercises.length) return null;

  let seconds = (exercises.length - 1) * 60;
  for (const exercise of exercises) {
    const match = exercise.repetitions.trim().match(/^(\d+)(?:\s*-\s*(\d+))?$/);
    if (!match) return null;
    const min = Number(match[1]);
    const max = match[2] === undefined ? min : Number(match[2]);
    if (!Number.isSafeInteger(min) || !Number.isSafeInteger(max) || min <= 0 || max < min
      || !Number.isSafeInteger(exercise.sets) || exercise.sets <= 0
      || !Number.isSafeInteger(exercise.restSeconds) || exercise.restSeconds < 0) return null;

    seconds += exercise.sets * ((min + max) / 2) * 3 + (exercise.sets - 1) * exercise.restSeconds;
    if (!Number.isFinite(seconds) || seconds > Number.MAX_SAFE_INTEGER) return null;
  }
  return Math.ceil(seconds / 60);
}
