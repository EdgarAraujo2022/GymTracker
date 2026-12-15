import { DatePipe } from '@angular/common';
import { Component, computed, DestroyRef, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize, forkJoin, interval, map } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { ExerciseImageDirective } from '../../core/auth/exercise-image.directive';
import { apiErrorMessage } from '../../data-access/api-error-message';
import { ExerciseHistoryResponse, WorkoutExecutionResponse, WorkoutResponse } from '../../data-access/models/workout-api.model';
import { GruposTreinoDataService } from '../grupos-treino/grupos-treino-data.service';
import { WorkoutExecutionService } from '../execucao-treino/workout-execution.service';
import { WorkoutsDataService } from './workouts-data.service';
import { estimatedMinutes } from './workout-duration';
import { ExerciseHistory } from '../execucao-treino/exercise-history';

@Component({
  selector: 'app-detalhes-treino',
  imports: [DatePipe, RouterLink, ExerciseHistory, ExerciseImageDirective],
  templateUrl: './detalhes-treino.html',
  styleUrl: './detalhes-treino.scss',
})
export class DetalhesTreino {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly auth = inject(AuthService);
  private readonly api = inject(WorkoutExecutionService);
  private readonly workouts = inject(WorkoutsDataService);
  private readonly destroyRef = inject(DestroyRef);
  readonly groups = inject(GruposTreinoDataService);
  private readonly records = signal<{ owner: string | number; workout: WorkoutResponse; active: WorkoutExecutionResponse | null } | null>(null);
  private readonly revision = signal(0);
  readonly workoutId = toSignal(this.route.paramMap.pipe(map(params => Number(params.get('workoutId')))), { initialValue: 0 });
  readonly repeatRequested = toSignal(this.route.queryParamMap.pipe(map(params => params.get('repeat') === 'true')), {
    initialValue: this.route.snapshot.queryParamMap.get('repeat') === 'true',
  });
  private readonly owned = computed(() => this.records()?.owner === this.auth.user()?.id ? this.records() : null);
  readonly workout = computed(() => this.owned()?.workout ?? null);
  readonly activeForWorkout = computed(() => this.owned()?.active ?? null);
  private readonly now = signal(Date.now());
  readonly elapsedTime = computed(() => {
    const active = this.activeForWorkout();
    if (!active) return '';
    const seconds = Math.max(0, Math.floor((this.now() - Date.parse(active.startedAt)) / 1000));
    const parts = [Math.floor(seconds / 60) % 60, seconds % 60];
    if (seconds >= 3600) parts.unshift(Math.floor(seconds / 3600));
    return parts.map(part => String(part).padStart(2, '0')).join(':');
  });
  readonly groupActive = computed(() => this.groups.userGroups().find(group => group.id === this.workout()?.workoutGroupId)?.active ?? false);
  readonly planned = computed(() => {
    const active = this.activeForWorkout();
    return active ? active.exercises.map(item => ({
      id: item.id, exerciseId: item.exerciseId, exerciseName: item.exerciseName, exerciseDescription: item.exerciseDescription, imageReference: item.imageReference,
      sets: item.plannedSets, repetitions: item.plannedRepetitions,
      restSeconds: item.plannedRestSeconds, observation: item.plannedObservation, suggestedWeight: item.plannedWeight,
    })) : this.workout()?.exercises ?? [];
  });
  readonly durationEstimate = computed(() => estimatedMinutes(this.planned()));
  readonly progress = computed(() => {
    const active = this.activeForWorkout();
    const total = this.planned().reduce((sum, item) => sum + item.sets, 0);
    const completed = active?.exercises.reduce((sum, item) =>
      sum + item.sets.filter(set => set.number <= item.plannedSets).length, 0) ?? 0;
    return { total, completed, percentage: total ? Math.floor(completed / total * 100) : 0 };
  });
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly feedback = signal('');
  readonly historyExerciseId = signal<number | null>(null);
  private readonly historyRevision = signal(0);
  private readonly historyRecords = signal<{ owner: string | number; exerciseId: number; entries: ExerciseHistoryResponse[] } | null>(null);
  readonly history = computed(() => {
    const records = this.historyRecords();
    return this.workout() && records && records.owner === this.auth.user()?.id && records.exerciseId === this.historyExerciseId()
      ? records.entries : [];
  });
  readonly historyLoading = signal(false);
  readonly historyError = signal('');

