import { Component, computed, DestroyRef, effect, inject, signal, untracked } from '@angular/core';
import { DatePipe } from '@angular/common';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize, interval, map, Observable } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { ExerciseImageDirective } from '../../core/auth/exercise-image.directive';
import { apiErrorMessage } from '../../data-access/api-error-message';
import { ExecutionExerciseResponse, ExerciseHistoryResponse, WorkoutExecutionResponse } from '../../data-access/models/workout-api.model';
import { WorkoutExecutionService } from './workout-execution.service';
import { ExerciseHistory } from './exercise-history';

@Component({
  selector: 'app-execucao-treino',
  imports: [DatePipe, ReactiveFormsModule, RouterLink, ExerciseHistory, ExerciseImageDirective],
  templateUrl: './execucao-treino.html',
  styleUrl: './execucao-treino.scss',
})
export class ExecucaoTreino {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly formBuilder = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly auth = inject(AuthService);
  private readonly api = inject(WorkoutExecutionService);
  private readonly params = toSignal(this.route.paramMap, { initialValue: this.route.snapshot.paramMap });
  readonly executionId = computed(() => Number(this.params().get('executionId')));
  private readonly ownerId = computed(() => this.auth.user()?.id);
  private readonly record = signal<{ owner: string | number; value: WorkoutExecutionResponse } | null>(null);
  private readonly revision = signal(0);
  readonly execution = computed(() => this.record()?.owner === this.ownerId() ? this.record()?.value ?? null : null);
  readonly activeSet = signal<{ exerciseId: number; number: number } | null>(null);
  readonly finishConfirmation = signal(false);
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly feedback = signal('');
  private readonly historyRecords = signal<ExerciseHistoryResponse[]>([]);
  readonly history = computed(() => this.execution() ? this.historyRecords() : []);
  readonly historyLoading = signal(false);
  readonly historyError = signal('');
  readonly now = signal(Date.now());
  readonly form = this.formBuilder.nonNullable.group({
    weightKg: ['', [Validators.required, Validators.min(0), Validators.max(9999999999999999)]],
    repetitions: ['', [Validators.required, Validators.min(1), Validators.max(2147483647), Validators.pattern(/^\d+$/)]],
    observation: ['', Validators.maxLength(500)],
  });
  readonly currentExercise = computed(() => {
    const exercises = this.execution()?.exercises ?? [];
    const id = Number(this.params().get('planId'));
    return exercises.find(item => item.id === id)
      ?? exercises.find(item => !this.isExerciseComplete(item)) ?? exercises[0] ?? null;
  });
  readonly displayedSets = computed(() => {
    const exercise = this.currentExercise();
    if (!exercise) return [];
    const draft = this.activeSet();
    const lastNumber = Math.max(exercise.plannedSets, ...exercise.sets.map(set => set.number),
      draft?.exerciseId === exercise.id ? draft.number : 0);
    const saved = new Map(exercise.sets.map(set => [set.number, set]));
    return Array.from({ length: lastNumber }, (_, index) => {
      const number = index + 1;
      const set = saved.get(number);
      return { number, extra: number > exercise.plannedSets, weightKg: set?.load ?? null,
        repetitions: set?.repetitions ?? null, observation: set?.observation ?? '', recordedAt: set?.recordedAt ?? null };
    });
  });
  private readonly lastSaved = computed(() => this.execution()?.exercises.flatMap(exercise =>
    exercise.sets.map(set => ({ at: Date.parse(set.recordedAt), seconds: exercise.plannedRestSeconds })),
  ).sort((a, b) => b.at - a.at)[0] ?? null);
  readonly restRemaining = computed(() => {
    const last = this.lastSaved();
    return this.execution()?.status === 'InProgress' && last
      ? Math.max(0, Math.ceil((last.at + last.seconds * 1000 - this.now()) / 1000)) : 0;
  });
  readonly restDuration = computed(() => this.lastSaved()?.seconds ?? 0);
  readonly restProgress = computed(() => this.restDuration() ? Math.min(100, this.restRemaining() / this.restDuration() * 100) : 0);

