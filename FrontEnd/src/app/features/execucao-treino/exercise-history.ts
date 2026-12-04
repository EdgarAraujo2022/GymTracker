import { DatePipe } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { ExerciseHistoryResponse } from '../../data-access/models/workout-api.model';

@Component({
  selector: 'app-exercise-history',
  imports: [DatePipe],
  templateUrl: './exercise-history.html',
  styleUrl: './exercise-history.scss',
})
export class ExerciseHistory {
  readonly entries = input<readonly ExerciseHistoryResponse[]>([]);
  readonly loading = input(false);
  readonly error = input('');
  readonly retry = output<void>();
}
