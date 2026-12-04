import { Component, computed, DestroyRef, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NgTemplateOutlet } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { GruposTreinoDataService } from './grupos-treino-data.service';
import { RouterLink } from '@angular/router';
import { WorkoutsDataService } from '../treinos/workouts-data.service';

@Component({
  selector: 'app-grupos-treino',
  imports: [NgTemplateOutlet, ReactiveFormsModule, RouterLink],
  templateUrl: './grupos-treino.html',
  styleUrl: './grupos-treino.scss',
})
export class GruposTreino {
  private readonly formBuilder = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  readonly data = inject(GruposTreinoDataService);
  readonly workouts = inject(WorkoutsDataService);
  readonly formVisible = signal(false);
  readonly editingId = signal<number | null>(null);
  readonly feedback = signal<{ type: 'success' | 'error'; message: string } | null>(null);
  readonly busy = signal(false);
  readonly form = this.formBuilder.nonNullable.group({
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)]],
    description: ['', Validators.maxLength(500)],
  });

  constructor() {
    this.data.reload();
    this.workouts.reload();
    const auth = inject(AuthService);
    const userId = computed(() => auth.user()?.id);
    effect(() => { userId(); untracked(() => this.cancelForm()); });
  }

  workoutCount(groupId: number): number { return this.workouts.workouts().filter(item => item.workoutGroupId === groupId).length; }

  addGroup(): void {
    this.editingId.set(null);
    this.form.reset({ name: '', description: '' });
    this.feedback.set(null);
    this.formVisible.set(true);
  }

  editGroup(group: ReturnType<GruposTreinoDataService['userGroups']>[number]): void {
    this.editingId.set(group.id);
    this.form.reset({ name: group.name, description: group.description });
    this.feedback.set(null);
    this.formVisible.set(true);
  }

  cancelForm(): void {
    this.formVisible.set(false);
    this.editingId.set(null);
    this.form.reset({ name: '', description: '' });
    this.feedback.set(null);
  }

  saveGroup(): void {
    if (this.busy() || this.data.loading() || this.data.error()) return;
    this.form.markAllAsTouched();
    this.feedback.set(null);
    if (this.form.invalid) {
      this.feedback.set({ type: 'error', message: 'Revise os campos indicados antes de salvar.' });
      return;
    }

    const { name, description } = this.form.getRawValue();
    const editingId = this.editingId();
    const request = editingId === null
      ? this.data.createGroup(name.trim(), description.trim())
      : this.data.updateGroup(editingId, name.trim(), description.trim());
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.busy.set(false))).subscribe({
      next: () => {
        this.cancelForm();
        this.feedback.set({ type: 'success', message: editingId === null ? 'Grupo de treino cadastrado.' : 'Grupo de treino atualizado.' });
      },
      error: () => this.feedback.set({ type: 'error', message: 'Não foi possível salvar o grupo de treino.' }),
    });
  }

  toggleActive(group: ReturnType<GruposTreinoDataService['userGroups']>[number]): void {
    if (this.busy() || this.data.loading()) return;
    this.busy.set(true);
    this.data.setActive(group.id, !group.active).pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.busy.set(false))).subscribe({
      next: () => this.feedback.set({ type: 'success', message: group.active ? 'Grupo de treino inativado.' : 'Grupo de treino ativado.' }),
      error: () => this.feedback.set({ type: 'error', message: 'Não foi possível alterar o status do grupo.' }),
    });
  }

  selectCurrent(groupId: number): void {
    if (this.busy() || this.data.loading()) return;
    this.busy.set(true);
    this.data.selectGroup(groupId).pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.busy.set(false))).subscribe({
      next: () => this.feedback.set({ type: 'success', message: 'Grupo selecionado como atual.' }),
      error: () => this.feedback.set({ type: 'error', message: 'Não foi possível selecionar este grupo.' }),
    });
  }
}