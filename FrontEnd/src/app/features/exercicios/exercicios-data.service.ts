import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable } from '@angular/core';
import { catchError, of, switchMap, throwError } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { Exercicio } from '../../data-access/models/exercicio.model';
import { OwnedApiCollection, PartialSaveError } from '../../data-access/owned-api-collection';
import { GruposMuscularesDataService } from '../grupos-musculares/grupos-musculares-data.service';

interface ExerciseResponse {
  id: number;
  muscleGroupId: number;
  muscleGroupName: string;
  name: string;
  description: string | null;
  isActive: boolean;
  imageReference: string | null;
  isDefault: boolean;
}
type Exercise = Exercicio & { muscleGroupName: string; isDefault: boolean };
const url = '/api/exercises';

@Injectable({ providedIn: 'root' })
export class ExerciciosDataService {
  private readonly http = inject(HttpClient);
  private readonly muscleGroups = inject(GruposMuscularesDataService);
  private readonly collection = new OwnedApiCollection<ExerciseResponse, Exercise>(
    this.http, inject(AuthService), `${url}?includeInactive=true`,
    exercise => ({ id: exercise.id, muscleGroupId: exercise.muscleGroupId, muscleGroupName: exercise.muscleGroupName,
      name: exercise.name, description: exercise.description ?? '', active: exercise.isActive,
      photo: exercise.imageReference, isDefault: exercise.isDefault }),
  );
  readonly availableMuscleGroups = this.muscleGroups.availableGroups;
  readonly allMuscleGroups = this.muscleGroups.userGroups;
  readonly userExercises = computed(() => this.collection.items().map(exercise => ({
    ...exercise,
    muscleGroupName: this.muscleGroups.userGroups().find(group => group.id === exercise.muscleGroupId)?.name ?? exercise.muscleGroupName,
  })));
  readonly loading = computed(() => this.collection.loading() || this.muscleGroups.loading());
  readonly error = computed(() => this.collection.error() ?? this.muscleGroups.error());

  reload(): void { this.collection.reload(); this.muscleGroups.reload(); }
  isAvailable(id: number | null): boolean { return this.availableMuscleGroups().some(group => group.id === id); }
  createExercise(exercise: Pick<Exercicio, 'muscleGroupId' | 'name' | 'description'>) {
    return this.collection.write(this.http.post<ExerciseResponse>(url, exercise));
  }
  uploadImage(id: number, file: File) {
    const body = new FormData();
    body.append('file', file);
    return this.collection.write(this.http.put<ExerciseResponse>(`${url}/${id}/image`, body));
  }
  removeImage(id: number) {
    return this.http.delete<void>(`${url}/${id}/image`).pipe(
      switchMap(() => this.collection.write(this.http.get<ExerciseResponse>(`${url}/${id}`))),
    );
  }
  updateExercise(id: number, changes: Pick<Exercicio, 'muscleGroupId' | 'name' | 'description' | 'active'>, statusChanged: boolean, detailsChanged: boolean) {
    const { muscleGroupId, name, description, active } = changes;
    const setActive = () => this.collection.write(this.http.put<ExerciseResponse>(`${url}/${id}/active`, { isActive: active }));
    if (!detailsChanged && statusChanged) return setActive();
    return this.collection.write(this.http.put<ExerciseResponse>(`${url}/${id}`, { muscleGroupId, name, description })).pipe(
      switchMap(exercise => statusChanged
        ? setActive().pipe(catchError(() => {
          this.collection.reload();
          return throwError(() => new PartialSaveError());
        }))
        : of(exercise)),
    );
  }
}
