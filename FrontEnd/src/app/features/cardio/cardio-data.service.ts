import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

export interface CardioExercise { id: number; name: string; imageReference: string | null; }
export interface CardioExecution {
  id: number; exerciseId: number; exerciseName: string; imageReference: string | null;
  startedAt: string; runningSince: string | null; finishedAt: string | null;
  elapsedTicks: number; serverNow: string; distanceKm: number | null; observation: string | null;
  /** Presente somente em atividades concluídas com peso corporal registrado. */
  estimatedCalories?: number | null;
}

@Injectable({ providedIn: 'root' })
export class CardioDataService {
  private readonly http = inject(HttpClient);
  exercises() { return this.http.get<CardioExercise[]>('/api/cardio/exercises'); }
  active() { return this.http.get<CardioExecution | null>('/api/cardio/active'); }
  get(id: number) { return this.http.get<CardioExecution>(`/api/cardio/${id}`); }
  start(exerciseId: number) { return this.http.post<CardioExecution>('/api/cardio', { exerciseId }); }
  manual(exerciseId: number, durationSeconds: number, distanceKm: number | null, observation: string | null) {
    return this.http.post<CardioExecution>('/api/cardio/manual', { exerciseId, durationSeconds, distanceKm, observation });
  }
  pause(id: number) { return this.http.post<CardioExecution>(`/api/cardio/${id}/pause`, {}); }
  resume(id: number) { return this.http.post<CardioExecution>(`/api/cardio/${id}/resume`, {}); }
  finish(id: number, distanceKm: number | null, observation: string | null) {
    return this.http.post<CardioExecution>(`/api/cardio/${id}/finish`, { distanceKm, observation });
  }
  discard(id: number) { return this.http.delete<void>(`/api/cardio/${id}`); }
}
