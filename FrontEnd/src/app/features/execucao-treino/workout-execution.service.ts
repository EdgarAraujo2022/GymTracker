import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { toObservable } from '@angular/core/rxjs-interop';
import { filter, Observable, takeUntil } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { ExerciseHistoryResponse, WorkoutExecutionResponse } from '../../data-access/models/workout-api.model';

@Injectable({ providedIn: 'root' })
export class WorkoutExecutionService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);
  private readonly userChanges = toObservable(this.auth.user);

  get(id: number) { return this.owned(this.http.get<WorkoutExecutionResponse>(`/api/workout-executions/${id}`)); }
  active(workoutId: number) {
    return this.owned(this.http.get<WorkoutExecutionResponse | null>(`/api/workouts/${workoutId}/active-execution`));
  }
  history(exerciseId: number) {
    return this.owned(this.http.get<ExerciseHistoryResponse[]>(`/api/exercises/${exerciseId}/history`));
  }
  start(workoutId: number) {
    return this.owned(this.http.post<WorkoutExecutionResponse>('/api/workout-executions', { workoutId }));
  }
  recordSet(executionId: number, exerciseId: number, number: number, load: number, repetitions: number, observation: string) {
    return this.owned(this.http.put<WorkoutExecutionResponse>(
      `/api/workout-executions/${executionId}/exercises/${exerciseId}/sets/${number}`,
      { load, repetitions, observation },
    ));
  }
  removeSet(executionId: number, exerciseId: number, number: number) {
    return this.owned(this.http.delete<WorkoutExecutionResponse>(
      `/api/workout-executions/${executionId}/exercises/${exerciseId}/sets/${number}`));
  }
  finish(executionId: number) {
    return this.owned(this.http.post<WorkoutExecutionResponse>(`/api/workout-executions/${executionId}/finish`, {}));
  }

  private owned<T>(request: Observable<T>): Observable<T> {
    const owner = this.auth.user()?.id;
    return request.pipe(
      takeUntil(this.userChanges.pipe(filter(user => user?.id !== owner))),
      filter(() => owner !== undefined && this.auth.user()?.id === owner),
    );
  }
}
