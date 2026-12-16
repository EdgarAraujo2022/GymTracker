import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AuthService } from '../../core/auth/auth.service';
import { TEST_EXECUTION } from '../../data-access/mocks/workout-api.fixtures';
import { WorkoutExecutionService } from './workout-execution.service';

describe('WorkoutExecutionService com API', () => {
  const user = signal<{ id: string; name: string; email: string } | null>(null);
  let data: WorkoutExecutionService;
  let http: HttpTestingController;
  beforeEach(() => {
    user.set({ id: 'a', name: 'A', email: 'a@example.com' });
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), { provide: AuthService, useValue: { user } }] });
    data = TestBed.inject(WorkoutExecutionService);
    http = TestBed.inject(HttpTestingController);
    TestBed.tick();
  });
  afterEach(() => http.verify({ ignoreCancelled: true }));

  it('inicia com IDs reais e envia as séries para o ID do exercício do snapshot', () => {
    data.start(7).subscribe(run => expect(run.id).toBe(31));
    const start = http.expectOne('/api/workout-executions');
    expect(start.request.body).toEqual({ workoutId: 7 });
    start.flush(TEST_EXECUTION);
    data.recordSet(31, 41, 3, 82.5, 10, 'Extra').subscribe(run => expect(run.workoutName).toBe('Treino A original'));
    const write = http.expectOne('/api/workout-executions/31/exercises/41/sets/3');
    expect(write.request.method).toBe('PUT');
    expect(write.request.body).toEqual({ load: 82.5, repetitions: 10, observation: 'Extra' });
    write.flush(TEST_EXECUTION);
    data.removeSet(31, 41, 3).subscribe();
    const removal = http.expectOne('/api/workout-executions/31/exercises/41/sets/3');
    expect(removal.request.method).toBe('DELETE');
    removal.flush(TEST_EXECUTION);
    data.finish(31).subscribe();
    const finish = http.expectOne('/api/workout-executions/31/finish');
    expect(finish.request.method).toBe('POST');
    finish.flush({ ...TEST_EXECUTION, status: 'Completed', finishedAt: '2026-12-02T11:00:00Z' });
  });

  it('consulta execução e histórico no backend mesmo após recriação do serviço', () => {
    data.active(7).subscribe(run => expect(run).toBeNull());
    http.expectOne('/api/workouts/7/active-execution').flush(null, { status: 204, statusText: 'No Content' });
    data.get(31).subscribe(run => expect(run).toEqual(TEST_EXECUTION));
    http.expectOne('/api/workout-executions/31').flush(TEST_EXECUTION);
    data.history(11).subscribe(history => expect(history).toEqual([]));
    http.expectOne('/api/exercises/11/history').flush([]);
  });

  it('cancela consultas pendentes quando o usuário muda', () => {
    let received = false;
    data.get(31).subscribe(() => received = true);
    const request = http.expectOne('/api/workout-executions/31');
    user.set({ id: 'b', name: 'B', email: 'b@example.com' });
    TestBed.tick();
    expect(request.cancelled).toBe(true);
    expect(received).toBe(false);
  });
});
