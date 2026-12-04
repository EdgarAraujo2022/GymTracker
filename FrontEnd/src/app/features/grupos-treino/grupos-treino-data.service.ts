import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable } from '@angular/core';
import { AuthService } from '../../core/auth/auth.service';
import { OwnedApiCollection } from '../../data-access/owned-api-collection';
import { tap } from 'rxjs';

interface WorkoutGroupResponse {
  id: number;
  name: string;
  description: string | null;
  isActive: boolean;
  isCurrent: boolean;
}

type WorkoutGroup = { id: number; name: string; description: string; active: boolean; isCurrent: boolean };
const url = '/api/workout-groups';

@Injectable({ providedIn: 'root' })
export class GruposTreinoDataService {
  private readonly http = inject(HttpClient);
  private readonly collection = new OwnedApiCollection<WorkoutGroupResponse, WorkoutGroup>(
    this.http, inject(AuthService), url,
    group => ({ id: group.id, name: group.name, description: group.description ?? '', active: group.isActive, isCurrent: group.isCurrent }),
  );
  readonly userGroups = this.collection.items;
  readonly loading = this.collection.loading;
  readonly error = this.collection.error;
  readonly activeGroups = computed(() => this.userGroups().filter(group => group.active));
  readonly currentGroup = computed(() => this.activeGroups().find(group => group.isCurrent) ?? null);

  reload(): void { this.collection.reload(); }
  createGroup(name: string, description: string) {
    return this.collection.write(this.http.post<WorkoutGroupResponse>(url, { name, description }));
  }
  updateGroup(id: number, name: string, description: string) {
    return this.collection.write(this.http.put<WorkoutGroupResponse>(`${url}/${id}`, { name, description }));
  }
  setActive(id: number, isActive: boolean) {
    return this.collection.write(this.http.put<WorkoutGroupResponse>(`${url}/${id}/active`, { isActive }));
  }
  selectGroup(id: number) {
    return this.collection.write(this.http.put<WorkoutGroupResponse>(`${url}/${id}/current`, {}))
      .pipe(tap(() => this.collection.reload()));
  }
}
