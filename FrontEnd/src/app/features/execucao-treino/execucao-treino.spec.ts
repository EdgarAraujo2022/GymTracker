import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { AuthService } from '../../core/auth/auth.service';
import { TEST_EXECUTION } from '../../data-access/mocks/workout-api.fixtures';
import { ExecucaoTreino } from './execucao-treino';

describe('Execução persistida', () => {
  let page: ExecucaoTreino;
  let harness: RouterTestingHarness;
  let http: HttpTestingController;
  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: [
      provideRouter([{ path: 'execucao/:executionId/:planId', component: ExecucaoTreino }]),
      provideHttpClient(), provideHttpClientTesting(),
      { provide: AuthService, useValue: { user: signal({ id: 'a', name: 'A', email: 'a@example.com' }) } },
    ] });
    http = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create();
    page = await harness.navigateByUrl('/execucao/31/41', ExecucaoTreino);
    http.expectOne('/api/workout-executions/31').flush(TEST_EXECUTION);
    harness.detectChanges();
    http.expectOne('/api/exercises/11/history').flush([]);
    harness.detectChanges();
  });
  afterEach(() => http.verify({ ignoreCancelled: true }));

  it('restaura snapshot pelo URL e confirma séries e descanso apenas após resposta do servidor', () => {
    expect(harness.routeNativeElement?.textContent).toContain('Supino original');
    expect(page.displayedSets()).toHaveLength(2);
    page.beginSet(TEST_EXECUTION.exercises[0], 1);
    page.form.setValue({ weightKg: '82.5', repetitions: '10', observation: 'Registrado' });
    page.recordSet();
    expect(page.execution()?.exercises[0].sets).toEqual([]);
    const recordedAt = new Date().toISOString();
    http.expectOne('/api/workout-executions/31/exercises/41/sets/1').flush({
      ...TEST_EXECUTION, exercises: [{ ...TEST_EXECUTION.exercises[0],
        sets: [{ number: 1, load: 82.5, repetitions: 10, recordedAt, observation: 'Registrado' }] }],
    });
    harness.detectChanges();
    http.match('/api/exercises/11/history').forEach(request => request.flush([]));
    expect(page.execution()?.exercises[0].plannedSets).toBe(2);
    expect(page.restRemaining()).toBeGreaterThan(0);
    expect(page.restRemaining()).toBeLessThanOrEqual(60);
    page.addExtraSet(page.execution()!.exercises[0]);
    expect(page.displayedSets()).toHaveLength(3);
    expect(page.activeSet()?.number).toBe(3);
    http.expectNone(request => request.method === 'PUT');
  });

  it('mantém campos e resultados quando a gravação falha e rejeita valores negativos', () => {
    page.beginSet(TEST_EXECUTION.exercises[0], 1);
    page.form.setValue({ weightKg: '-1', repetitions: '0', observation: '' });
    page.recordSet();
    http.expectNone(request => request.method === 'PUT');
    page.form.setValue({ weightKg: '40', repetitions: '8', observation: 'Manter' });
    page.recordSet();
    http.expectOne('/api/workout-executions/31/exercises/41/sets/1').flush({}, { status: 500, statusText: 'Erro' });
    expect(page.form.controls.observation.value).toBe('Manter');
    expect(page.activeSet()).not.toBeNull();
    expect(page.execution()?.exercises[0].sets).toEqual([]);
    expect(page.feedback()).toContain('Não foi possível salvar');
  });

  it('mostra a sugestão preservada sem preencher a carga de uma nova série', () => {
    page.reload();
    harness.detectChanges();
    const execution = { ...TEST_EXECUTION, exercises: [{ ...TEST_EXECUTION.exercises[0], plannedWeight: 50.5 }] };
    http.expectOne('/api/workout-executions/31').flush(execution);
    harness.detectChanges();
    http.match('/api/exercises/11/history').forEach(request => request.flush([]));
    harness.detectChanges();
    expect(harness.routeNativeElement?.querySelector('.plan-summary')?.textContent).toContain('Peso sugerido: 50.5 kg');
    page.beginSet(execution.exercises[0], 1);
    harness.detectChanges();
    expect(page.form.controls.weightKg.value).toBe('');
    expect(harness.routeNativeElement?.querySelector<HTMLInputElement>('[formcontrolname="weightKg"]')?.value).toBe('');
    page.form.setValue({ weightKg: '45', repetitions: '10', observation: '' });
    page.recordSet();
    const request = http.expectOne('/api/workout-executions/31/exercises/41/sets/1');
    expect(request.request.body.load).toBe(45);
    request.flush(execution);
    expect(page.execution()?.exercises[0].plannedWeight).toBe(50.5);
  });

  it('apresenta execução concluída somente para consulta', () => {
    page.reload();
    harness.detectChanges();
    http.expectOne('/api/workout-executions/31').flush({
      ...TEST_EXECUTION, status: 'Completed', finishedAt: '2026-12-02T11:00:00Z',
    });
    harness.detectChanges();
    http.match('/api/exercises/11/history').forEach(request => request.flush([]));
    harness.detectChanges();
    expect(harness.routeNativeElement?.textContent).toContain('somente para consulta');
    expect(harness.routeNativeElement?.querySelector('.record-button')).toBeNull();
    expect(harness.routeNativeElement?.querySelector('.finish-button')).toBeNull();
    page.beginSet(TEST_EXECUTION.exercises[0], 1);
    expect(page.activeSet()).toBeNull();
  });
});
