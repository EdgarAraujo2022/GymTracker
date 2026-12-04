import { Component, computed, DestroyRef, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NgTemplateOutlet } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Exercicio } from '../../data-access/models/exercicio.model';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { PartialSaveError } from '../../data-access/owned-api-collection';
import { ExerciciosDataService } from './exercicios-data.service';

const DEFAULT_EXERCISE_IMAGE = '/assets/default-exercise.svg';

@Component({
  selector: 'app-exercicios',
  imports: [NgTemplateOutlet, ReactiveFormsModule],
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
  readonly defaultImage = DEFAULT_EXERCISE_IMAGE;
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
  }

  addExercise(): void {
    this.editingId.set(null);
    this.form.reset({ muscleGroupId: null, name: '', description: '', active: true });
    this.feedback.set(null);
    this.formVisible.set(true);
  }

  editExercise(exercise: Exercicio): void {
    this.editingId.set(exercise.id);
    this.form.reset({ muscleGroupId: exercise.muscleGroupId, name: exercise.name, description: exercise.description, active: exercise.active });
    this.feedback.set(null);
    this.formVisible.set(true);
  }

  cancelForm(): void {
    this.formVisible.set(false);
    this.editingId.set(null);
    this.form.reset({ muscleGroupId: null, name: '', description: '', active: true });
    this.feedback.set(null);
  }

  saveExercise(): void {
    if (this.busy() || this.data.loading() || this.data.error()) return;
    this.form.markAllAsTouched();
    this.feedback.set(null);
    if (this.form.invalid) {
      this.feedback.set({ type: 'error', message: 'Revise os campos indicados antes de salvar.' });
      return;
    }

    const { muscleGroupId, name, description, active } = this.form.getRawValue();
    if (muscleGroupId === null) return;

    const editingId = this.editingId();
    const original = editingId === null ? null : this.data.userExercises().find(exercise => exercise.id === editingId) ?? null;
    const statusChanged = original !== null && original.active !== active;
    const detailsChanged = original === null || original.muscleGroupId !== muscleGroupId || original.name !== name.trim() || original.description !== description.trim();
    if (original !== null && !detailsChanged && !statusChanged) {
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
      : this.data.updateExercise(editingId, { muscleGroupId, name: name.trim(), description: description.trim(), active }, statusChanged, detailsChanged);
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.busy.set(false))).subscribe({
      next: () => { this.cancelForm(); this.feedback.set({ type: 'success', message }); },
      error: error => this.feedback.set({ type: 'error', message: error instanceof PartialSaveError ? error.message : 'Não foi possível salvar o exercício. Confira o grupo muscular selecionado.' }),
    });
  }
}