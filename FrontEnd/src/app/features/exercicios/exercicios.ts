import { Component, computed, DestroyRef, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NgTemplateOutlet } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Exercicio } from '../../data-access/models/exercicio.model';
import { catchError, finalize, map, of, switchMap, throwError } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { ExerciseImageDirective } from '../../core/auth/exercise-image.directive';
import { PartialSaveError } from '../../data-access/owned-api-collection';
import { ExerciciosDataService } from './exercicios-data.service';

const DEFAULT_EXERCISE_IMAGE = '/assets/default-exercise.svg';
const normalizeName = (value: string) => value.trim().normalize('NFD').replace(/\p{Diacritic}/gu, '').toLocaleLowerCase('pt-BR');

@Component({
  selector: 'app-exercicios',
  imports: [NgTemplateOutlet, ReactiveFormsModule, ExerciseImageDirective],
  templateUrl: './exercicios.html',
  styleUrl: './exercicios.scss',
})
export class Exercicios {
  private readonly formBuilder = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  readonly data = inject(ExerciciosDataService);
  readonly formVisible = signal(false);
  readonly editingId = signal<number | null>(null);
  readonly feedback = signal<{ type: 'success' | 'error'; message: string } | null>(null);
  readonly busy = signal(false);
  readonly filtersOpen = signal(false);
  readonly defaultImage = DEFAULT_EXERCISE_IMAGE;
  readonly imagePreview = signal<string | null>(null);
  readonly imageError = signal('');
  private selectedFile: File | null = null;
  private removePhoto = false;
  private previewUrl: string | null = null;
  readonly filters = this.formBuilder.nonNullable.group({
    name: '',
    muscleGroupId: this.formBuilder.control<number | null>(null),
    status: this.formBuilder.nonNullable.control<'all' | 'active' | 'inactive'>('all'),
  });
  private readonly filterValues = toSignal(
    this.filters.valueChanges.pipe(map(() => this.filters.getRawValue())),
    { initialValue: this.filters.getRawValue() },
  );
  readonly activeFilterCount = computed(() => {
    const { name, muscleGroupId, status } = this.filterValues();
    return Number(name.trim().length > 0) + Number(muscleGroupId !== null) + Number(status !== 'all');
  });
  readonly filteredExercises = computed(() => {
    const { name, muscleGroupId, status } = this.filterValues();
    const query = normalizeName(name);
    return this.data.userExercises().filter(exercise =>
      normalizeName(exercise.name).includes(query)
      && (muscleGroupId === null || exercise.muscleGroupId === muscleGroupId)
      && (status === 'all' || exercise.active === (status === 'active')));
  });
  readonly form = this.formBuilder.nonNullable.group({
    muscleGroupId: this.formBuilder.control<number | null>(null, Validators.required),
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)]],
    description: ['', Validators.maxLength(500)],
    active: [true],
  });

  constructor() {
    this.data.reload();
    const auth = inject(AuthService);
    const userId = computed(() => auth.user()?.id);
    effect(() => { userId(); untracked(() => this.cancelForm()); });
    this.destroyRef.onDestroy(() => this.clearPreview());
  }

  addExercise(): void {
    this.clearPreview();
    this.editingId.set(null);
    this.form.reset({ muscleGroupId: null, name: '', description: '', active: true });
    this.feedback.set(null);
    this.formVisible.set(true);
  }

  editExercise(exercise: Exercicio): void {
    this.clearPreview();
    this.imagePreview.set(exercise.photo);
    this.editingId.set(exercise.id);
    this.form.reset({ muscleGroupId: exercise.muscleGroupId, name: exercise.name, description: exercise.description, active: exercise.active });
    this.feedback.set(null);
    this.formVisible.set(true);
  }

  cancelForm(): void {
    this.clearPreview();
    this.formVisible.set(false);
    this.editingId.set(null);
    this.form.reset({ muscleGroupId: null, name: '', description: '', active: true });
    this.feedback.set(null);
  }

  selectImage(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;
    const supportedType = ['image/jpeg', 'image/png'].includes(file.type)
      || (!file.type && /\.(jpe?g|png)$/i.test(file.name));
    if (!supportedType || file.size === 0 || file.size > 10 * 1024 * 1024) {
      this.imageError.set('Selecione uma imagem JPEG ou PNG de até 10 MB.');
      return;
    }
    if (this.previewUrl) URL.revokeObjectURL(this.previewUrl);
    this.selectedFile = file;
    this.removePhoto = false;
    this.previewUrl = URL.createObjectURL(file);
    this.imagePreview.set(this.previewUrl);
    this.imageError.set('');
  }

  removeImage(): void {
    if (this.previewUrl) URL.revokeObjectURL(this.previewUrl);
    this.previewUrl = null;
    this.selectedFile = null;
    this.removePhoto = true;
    this.imagePreview.set(null);
    this.imageError.set('');
  }

  private clearPreview(): void {
    if (this.previewUrl) URL.revokeObjectURL(this.previewUrl);
    this.previewUrl = null;
    this.selectedFile = null;
    this.removePhoto = false;
    this.imagePreview.set(null);
    this.imageError.set('');
  }

  saveExercise(): void {
    if (this.busy() || this.data.loading() || this.data.error()) return;
    this.form.markAllAsTouched();
    this.feedback.set(null);
    if (this.form.invalid || this.imageError()) {
      this.feedback.set({ type: 'error', message: 'Revise os campos indicados antes de salvar.' });
      return;
    }

    const { muscleGroupId, name, description, active } = this.form.getRawValue();
    if (muscleGroupId === null) return;

    const editingId = this.editingId();
    const original = editingId === null ? null : this.data.userExercises().find(exercise => exercise.id === editingId) ?? null;
    const statusChanged = original !== null && original.active !== active;
    const detailsChanged = original === null || original.muscleGroupId !== muscleGroupId || original.name !== name.trim() || original.description !== description.trim();
    const imageChanged = this.selectedFile !== null || (this.removePhoto && original?.photo);
    if (original !== null && !detailsChanged && !statusChanged && !imageChanged) {
      this.cancelForm();
      this.feedback.set({ type: 'success', message: 'Nenhuma alteração para salvar.' });
      return;
    }
    if (detailsChanged && !this.data.availableMuscleGroups().some(group => group.id === muscleGroupId)) {
      this.feedback.set({ type: 'error', message: 'Selecione um grupo muscular ativo para salvar os dados do exercício.' });
      return;
    }
    const message = editingId === null
      ? 'Exercício cadastrado.'
      : statusChanged
        ? `Exercício ${active ? 'reativado' : 'inativado'}.`
        : 'Exercício atualizado.';
    const request = editingId === null
      ? this.data.createExercise({ muscleGroupId, name: name.trim(), description: description.trim() })
      : !detailsChanged && !statusChanged && original
        ? of(original)
        : this.data.updateExercise(editingId, { muscleGroupId, name: name.trim(), description: description.trim(), active }, statusChanged, detailsChanged);
    this.busy.set(true);
    request.pipe(
      switchMap(exercise => {
        const imageRequest = this.selectedFile ? this.data.uploadImage(exercise.id, this.selectedFile)
          : this.removePhoto && exercise.photo ? this.data.removeImage(exercise.id) : of(exercise);
        return imageRequest.pipe(catchError(error => {
          this.editingId.set(exercise.id);
          if (editingId === null) this.filters.reset({ name: '', muscleGroupId: null, status: 'all' });
          return throwError(() => new Error('Os dados foram salvos, mas não foi possível salvar a imagem. Confira o arquivo e tente novamente.', { cause: error }));
        }));
      }),
      takeUntilDestroyed(this.destroyRef), finalize(() => this.busy.set(false))).subscribe({
      next: () => { this.cancelForm(); this.feedback.set({ type: 'success', message }); },
      error: error => this.feedback.set({ type: 'error', message: error instanceof PartialSaveError || (error instanceof Error && error.cause) ? error.message : 'Não foi possível salvar o exercício. Confira o grupo muscular selecionado.' }),
    });
  }
}