  constructor() {
    effect(onCleanup => {
      if (!this.activeForWorkout()) return;
      this.now.set(Date.now());
      const subscription = interval(1000).subscribe(() => this.now.set(Date.now()));
      onCleanup(() => subscription.unsubscribe());
    });
    const owner = computed(() => this.auth.user()?.id);
    effect(onCleanup => {
      const user = owner();
      const id = this.workoutId();
      this.revision();
      untracked(() => { this.records.set(null); this.historyExerciseId.set(null); this.feedback.set(''); this.loading.set(user !== undefined); });
      if (user === undefined) return;
      if (!Number.isInteger(id) || id <= 0) {
        this.feedback.set('Identificador de treino inválido.'); this.loading.set(false); return;
      }
      const subscription = forkJoin({ workout: this.workouts.get(id), active: this.api.active(id) }).subscribe({
        next: result => {
          if (this.auth.user()?.id !== user) return;
          this.records.set({ owner: user, ...result }); this.loading.set(false);
        },
        error: error => { this.loading.set(false); this.feedback.set(apiErrorMessage(error, 'Não foi possível carregar o treino.')); },
      });
      onCleanup(() => subscription.unsubscribe());
    });
    effect(onCleanup => {
      const owner = this.auth.user()?.id;
      const exerciseId = this.historyExerciseId();
      const exercise = this.planned().find(item => item.exerciseId === exerciseId);
      this.historyRevision();
      untracked(() => {
        this.historyRecords.set(null);
        this.historyError.set('');
        this.historyLoading.set(exercise !== undefined && owner !== undefined);
      });
      if (!exercise || owner === undefined) return;
      const request = this.api.history(exercise.exerciseId).subscribe({
        next: entries => {
          this.historyRecords.set({ owner, exerciseId: exercise.exerciseId, entries });
          this.historyLoading.set(false);
        },
        error: () => { this.historyLoading.set(false); this.historyError.set('Não foi possível carregar o histórico.'); },
      });
      onCleanup(() => request.unsubscribe());
    });
  }

  reload(): void { this.revision.update(value => value + 1); this.groups.reload(); }
  startOrContinue(): void {
    if (this.busy()) return;
    const active = this.activeForWorkout();
    if (active) { this.navigate(active); return; }
    this.busy.set(true);
    this.feedback.set('');
    this.api.start(this.workoutId()).pipe(
      takeUntilDestroyed(this.destroyRef), finalize(() => this.busy.set(false)),
    ).subscribe({
      next: execution => this.navigate(execution),
      error: error => {
        this.feedback.set(apiErrorMessage(error, 'Não foi possível iniciar o treino. Recarregue para verificar se já há uma execução ativa.'));
      },
    });
  }

  openExercise(exerciseId: number): void {
    if (this.busy()) return;
    const active = this.activeForWorkout();
    if (active) this.navigate(active, exerciseId);
  }

  toggleHistory(exerciseId: number): void {
    this.historyExerciseId.update(current => current === exerciseId ? null : exerciseId);
  }

  reloadHistory(): void { this.historyRevision.update(value => value + 1); }

  private navigate(execution: WorkoutExecutionResponse, exerciseId?: number): void {
    const selected = execution.exercises.find(item => item.exerciseId === exerciseId)
      ?? execution.exercises.find(item => item.sets.filter(set => set.number <= item.plannedSets).length < item.plannedSets)
      ?? execution.exercises[0];
    if (!selected) { this.feedback.set('Esta execução não possui exercícios.'); return; }
    void this.router.navigate(['/execucao', execution.id, selected.id]);
  }
}