  constructor() {
    effect(onCleanup => {
      const owner = this.ownerId();
      const id = this.executionId();
      this.revision();
      untracked(() => {
        this.record.set(null); this.feedback.set(''); this.activeSet.set(null);
        this.finishConfirmation.set(false); this.loading.set(owner !== undefined);
      });
      if (owner === undefined) return;
      if (!Number.isInteger(id) || id <= 0) {
        this.loading.set(false); this.feedback.set('Identificador de execução inválido.'); return;
      }
      const request = this.api.get(id).subscribe({
        next: value => { this.record.set({ owner, value }); this.loading.set(false); },
        error: error => {
          this.loading.set(false); this.feedback.set(apiErrorMessage(error, 'Não foi possível carregar a execução.'));
        },
      });
      onCleanup(() => request.unsubscribe());
    });
    effect(onCleanup => {
      const exerciseId = this.currentExercise()?.exerciseId;
      this.ownerId();
      untracked(() => { this.historyRecords.set([]); this.historyError.set(''); this.historyLoading.set(exerciseId !== undefined); });
      if (exerciseId === undefined) return;
      const request = this.api.history(exerciseId).subscribe({
        next: value => { this.historyRecords.set(value); this.historyLoading.set(false); },
        error: () => { this.historyLoading.set(false); this.historyError.set('Não foi possível carregar o histórico.'); },
      });
      onCleanup(() => request.unsubscribe());
    });
    interval(1000).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.now.set(Date.now()));
  }

  reload(): void { this.revision.update(value => value + 1); }
  isExerciseComplete(exercise: ExecutionExerciseResponse): boolean { return this.completedSeries(exercise) >= exercise.plannedSets; }
  completedSeries(exercise: ExecutionExerciseResponse): number { return exercise.sets.filter(set => set.number <= exercise.plannedSets).length; }
  selectExercise(exercise: ExecutionExerciseResponse): void {
    if (this.busy()) return;
    this.cancelSet();
    void this.router.navigate(['/execucao', this.executionId(), exercise.id]);
  }
  beginSet(exercise: ExecutionExerciseResponse, number: number): void {
    if (this.busy() || this.execution()?.status !== 'InProgress') return;
    const set = exercise.sets.find(item => item.number === number);
    this.activeSet.set({ exerciseId: exercise.id, number });
    this.form.reset({ weightKg: set ? String(set.load) : '', repetitions: set ? String(set.repetitions) : '', observation: set?.observation ?? '' });
  }
  cancelSet(): void { this.activeSet.set(null); this.form.reset(); }
  recordSet(): void {
    const active = this.activeSet();
    this.form.markAllAsTouched();
    if (!active || this.form.invalid || this.busy()) return;
    const { weightKg, repetitions, observation } = this.form.getRawValue();
    this.save(this.api.recordSet(this.executionId(), active.exerciseId, active.number,
      Number(weightKg), Number(repetitions), observation.trim()), false);
  }
  addExtraSet(exercise: ExecutionExerciseResponse): void {
    this.beginSet(exercise, Math.max(exercise.plannedSets, ...exercise.sets.map(set => set.number)) + 1);
  }
  timerLabel(): string {
    const remaining = this.restRemaining();
    return `${String(Math.floor(remaining / 60)).padStart(2, '0')}:${String(remaining % 60).padStart(2, '0')}`;
  }
  finishWorkout(): void {
    if (this.busy() || this.execution()?.status !== 'InProgress') return;
    if (!this.finishConfirmation()) { this.finishConfirmation.set(true); return; }
    this.save(this.api.finish(this.executionId()), true);
  }
  private save(request: Observable<WorkoutExecutionResponse>, finish: boolean): void {
    const owner = this.ownerId();
    if (owner === undefined) return;
    this.busy.set(true); this.feedback.set('');
    request.pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.busy.set(false))).subscribe({
      next: value => {
        if (value.id !== this.executionId()) return;
        this.record.set({ owner, value }); this.now.set(Date.now()); this.cancelSet();
        if (finish) void this.router.navigate(['/home']);
      },
      error: error => this.feedback.set(apiErrorMessage(error, 'Não foi possível salvar. Seus campos foram mantidos; confira a conexão e tente novamente.')),
    });
  }
}
