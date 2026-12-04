import { Component, computed, DestroyRef, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NgTemplateOutlet } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { PartialSaveError } from '../../data-access/owned-api-collection';
import { GruposMuscularesDataService, MuscleGroup } from './grupos-musculares-data.service';

const DEFAULT_GROUP_IMAGE = '/assets/default-muscle-group.svg';

@Component({
  selector: 'app-grupos-musculares',
  imports: [NgTemplateOutlet, ReactiveFormsModule],
  templateUrl: './grupos-musculares.html',
  styleUrl: './grupos-musculares.scss',
})
export class GruposMusculares {
  private readonly formBuilder = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  readonly data = inject(GruposMuscularesDataService);
  readonly formVisible = signal(false);
  readonly editingId = signal<number | null>(null);
  readonly feedback = signal<{ type: 'success' | 'error'; message: string } | null>(null);
  readonly busy = signal(false);
  readonly defaultImage = DEFAULT_GROUP_IMAGE;
  readonly form = this.formBuilder.nonNullable.group({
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

  addGroup(): void {
    this.editingId.set(null);
    this.form.reset({ name: '', description: '', active: true });
    this.feedback.set(null);
    this.formVisible.set(true);
  }

  editGroup(group: MuscleGroup): void {
    this.editingId.set(group.id);
    this.form.reset({ name: group.name, description: group.description, active: group.active });
    this.feedback.set(null);
    this.formVisible.set(true);
  }

  cancelForm(): void {
    this.formVisible.set(false);
    this.editingId.set(null);
    this.form.reset({ name: '', description: '', active: true });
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

    const { name, description, active } = this.form.getRawValue();
    const editingId = this.editingId();
    const original = editingId === null ? null : this.data.userGroups().find(group => group.id === editingId) ?? null;
    const statusChanged = original !== null && original.active !== active;
    const message = editingId === null
      ? 'Grupo muscular cadastrado.'
      : statusChanged
        ? `Grupo muscular ${active ? 'reativado' : 'inativado'}.`
        : 'Grupo muscular atualizado.';
    const request = editingId === null
      ? this.data.createGroup(name.trim(), description.trim())
      : this.data.updateGroup(editingId, { name: name.trim(), description: description.trim(), active }, statusChanged);
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.busy.set(false))).subscribe({
      next: () => { this.cancelForm(); this.feedback.set({ type: 'success', message }); },
      error: error => this.feedback.set({ type: 'error', message: error instanceof PartialSaveError ? error.message : 'Não foi possível salvar o grupo muscular.' }),
    });
  }
}