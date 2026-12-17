import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { HomeActivity } from '../../data-access/models/workout-api.model';
import { FinishedWorkout } from '../execucao-treino/finished-workout';
import { EstimativaCalorias } from '../medidas/estimativa-calorias';
import { EvolucaoCorporal } from '../medidas/evolucao-corporal';
import { HomeDataService } from './home-data.service';

function dateKey(date: Date): string {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
}

@Component({
  selector: 'app-home',
  imports: [DatePipe, EstimativaCalorias, EvolucaoCorporal, ReactiveFormsModule, RouterLink],
  templateUrl: './home.html',
  styleUrl: './home.scss',
})
export class Home {
  readonly data = inject(HomeDataService);
  /** Resumo recebido ao finalizar um treino; não reaparece ao recarregar a página. */
  readonly finishedWorkout = signal((inject(Router).getCurrentNavigation()?.extras.state?.['finishedWorkout'] ?? null) as FinishedWorkout | null);
  readonly groupSelectionOpen = signal(false);
  readonly groupSelection = new FormControl<number | null>(null, Validators.required);
  readonly groupForm = new FormGroup({ groupId: this.groupSelection });
  readonly availableGroups = computed(() => this.data.groups().filter(group => group.id !== this.data.currentGroup()?.id));
  readonly month = signal(new Date(new Date().getUTCFullYear(), new Date().getUTCMonth(), 1));
  readonly selectedDate = signal<string | null>(null);
  readonly pendingDeletion = signal<HomeActivity | null>(null);
  readonly restartConfirmation = signal(false);
  readonly weekdays = ['Dom', 'Seg', 'Ter', 'Qua', 'Qui', 'Sex', 'Sáb'];
  readonly monthLabel = computed(() => new Intl.DateTimeFormat('pt-BR', { month: 'long', year: 'numeric' }).format(this.month()).replace(/^./, letter => letter.toLocaleUpperCase('pt-BR')));
  readonly calendarDays = computed(() => {
    const month = this.month();
    const year = month.getFullYear();
    const monthIndex = month.getMonth();
    const daysInMonth = new Date(year, monthIndex + 1, 0).getDate();
    const activities = this.data.activities();
    const today = new Date().toISOString().slice(0, 10);
    return [
      ...Array.from({ length: month.getDay() }, () => null),
      ...Array.from({ length: daysInMonth }, (_, index) => {
        const date = new Date(year, monthIndex, index + 1);
        const key = dateKey(date);
        const dayActivities = activities.filter(activity => activity.completedAt.slice(0, 10) === key);
        const hasWorkout = dayActivities.some(activity => activity.type !== 'Cardio');
        const hasCardio = dayActivities.some(activity => activity.type === 'Cardio');
        return { day: index + 1, key, today: key === today, hasWorkout, hasCardio, label: new Intl.DateTimeFormat('pt-BR', { dateStyle: 'full' }).format(date) };
      }),
    ];
  });
  readonly selectedActivities = computed(() => this.data.activities().filter(activity => activity.completedAt.slice(0, 10) === this.selectedDate()));

  constructor() { this.data.loadMonth(this.month()); }

  toggleGroupSelection(): void {
    this.groupSelection.reset();
    this.groupSelectionOpen.update(open => !open);
  }

  cancelGroupSelection(): void {
    this.groupSelectionOpen.set(false);
    this.groupSelection.reset();
  }

  selectDay(key: string): void {
    this.selectedDate.set(key);
    this.pendingDeletion.set(null);
  }

  confirmDeletion(activity: HomeActivity): void {
    this.data.deleteActivity(activity, () => {
      this.pendingDeletion.set(null);
      if (activity.type !== 'Cardio') this.finishedWorkout.set(null);
    });
  }

  confirmRestart(): void {
    this.data.restartCycle(() => this.restartConfirmation.set(false));
  }

  applyGroupSelection(): void {
    const groupId = this.groupSelection.value;
    if (groupId === null || this.data.busy() || this.data.loading() || this.data.groupsLoading() || this.data.groupsError()) {
      this.groupSelection.markAsTouched();
      return;
    }
    this.data.selectGroup(groupId, () => {
      this.cancelGroupSelection();
      this.restartConfirmation.set(false);
    });
  }

  changeMonth(offset: number): void {
    const month = this.month();
    this.month.set(new Date(month.getFullYear(), month.getMonth() + offset, 1));
    this.data.loadMonth(this.month());
    this.selectedDate.set(null);
    this.pendingDeletion.set(null);
  }
}