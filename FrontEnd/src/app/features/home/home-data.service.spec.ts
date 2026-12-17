import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AuthService } from '../../core/auth/auth.service';
import { TEST_GROUPS, TEST_HOME } from '../../data-access/mocks/workout-api.fixtures';
import { HomeDataService } from './home-data.service';

describe('HomeDataService com API', () => {
  const user = signal<{ id: string; name: string; email: string } | null>(null);
  let http: HttpTestingController;
  let data: HomeDataService;
  beforeEach(() => {
    user.set({ id: 'a', name: 'A', email: 'a@example.com' });
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), { provide: AuthService, useValue: { user } }] });
    http = TestBed.inject(HttpTestingController);
    data = TestBed.inject(HomeDataService);
    TestBed.tick();
    http.expectOne('/api/workout-groups').flush(TEST_GROUPS);
    http.expectOne(request => request.url.startsWith('/api/home?')).flush(TEST_HOME);
  });
  afterEach(() => http.verify({ ignoreCancelled: true }));

  it('usa sequência, retomada e calendário retornados pelo servidor, sem completar dados fictícios', () => {
    expect(data.visibleWorkouts()).toEqual(TEST_HOME.workoutSequence);
    expect(data.activities()).toEqual(TEST_HOME.calendar);
    expect(data.currentGroup()?.workoutCount).toBe(6);
    expect(data.canRestart()).toBe(false);
    data.loadMonth(new Date(2027, 0, 1));
    TestBed.tick();
    expect(data.activities()).toEqual([]);
    http.expectOne('/api/home?month=1&year=2027').flush({ ...TEST_HOME, calendar: [] });
    expect(data.activities()).toEqual([]);
  });

  it('seleciona o grupo real e só reinicia o ciclo após confirmação da API', () => {
    data.selectGroup(1);
    const selection = http.expectOne('/api/workout-groups/1/current');
    expect(selection.request.method).toBe('PUT');
    selection.flush(TEST_GROUPS[0]);
    TestBed.tick();
    http.match('/api/workout-groups').forEach(request => request.flush(TEST_GROUPS));
    http.expectOne(request => request.url.startsWith('/api/home?')).flush({ ...TEST_HOME, canResetCycle: true });
    data.restartCycle();
    http.expectOne('/api/home/workout-groups/1/cycle/reset').flush({});
    TestBed.tick();
    http.expectOne(request => request.url.startsWith('/api/home?')).flush({
      ...TEST_HOME, workoutSequence: [], canResetCycle: false,
    });
    expect(data.visibleWorkouts()).toEqual([]);
    expect(data.activities()).toEqual(TEST_HOME.calendar);
  });

  it('exclui treino e cardio pelos endpoints próprios e recarrega a Home', () => {
    const reloaded = vi.fn();
    data.deleteActivity(TEST_HOME.calendar[0], reloaded);
    const workout = http.expectOne('/api/workout-executions/30');
    expect(workout.request.method).toBe('DELETE');
    expect(data.activities()).toEqual(TEST_HOME.calendar);
    workout.flush(null);
    expect(reloaded).toHaveBeenCalled();
    TestBed.tick();
    http.expectOne(request => request.url.startsWith('/api/home?')).flush({ ...TEST_HOME, calendar: [] });
    expect(data.activities()).toEqual([]);

    data.deleteActivity({ ...TEST_HOME.calendar[0], type: 'Cardio' });
    http.expectOne('/api/cardio/history/30').flush({ title: 'Não encontrado.' }, { status: 404, statusText: 'Erro' });
    expect(data.error()).toBe('Não encontrado.');
  });

  it('limpa dados ao trocar a conta e não apresenta falha de consulta como lista vazia bem-sucedida', () => {
    user.set({ id: 'b', name: 'B', email: 'b@example.com' });
    expect(data.currentGroup()).toBeNull();
    expect(data.activities()).toEqual([]);
    TestBed.tick();
    http.expectOne('/api/workout-groups').flush([]);
    http.expectOne(request => request.url.startsWith('/api/home?')).flush({}, { status: 500, statusText: 'Erro' });
    expect(data.error()).toContain('Não foi possível');
    expect(data.loading()).toBe(false);
  });
});
