import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { switchMap } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { OwnedApiCollection } from '../../data-access/owned-api-collection';
import { WorkoutMetadata, WorkoutPrescription, WorkoutResponse } from '../../data-access/models/workout-api.model';

@Injectable({ providedIn: 'root' })
export class WorkoutsDataService {
  private readonly http = inject(HttpClient);
  private readonly collection = new OwnedApiCollection<WorkoutResponse, WorkoutResponse>(
    this.http, inject(AuthService), '/api/workouts?includeInactive=true', item => item,
  );
  readonly workouts = this.collection.items;
  readonly loading = this.collection.loading;
  readonly error = this.collection.error;

  reload(): void { this.collection.reload(); }
  get(id: number) { return this.http.get<WorkoutResponse>(`/api/workouts/${id}`); }
  create(groupId: number, metadata: WorkoutMetadata, firstExercise: WorkoutPrescription & { exerciseId: number }) {
    return this.collection.write(this.http.post<WorkoutResponse>('/api/workouts', {
      ...metadata, workoutGroupId: groupId, exercises: [firstExercise],
    }));
  }
  update(id: number, metadata: WorkoutMetadata) {
    return this.collection.write(this.http.put<WorkoutResponse>(`/api/workouts/${id}`, metadata));
  }
  setActive(id: number, isActive: boolean) {
    return this.collection.write(this.http.put<WorkoutResponse>(`/api/workouts/${id}/active`, { isActive }));
  }
  addExercise(id: number, exerciseId: number, config: WorkoutPrescription) {
    return this.collection.write(this.http.post<WorkoutResponse>(`/api/workouts/${id}/exercises`, { ...config, exerciseId }));
  }
  updateExercise(id: number, associationId: number, config: WorkoutPrescription) {
    return this.collection.write(this.http.put<WorkoutResponse>(`/api/workouts/${id}/exercises/${associationId}`, config));
  }
  removeExercise(id: number, associationId: number) {
    return this.collection.write(this.http.delete<void>(`/api/workouts/${id}/exercises/${associationId}`).pipe(
      switchMap(() => this.http.get<WorkoutResponse>(`/api/workouts/${id}`)),
    ));
  }
}
