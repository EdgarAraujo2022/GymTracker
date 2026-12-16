import { DatePipe } from '@angular/common';
import { Component, computed, DestroyRef, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize, forkJoin, interval, Observable } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { ExerciseImageDirective } from '../../core/auth/exercise-image.directive';
import { apiErrorMessage } from '../../data-access/api-error-message';
import { EstimativaCalorias } from '../medidas/estimativa-calorias';
import { CardioDataService, CardioExercise, CardioExecution } from './cardio-data.service';

@Component({
  selector: 'app-cardio',
  imports: [DatePipe, ReactiveFormsModule, RouterLink, EstimativaCalorias, ExerciseImageDirective],
  templateUrl: './cardio.html',
  styleUrl: './cardio.scss',
})
export class Cardio {
  private readonly api = inject(CardioDataService);
  private readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly builder = inject(FormBuilder);
  private readonly params = toSignal(this.route.paramMap, { initialValue: this.route.snapshot.paramMap });
  private readonly owner = computed(() => this.auth.user()?.id);
  private readonly revision = signal(0);
  private readonly record = signal<{ owner: string | number; value: CardioExecution } | null>(null);
  private readonly receivedAt = signal(0);
  readonly tick = signal(performance.now());
  readonly execution = computed(() => this.record()?.owner === this.owner() ? this.record()?.value ?? null : null);
  readonly exercises = signal<CardioExercise[]>([]);
  readonly loading = signal(true);
  readonly loadFailed = signal(false);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly mode = signal<'timer' | 'manual'>('timer');
  readonly confirmingDiscard = signal(false);
  readonly form = this.builder.group({
    exerciseId: this.builder.control<number | null>(null, Validators.required),
    hours: this.builder.nonNullable.control(0, [Validators.required, Validators.min(0), Validators.max(596523), Validators.pattern(/^\d+$/)]),
    minutes: this.builder.nonNullable.control(0, [Validators.required, Validators.min(0), Validators.max(59), Validators.pattern(/^\d+$/)]),
    seconds: this.builder.nonNullable.control(0, [Validators.required, Validators.min(0), Validators.max(59), Validators.pattern(/^\d+$/)]),
    distanceKm: this.builder.control<number | null>(null, [Validators.min(0), Validators.max(9999999.999), Validators.pattern(/^\d+(\.\d{1,3})?$/)]),
    observation: this.builder.nonNullable.control('', Validators.maxLength(500)),
  });
  readonly elapsedSeconds = computed(() => {
    const execution = this.execution();
    if (!execution) return 0;
    const base = execution.elapsedTicks / 10000000;
    if (!execution.runningSince) return Math.floor(base);
    const serverElapsed = (Date.parse(execution.serverNow) - Date.parse(execution.runningSince)) / 1000;
    return Math.max(0, Math.floor(base + serverElapsed + (this.tick() - this.receivedAt()) / 1000));
  });

  constructor() {
    effect(onCleanup => {
      const owner = this.owner();
      const idText = this.params().get('id');
      this.revision();
      untracked(() => {
        this.record.set(null); this.exercises.set([]); this.error.set(''); this.loadFailed.set(false);
        this.loading.set(owner !== undefined); this.confirmingDiscard.set(false);
      });
      if (owner === undefined) return;
      const id = idText === null ? null : Number(idText);
      if (id !== null && (!Number.isInteger(id) || id <= 0)) {
        this.error.set('Identificador de cardio inválido.'); this.loading.set(false); return;
      }
      const subscription = forkJoin({
        exercises: this.api.exercises(),
        execution: id === null ? this.api.active() : this.api.get(id),
      }).subscribe({
        next: result => {
          if (owner !== this.owner()) return;
          this.exercises.set(result.exercises); this.setExecution(owner, result.execution); this.loading.set(false);
        },
        error: error => {
          if (owner !== this.owner()) return;
          this.error.set(apiErrorMessage(error, 'Não foi possível carregar o cardio.')); this.loadFailed.set(true); this.loading.set(false);
        },
      });
      onCleanup(() => subscription.unsubscribe());
    });
    interval(1000).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.tick.set(performance.now()));
  }

  reload(): void { this.revision.update(value => value + 1); }
  start(): void {
    this.form.controls.exerciseId.markAsTouched();
    const exerciseId = this.form.controls.exerciseId.value;
    if (!exerciseId || this.busy()) return;
    this.save(this.api.start(exerciseId));
  }
  manual(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.busy()) return;
    const { exerciseId, hours, minutes, seconds, distanceKm, observation } = this.form.getRawValue();
    const duration = hours * 3600 + minutes * 60 + seconds;
    if (!exerciseId || duration <= 0 || duration > 2147483647) {
      this.error.set('Informe uma duração válida maior que zero.'); return;
    }
    this.save(this.api.manual(exerciseId, duration, distanceKm, observation.trim() || null));
  }
  pauseOrResume(): void {
    const execution = this.execution();
    if (!execution || execution.finishedAt || this.busy()) return;
    this.save(execution.runningSince ? this.api.pause(execution.id) : this.api.resume(execution.id));
  }
  finish(): void {
    const execution = this.execution();
    this.form.controls.distanceKm.markAsTouched(); this.form.controls.observation.markAsTouched();
    if (!execution || execution.finishedAt || this.busy() || this.form.controls.distanceKm.invalid || this.form.controls.observation.invalid) return;
    if (this.elapsedSeconds() < 1) { this.error.set('Aguarde ao menos um segundo antes de finalizar.'); return; }
    const { distanceKm, observation } = this.form.getRawValue();
    this.save(this.api.finish(execution.id, distanceKm, observation.trim() || null));
  }
  discard(): void {
    const execution = this.execution();
    const owner = this.owner();
    if (!execution || execution.finishedAt || owner === undefined || this.busy()) return;
    this.busy.set(true); this.error.set('');
    this.api.discard(execution.id).pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.busy.set(false))).subscribe({
      next: () => { if (owner === this.owner()) void this.router.navigate(['/cardio']).then(() => this.reload()); },
      error: error => { if (owner === this.owner()) this.error.set(apiErrorMessage(error, 'Não foi possível descartar o cardio.')); },
    });
  }
  durationLabel(seconds: number): string {
    return `${String(Math.floor(seconds / 3600)).padStart(2, '0')}:${String(Math.floor(seconds / 60) % 60).padStart(2, '0')}:${String(seconds % 60).padStart(2, '0')}`;
  }
  private save(request: Observable<CardioExecution>): void {
    const owner = this.owner();
    if (owner === undefined || this.busy()) return;
    this.busy.set(true); this.error.set('');
    request.pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.busy.set(false))).subscribe({
      next: value => {
        if (owner !== this.owner()) return;
        this.setExecution(owner, value);
        if (value.finishedAt && this.params().get('id') === null) void this.router.navigate(['/cardio', value.id]);
      },
      error: error => { if (owner === this.owner()) this.error.set(apiErrorMessage(error, 'Não foi possível salvar o cardio. Tente novamente.')); },
    });
  }
  private setExecution(owner: string | number, value: CardioExecution | null): void {
    this.receivedAt.set(performance.now()); this.tick.set(performance.now());
    this.record.set(value ? { owner, value } : null);
  }
}
