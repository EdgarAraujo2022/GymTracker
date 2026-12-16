import { afterNextRender, Component, computed, DestroyRef, effect, ElementRef, inject, Injector, signal, untracked, viewChild } from '@angular/core';
import { DatePipe } from '@angular/common';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize, interval, map, Observable } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { ExerciseImageDirective } from '../../core/auth/exercise-image.directive';
import { apiErrorMessage } from '../../data-access/api-error-message';
import { ExecutionExerciseResponse, ExerciseHistoryResponse, WorkoutExecutionResponse } from '../../data-access/models/workout-api.model';
import { EstimativaCalorias } from '../medidas/estimativa-calorias';
import { WorkoutExecutionService } from './workout-execution.service';
import { elapsedTimeLabel } from './elapsed-time';
import { ExerciseHistory } from './exercise-history';
import { RestSoundService } from './rest-sound.service';
import { setPerformance } from './set-performance';
import { FinishedWorkout } from './finished-workout';

@Component({
  selector: 'app-execucao-treino',
  imports: [DatePipe, ReactiveFormsModule, RouterLink, EstimativaCalorias, ExerciseHistory, ExerciseImageDirective],
  templateUrl: './execucao-treino.html',
  styleUrl: './execucao-treino.scss',
  host: { '(document:click)': 'restSound.unlock()' },
})
export class ExecucaoTreino {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly formBuilder = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly auth = inject(AuthService);
  private readonly api = inject(WorkoutExecutionService);
  protected readonly restSound = inject(RestSoundService);
  private readonly injector = inject(Injector);
  private readonly exerciseCard = viewChild<ElementRef<HTMLElement>>('exerciseCard');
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
  readonly savingSet = signal(false);
  readonly removalCandidate = signal<{ exerciseId: number; number: number } | null>(null);
  readonly removingSet = signal(false);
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
  readonly hasSets = computed(() => this.execution()?.exercises.some(exercise => exercise.sets.length > 0) ?? false);
  readonly performanceLabels = {
    below: { icon: '▼', text: 'Abaixo' }, target: { icon: '✓', text: 'No alvo' }, above: { icon: '▲', text: 'Acima' },
  };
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
        repetitions: set?.repetitions ?? null, observation: set?.observation ?? '', recordedAt: set?.recordedAt ?? null,
        performance: set ? setPerformance(
          { repetitions: exercise.plannedRepetitions, weight: exercise.plannedWeight ?? null }, set) : null };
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
  readonly elapsedTime = computed(() => {
    const run = this.execution();
    return run?.status === 'InProgress' ? elapsedTimeLabel(run.startedAt, this.now()) : '';
  });
  readonly restDuration = computed(() => this.lastSaved()?.seconds ?? 0);
  readonly restProgress = computed(() => this.restDuration() ? Math.min(100, this.restRemaining() / this.restDuration() * 100) : 0);

  constructor() {
    effect(onCleanup => {
      const owner = this.ownerId();
      const id = this.executionId();
      this.revision();
      untracked(() => {
        this.record.set(null); this.feedback.set(''); this.activeSet.set(null); this.removalCandidate.set(null);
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
    // Intervalo menor que um segundo para a contagem não pular números nem avisos sonoros.
    interval(250).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.tick());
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
    this.removalCandidate.set(null); this.feedback.set('');
    this.activeSet.set({ exerciseId: exercise.id, number });
    this.form.reset({ weightKg: set ? String(set.load) : '', repetitions: set ? String(set.repetitions) : '', observation: set?.observation ?? '' });
  }
  cancelSet(): void { this.activeSet.set(null); this.removalCandidate.set(null); this.form.reset(); }
  askRemoval(exercise: ExecutionExerciseResponse, number: number): void {
    if (this.busy() || this.execution()?.status !== 'InProgress') return;
    this.cancelSet(); this.feedback.set('');
    this.removalCandidate.set({ exerciseId: exercise.id, number });
  }
  removeSet(): void {
    const candidate = this.removalCandidate();
    if (!candidate || this.busy()) return;
    this.removingSet.set(true);
    this.save(this.api.removeSet(this.executionId(), candidate.exerciseId, candidate.number), false);
  }
  recordSet(): void {
    const active = this.activeSet();
    this.form.markAllAsTouched();
    if (!active || this.form.invalid || this.busy()) return;
    const wasComplete = this.isExerciseCompleteById(active.exerciseId);
    const { weightKg, repetitions, observation } = this.form.getRawValue();
    this.savingSet.set(true);
    this.save(this.api.recordSet(this.executionId(), active.exerciseId, active.number,
      Number(weightKg), Number(repetitions), observation.trim()), false, () => {
      if (!wasComplete && this.isExerciseCompleteById(active.exerciseId)) this.advanceFrom(active.exerciseId);
    });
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
  private tick(): void {
    const previous = this.restRemaining();
    this.now.set(Date.now());
    const remaining = this.restRemaining();
    if (remaining >= previous) return;
    if (remaining === 0) this.restSound.play('end');
    else if (remaining <= 5) this.restSound.play('countdown');
  }
  private isExerciseCompleteById(id: number): boolean {
    return this.execution()?.exercises.some(item => item.id === id && this.isExerciseComplete(item)) ?? false;
  }
  /** Abre o próximo exercício pendente na ordem do treino, voltando ao início se necessário. */
  private advanceFrom(exerciseId: number): void {
    const exercises = this.execution()?.exercises ?? [];
    const index = exercises.findIndex(item => item.id === exerciseId);
    const next = [...exercises.slice(index + 1), ...exercises.slice(0, index)].find(item => !this.isExerciseComplete(item));
    if (!next) return;
    const showCard = () => afterNextRender(
      () => this.exerciseCard()?.nativeElement.scrollIntoView?.({ behavior: 'smooth', block: 'start' }),
      { injector: this.injector },
    );
    // Sem exercício na URL, a tela já exibe sozinha o primeiro pendente.
    if (!this.params().has('planId')) { showCard(); return; }
    void this.router.navigate(['/execucao', this.executionId(), next.id]).then(done => { if (done) showCard(); });
  }
  private save(request: Observable<WorkoutExecutionResponse>, finish: boolean, saved?: () => void): void {
    const owner = this.ownerId();
    if (owner === undefined) return;
    this.busy.set(true); this.feedback.set('');
    request.pipe(takeUntilDestroyed(this.destroyRef), finalize(() => { this.busy.set(false); this.savingSet.set(false); this.removingSet.set(false); })).subscribe({
      next: value => {
        if (value.id !== this.executionId()) return;
        const previousRest = this.lastSaved()?.at;
        this.record.set({ owner, value }); this.now.set(Date.now()); this.cancelSet();
        // Excluir a última série volta ao descanso anterior, que não deve soar como um novo início.
        if ((this.lastSaved()?.at ?? 0) > (previousRest ?? 0) && this.restRemaining() > 0) this.restSound.play('start');
        saved?.();
        if (finish) void this.router.navigate(['/home'], { state: { finishedWorkout: {
          name: value.workoutName, calories: value.estimatedCalories ?? null,
          hasSets: value.exercises.some(exercise => exercise.sets.length > 0),
        } satisfies FinishedWorkout } });
      },
      error: error => this.feedback.set(apiErrorMessage(error, this.removingSet()
        ? 'Não foi possível excluir a série. Confira a conexão e tente novamente.'
        : 'Não foi possível salvar. Seus campos foram mantidos; confira a conexão e tente novamente.')),
    });
  }
}
