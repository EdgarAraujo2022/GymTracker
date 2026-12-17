import { HttpClient } from '@angular/common/http';
import { computed, DestroyRef, effect, inject, Injectable, signal, untracked } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { filter, finalize, Observable, takeUntil } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { apiErrorMessage } from '../../data-access/api-error-message';
import { HomeActivity, HomeResponse } from '../../data-access/models/workout-api.model';
import { GruposTreinoDataService } from '../grupos-treino/grupos-treino-data.service';

@Injectable({ providedIn: 'root' })
export class HomeDataService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);
  private readonly groupData = inject(GruposTreinoDataService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly userChanges = toObservable(this.auth.user);
  private readonly version = signal(0);
  private readonly response = signal<{ owner: string | number; value: HomeResponse } | null>(null);
  private readonly month = signal(new Date());
  private readonly owned = computed(() => this.response()?.owner === this.auth.user()?.id ? this.response()?.value : null);
  readonly loading = signal(false);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly groups = this.groupData.activeGroups;
  readonly groupsLoading = this.groupData.loading;
  readonly groupsError = this.groupData.error;
  readonly currentGroup = computed(() => this.owned()?.currentWorkoutGroup ?? null);
  readonly visibleWorkouts = computed(() => this.owned()?.workoutSequence ?? []);
  readonly activities = computed(() => this.owned()?.calendar ?? []);
  readonly canRestart = computed(() => this.owned()?.canResetCycle ?? false);
  readonly canAdvance = computed(() => this.owned()?.canAdvanceCycle ?? false);

  constructor() {
    const owner = computed(() => this.auth.user()?.id);
    effect(onCleanup => {
      const id = owner();
      const month = this.month();
      this.version();
      untracked(() => {
        this.response.set(null);
        this.error.set(null);
        this.loading.set(id !== undefined);
      });
      if (id === undefined) return;
      const subscription = this.http.get<HomeResponse>(`/api/home?month=${month.getMonth() + 1}&year=${month.getFullYear()}`).subscribe({
        next: value => {
          if (this.auth.user()?.id !== id) return;
          this.response.set({ owner: id, value });
          this.loading.set(false);
        },
        error: () => {
          if (this.auth.user()?.id !== id) return;
          this.error.set('Não foi possível carregar a Home. Tente novamente.');
          this.loading.set(false);
        },
      });
      onCleanup(() => subscription.unsubscribe());
    });
  }

  loadMonth(month: Date): void { this.month.set(month); }
  reload(): void { this.version.update(value => value + 1); this.groupData.reload(); }
  selectGroup(groupId: number, onSuccess?: () => void): void { this.mutate(this.groupData.selectGroup(groupId), onSuccess); }
  restartCycle(onSuccess?: () => void): void {
    const group = this.currentGroup();
    if (group && this.canRestart()) this.mutate(this.http.post(`/api/home/workout-groups/${group.id}/cycle/reset`, {}), onSuccess);
  }
  advanceCycle(): void {
    const group = this.currentGroup();
    if (group && this.canAdvance()) this.mutate(this.http.post(`/api/home/workout-groups/${group.id}/cycle/next`, {}));
  }
  deleteActivity(activity: HomeActivity, onSuccess?: () => void): void {
    const url = activity.type === 'Cardio' ? '/api/cardio/history' : '/api/workout-executions';
    this.mutate(this.http.delete(`${url}/${activity.executionId}`), onSuccess);
  }

  private mutate(request: Observable<unknown>, onSuccess?: () => void): void {
    if (this.busy()) return;
    const owner = this.auth.user()?.id;
    this.busy.set(true);
    this.error.set(null);
    request.pipe(
      takeUntil(this.userChanges.pipe(filter(user => user?.id !== owner))),
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.busy.set(false)),
    ).subscribe({
      next: () => {
        this.version.update(value => value + 1);
        onSuccess?.();
      },
      error: error => this.error.set(apiErrorMessage(error, 'Não foi possível salvar a alteração. Tente novamente.')),
    });
  }
}
