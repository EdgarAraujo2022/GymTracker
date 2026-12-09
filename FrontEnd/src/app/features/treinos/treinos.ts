import { Component, computed, DestroyRef, effect, inject, signal, untracked } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize, map, Observable } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { ExerciseImageDirective } from '../../core/auth/exercise-image.directive';
import { apiErrorMessage } from '../../data-access/api-error-message';
import { WorkoutExerciseResponse, WorkoutResponse } from '../../data-access/models/workout-api.model';
import { ExerciciosDataService } from '../exercicios/exercicios-data.service';
import { GruposTreinoDataService } from '../grupos-treino/grupos-treino-data.service';
import { estimatedMinutes } from './workout-duration';
import { WorkoutsDataService } from './workouts-data.service';

const integer = [Validators.required, Validators.min(1), Validators.max(2147483647), Validators.pattern(/^\d+$/)];

@Component({
  selector: 'app-treinos',
  imports: [NgTemplateOutlet, ReactiveFormsModule, RouterLink, ExerciseImageDirective],
  templateUrl: './treinos.html',
  styleUrls: ['../grupos-treino/grupos-treino.scss', './treinos.scss'],
})
export class Treinos {
  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly auth = inject(AuthService);
  readonly data = inject(WorkoutsDataService);
  readonly groups = inject(GruposTreinoDataService);
  readonly catalog = inject(ExerciciosDataService);
  readonly groupId = toSignal(inject(ActivatedRoute).paramMap.pipe(map(params => Number(params.get('groupId')))), { initialValue: 0 });
  readonly group = computed(() => this.groups.userGroups().find(item => item.id === this.groupId()));
  readonly workouts = computed(() => this.data.workouts()
    .filter(item => item.workoutGroupId === this.groupId())
    .sort((a, b) => a.order - b.order || a.id - b.id)
    .map(item => ({ ...item, estimatedMinutes: estimatedMinutes(item.exercises) })));
  readonly availableExercises = computed(() => this.catalog.userExercises().filter(item => item.active));
  readonly muscleGroupFilter = this.fb.nonNullable.control(0);
  readonly selectedMuscleGroup = toSignal(this.muscleGroupFilter.valueChanges, { initialValue: 0 });
  readonly filteredExercises = computed(() => this.availableExercises().filter(item =>
    !this.selectedMuscleGroup() || item.muscleGroupId === this.selectedMuscleGroup()));
  readonly editingId = signal<number | null>(null);
  readonly formVisible = signal(false);
  readonly prescriptionOpen = signal(false);
  readonly compositionId = signal<number | null>(null);
  readonly composition = computed(() => this.workouts().find(item => item.id === this.compositionId()));
  readonly editingAssociation = signal<WorkoutExerciseResponse | null>(null);
  readonly removingId = signal<number | null>(null);
  readonly busy = signal(false);
  readonly feedback = signal<{ type: 'error' | 'success'; message: string } | null>(null);
  readonly metadata = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)]],
    description: ['', Validators.maxLength(500)],
    order: [1, integer],
  });
  readonly prescription = this.fb.nonNullable.group({
    exerciseId: [0, integer], order: [1, integer], sets: [1, integer],
    repetitions: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(20)]],
    restSeconds: [0, [Validators.required, Validators.min(0), Validators.max(2147483647), Validators.pattern(/^\d+$/)]],
    suggestedWeight: this.fb.control<number | null>(null, [Validators.min(0), Validators.max(9999999999999999), Validators.pattern(/^\d+(?:\.\d{1,2})?$/)]),
    observation: ['', Validators.maxLength(500)],
  });

  constructor() {
    const user = computed(() => this.auth.user()?.id);
    effect(() => { user(); this.groupId(); untracked(() => this.cancel()); });
    this.muscleGroupFilter.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(groupId => {
      const selected = this.availableExercises().find(exercise => exercise.id === this.prescription.controls.exerciseId.value);
      if (groupId && selected && selected.muscleGroupId !== groupId) this.prescription.controls.exerciseId.setValue(0);
    });
    this.reload();
  }
  reload(): void { this.data.reload(); this.groups.reload(); this.catalog.reload(); }
  cancel(): void {
    this.formVisible.set(false); this.editingId.set(null); this.compositionId.set(null);
    this.editingAssociation.set(null); this.prescriptionOpen.set(false); this.removingId.set(null); this.feedback.set(null);
  }
  newWorkout(): void {
    this.cancel(); this.metadata.reset({ name: '', description: '', order: Math.max(0, ...this.workouts().map(item => item.order)) + 1 });
    this.resetPrescription(); this.formVisible.set(true);
  }
  edit(workout: WorkoutResponse): void {
    this.cancel(); this.editingId.set(workout.id);
    this.metadata.reset({ name: workout.name, description: workout.description ?? '', order: workout.order }); this.formVisible.set(true);
  }
  saveWorkout(): void {
    if (this.busy()) return;
    this.metadata.markAllAsTouched();
    const id = this.editingId();
    if (id === null) this.prescription.markAllAsTouched();
    if (this.metadata.invalid || (id === null && this.prescription.invalid)) {
      this.feedback.set({ type: 'error', message: 'Revise os campos obrigatórios e seus limites antes de salvar.' }); return;
    }
    const metadata = this.metadata.getRawValue();
    metadata.name = metadata.name.trim(); metadata.description = metadata.description.trim();
    const config = this.prescription.getRawValue();
    this.run(id === null ? this.data.create(this.groupId(), metadata, config) : this.data.update(id, metadata),
      id === null ? 'Treino cadastrado. Você já pode adicionar outros exercícios.' : 'Treino atualizado.',
      workout => { this.formVisible.set(false); this.editingId.set(null); this.compose(workout); });
  }
  toggleActive(workout: WorkoutResponse): void {
    this.run(this.data.setActive(workout.id, !workout.isActive), workout.isActive ? 'Treino inativado.' : 'Treino ativado.');
  }
  compose(workout: WorkoutResponse): void {
    this.formVisible.set(false); this.editingId.set(null); this.compositionId.set(workout.id);
    this.prescriptionOpen.set(false); this.removingId.set(null);
    this.resetPrescription();
  }
  editExercise(item: WorkoutExerciseResponse): void {
    this.editingAssociation.set(item); this.prescriptionOpen.set(true); this.removingId.set(null);
    this.prescription.reset({ exerciseId: item.exerciseId, order: item.order, sets: item.sets,
      repetitions: item.repetitions, restSeconds: item.restSeconds, suggestedWeight: item.suggestedWeight, observation: item.observation ?? '' });
  }
  resetPrescription(): void {
    this.editingAssociation.set(null);
    this.muscleGroupFilter.reset(0);
    this.prescription.reset({ exerciseId: 0, order: Math.max(0, ...(this.composition()?.exercises.map(item => item.order) ?? [])) + 1,
      sets: 1, repetitions: '', restSeconds: 0, suggestedWeight: null, observation: '' });
  }
  saveExercise(): void {
    const workout = this.composition();
    if (!workout || this.busy()) return;
    this.prescription.markAllAsTouched();
    if (this.prescription.invalid) {
      this.feedback.set({ type: 'error', message: 'Revise os campos da prescrição antes de salvar.' }); return;
    }
    const { exerciseId, ...config } = this.prescription.getRawValue();
    const editing = this.editingAssociation();
    this.run(editing ? this.data.updateExercise(workout.id, editing.id, config) : this.data.addExercise(workout.id, Number(exerciseId), config),
      'Composição atualizada.', () => { this.resetPrescription(); this.prescriptionOpen.set(false); });
  }
  removeExercise(id: number): void {
    const workout = this.composition();
    if (!workout || this.busy()) return;
    this.run(this.data.removeExercise(workout.id, id), 'Exercício removido da composição. Catálogo e histórico preservados.',
      () => { this.removingId.set(null); this.resetPrescription(); },
      'Não foi possível confirmar a remoção. Ela pode já ter ocorrido; recarregue antes de repetir.');
  }
  private run(request: Observable<WorkoutResponse>, message: string, after?: (workout: WorkoutResponse) => void,
    fallback = 'Não foi possível salvar. Recarregue e tente novamente.'): void {
    if (this.busy()) return;
    this.busy.set(true); this.feedback.set(null);
    request.pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.busy.set(false))).subscribe({
      next: workout => { after?.(workout); this.feedback.set({ type: 'success', message }); },
      error: error => { this.feedback.set({ type: 'error', message: apiErrorMessage(error, fallback) }); this.data.reload(); },
    });
  }
}
