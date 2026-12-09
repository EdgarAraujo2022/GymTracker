import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable } from '@angular/core';
import { catchError, of, switchMap, throwError } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { GrupoMuscular } from '../../data-access/models/grupo-muscular.model';
import { OwnedApiCollection, PartialSaveError } from '../../data-access/owned-api-collection';

interface MuscleGroupResponse {
  id: number;
  name: string;
  description: string | null;
  isActive: boolean;
  imageReference: string | null;
  isDefault: boolean;
}
export type MuscleGroup = Omit<GrupoMuscular, 'userId'> & { isDefault: boolean };
const url = '/api/muscle-groups';

@Injectable({ providedIn: 'root' })
export class GruposMuscularesDataService {
  private readonly http = inject(HttpClient);
  private readonly collection = new OwnedApiCollection<MuscleGroupResponse, MuscleGroup>(
    this.http, inject(AuthService), `${url}?includeInactive=true`,
    group => ({ id: group.id, name: group.name, description: group.description ?? '', active: group.isActive, photo: group.imageReference, isDefault: group.isDefault }),
  );
  readonly userGroups = this.collection.items;
  readonly availableGroups = computed(() => this.userGroups().filter(group => group.active));
  readonly loading = this.collection.loading;
  readonly error = this.collection.error;

  reload(): void { this.collection.reload(); }
  createGroup(name: string, description: string) {
    return this.collection.write(this.http.post<MuscleGroupResponse>(url, { name, description }));
  }
  updateGroup(id: number, changes: Pick<MuscleGroup, 'name' | 'description' | 'active'>, statusChanged: boolean) {
    return this.collection.write(this.http.put<MuscleGroupResponse>(`${url}/${id}`, { name: changes.name, description: changes.description })).pipe(
      switchMap(group => statusChanged
        ? this.collection.write(this.http.put<MuscleGroupResponse>(`${url}/${id}/active`, { isActive: changes.active }))
          .pipe(catchError(() => {
            this.collection.reload();
            return throwError(() => new PartialSaveError());
          }))
        : of(group)),
    );
  }
}
