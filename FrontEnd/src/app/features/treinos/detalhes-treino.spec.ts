import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { vi } from 'vitest';
import { AuthService } from '../../core/auth/auth.service';
import { TEST_EXECUTION, TEST_GROUPS, TEST_WORKOUT } from '../../data-access/mocks/workout-api.fixtures';
import { WorkoutExecutionResponse, WorkoutResponse } from '../../data-access/models/workout-api.model';
import { DetalhesTreino } from './detalhes-treino';

describe('Detalhes de treino real', () => {
  afterEach(() => {
    TestBed.resetTestingModule();
    vi.restoreAllMocks();
    vi.useRealTimers();
  });

  async function loadWorkout(active: WorkoutExecutionResponse | null, workout: WorkoutResponse = {
    ...TEST_WORKOUT, name: 'Cadastro alterado', isActive: false, exercises: [],
  }, repeat = false) {
    TestBed.configureTestingModule({ providers: [
      provideRouter([{ path: 'treinos/:workoutId', component: DetalhesTreino }]),
      provideHttpClient(), provideHttpClientTesting(),
      { provide: AuthService, useValue: { user: signal({ id: 'a', name: 'A', email: 'a@example.com' }) } },
    ] });
    const http = TestBed.inject(HttpTestingController);
    const harness = await RouterTestingHarness.create();
    const page = await harness.navigateByUrl(`/treinos/7${repeat ? '?repeat=true' : ''}`, DetalhesTreino);
    http.expectOne('/api/workout-groups').flush(TEST_GROUPS);
    http.expectOne('/api/workouts?includeInactive=true').flush([]);
    http.expectOne('/api/workouts/7').flush(workout);
    http.expectOne('/api/workouts/7/active-execution').flush(active);
    harness.detectChanges();
    http.verify({ ignoreCancelled: true });
    return { harness, page, http };
  }

  it('preserva o planejamento da execução ativa mesmo com treino editado e inativo', async () => {
    const { harness, page, http } = await loadWorkout(TEST_EXECUTION);
    expect(page.loading()).toBe(false);
    expect(page.planned()[0].id).toBe(41);
    expect(page.planned()[0].exerciseName).toBe('Supino original');
    expect(harness.routeNativeElement?.textContent).toContain('Treino A original');
    expect(harness.routeNativeElement?.textContent).toContain('Continuar Treino');
    expect(harness.routeNativeElement?.textContent).not.toContain('Começar Treino');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    page.openExercise(11);
    expect(harness.routeNativeElement?.querySelector<HTMLButtonElement>('.planned-exercise')?.disabled).toBe(false);
    expect(harness.routeNativeElement?.textContent).toContain('Abrir exercício');
    expect(navigate).toHaveBeenCalledWith(['/execucao', 31, 41]);
    http.expectNone(request => request.method === 'POST');
  });

  it('mostra o início persistido e atualiza o tempo decorrido a cada segundo sem acumular atraso', async () => {
    vi.useFakeTimers({ toFake: ['Date', 'setInterval', 'clearInterval'] });
    vi.setSystemTime(new Date('2026-12-02T10:10:23Z'));
    const { harness, page } = await loadWorkout(TEST_EXECUTION);
    const timer = () => harness.routeNativeElement?.querySelector('[role="timer"]')?.textContent?.trim();
    const time = harness.routeNativeElement?.querySelector('time');
    expect(time?.getAttribute('datetime')).toBe(TEST_EXECUTION.startedAt);
    expect(time?.textContent).toBe(new Intl.DateTimeFormat('pt-BR', {
      hour: '2-digit', minute: '2-digit', hourCycle: 'h23',
    }).format(new Date(TEST_EXECUTION.startedAt)));
    expect(timer()).toBe('10:23');
    expect(harness.routeNativeElement?.textContent).not.toContain('o planejamento original é preservado');

    vi.advanceTimersByTime(1000);
    harness.detectChanges();
    expect(timer()).toBe('10:24');
    vi.advanceTimersByTime(1000);
    harness.detectChanges();
    expect(timer()).toBe('10:25');

    vi.setSystemTime(new Date('2026-12-02T11:00:00Z'));
    vi.advanceTimersByTime(1000);
    harness.detectChanges();
    expect(timer()).toBe('01:00:01');
    const stoppedAt = page.elapsedTime();
    harness.fixture.destroy();
    vi.advanceTimersByTime(2000);
    expect(page.elapsedTime()).toBe(stoppedAt);
  });

  it('não mostra o contador sem execução ativa', async () => {
    const { harness } = await loadWorkout(null);
    expect(harness.routeNativeElement?.querySelector('[role="timer"]')).toBeNull();
    expect(harness.routeNativeElement?.querySelector('time')).toBeNull();
    expect(harness.routeNativeElement?.querySelector('.workout-estimate')?.textContent).toContain('indisponível');
  });

  it('mostra o planejamento bloqueado antes do início, sem abrir nem iniciar pelo exercício', async () => {
    const { harness, page, http } = await loadWorkout(null, TEST_WORKOUT);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const exercise = harness.routeNativeElement!.querySelector<HTMLButtonElement>('.planned-exercise')!;
    expect(exercise.disabled).toBe(true);
    expect(exercise.textContent).toContain('Supino');
    expect(harness.routeNativeElement?.querySelector('.workout-estimate')?.textContent).toContain('~2 min');
    expect(harness.routeNativeElement?.textContent).not.toContain('Abrir exercício');
    expect(harness.routeNativeElement?.querySelector('[role="alertdialog"]')).toBeNull();
    expect(harness.routeNativeElement?.querySelector('.page-heading .primary-button')?.textContent).toContain('Começar Treino');
    exercise.click();
    page.openExercise(11);
    http.expectNone(request => request.method === 'POST');
    expect(navigate).not.toHaveBeenCalled();
    http.verify({ ignoreCancelled: true });
  });

  it('estima o planejamento original da execução, mesmo após alterar o cadastro', async () => {
    const active = { ...TEST_EXECUTION, exercises: [
      { ...TEST_EXECUTION.exercises[0], plannedSets: 4, plannedRepetitions: '12', plannedRestSeconds: 60 },
    ] };
    const { harness } = await loadWorkout(active, TEST_WORKOUT);
    expect(harness.routeNativeElement?.querySelector('.workout-estimate')?.textContent).toContain('~6 min');
  });

  it('informa indisponibilidade quando as repetições não permitem estimar', async () => {
    const workout = { ...TEST_WORKOUT, exercises: [{ ...TEST_WORKOUT.exercises[0], repetitions: 'até a falha' }] };
    const { harness } = await loadWorkout(null, workout);
    expect(harness.routeNativeElement?.querySelector('.workout-estimate')?.textContent).toContain('indisponível');
  });

  it('exibe imagem e descrição do cadastro antes de iniciar, com imagem padrão quando ausente', async () => {
    const workout = { ...TEST_WORKOUT, exercises: [
      { ...TEST_WORKOUT.exercises[0], imageReference: '/assets/img/treino/peito_supino_reto.png', exerciseDescription: 'Empurre a barra.' },
      { ...TEST_WORKOUT.exercises[0], id: 22, exerciseId: 12, exerciseName: 'Outro', order: 2 },
    ] };
    const { harness } = await loadWorkout(null, workout);
    const cards = harness.routeNativeElement!.querySelectorAll('.planned-card');
    expect(cards[0].querySelector('img')?.getAttribute('src')).toBe('/assets/img/treino/peito_supino_reto.png');
    expect(cards[0].querySelector('.exercise-description')?.textContent).toContain('Empurre a barra.');
    expect(cards[0].textContent).toContain('8-10 repetições');
    expect(cards[1].querySelector('img')?.getAttribute('src')).toBe('/assets/default-exercise.svg');
    expect(cards[1].querySelector('.exercise-description')).toBeNull();
  });

  it('exibe a descrição e a imagem preservadas na execução ativa', async () => {
    const active = { ...TEST_EXECUTION, exercises: [
      { ...TEST_EXECUTION.exercises[0], exerciseDescription: 'Descrição original', imageReference: '/assets/img/treino/peito_supino_reto.png' },
    ] };
    const workout = { ...TEST_WORKOUT, exercises: [
      { ...TEST_WORKOUT.exercises[0], exerciseDescription: 'Descrição alterada', imageReference: '/outra-imagem.png' },
    ] };
    const { harness } = await loadWorkout(active, workout);
    const card = harness.routeNativeElement!.querySelector('.planned-card')!;
    expect(card.querySelector('.exercise-description')?.textContent).toContain('Descrição original');
    expect(card.textContent).not.toContain('Descrição alterada');
    expect(card.querySelector('img')?.getAttribute('src')).toBe('/assets/img/treino/peito_supino_reto.png');
  });

  it('mostra o peso planejado e, durante a execução, usa o valor preservado', async () => {
    const active = { ...TEST_EXECUTION, exercises: [{ ...TEST_EXECUTION.exercises[0], plannedWeight: 0 }] };
    const workout = { ...TEST_WORKOUT, exercises: [{ ...TEST_WORKOUT.exercises[0], suggestedWeight: 75 }] };
    const { harness } = await loadWorkout(active, workout);
    expect(harness.routeNativeElement?.querySelector('.planned-card')?.textContent).toContain('Peso sugerido: 0 kg');
    expect(harness.routeNativeElement?.querySelector('.planned-card')?.textContent).not.toContain('75 kg');
  });

  it('mostra o peso do cadastro antes de iniciar', async () => {
    const workout = { ...TEST_WORKOUT, exercises: [{ ...TEST_WORKOUT.exercises[0], suggestedWeight: 50.5 }] };
    const { harness } = await loadWorkout(null, workout);
    expect(harness.routeNativeElement?.querySelector('.planned-card')?.textContent).toContain('Peso sugerido: 50.5 kg');
  });

  it('inicia somente por Começar Treino, impede envio duplicado e abre a execução criada', async () => {
    const { harness, page, http } = await loadWorkout(null, TEST_WORKOUT);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    harness.routeNativeElement!.querySelector<HTMLButtonElement>('.page-heading .primary-button')!.click();
    page.startOrContinue();
    harness.detectChanges();
    expect(page.busy()).toBe(true);
    expect(harness.routeNativeElement?.querySelector<HTMLButtonElement>('.page-heading .primary-button')?.disabled).toBe(true);
    expect(harness.routeNativeElement?.querySelector('.page-heading .primary-button')?.textContent).toContain('Iniciando...');
    expect(harness.routeNativeElement?.querySelector<HTMLButtonElement>('.planned-exercise')?.disabled).toBe(true);
    const request = http.expectOne('/api/workout-executions');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ workoutId: 7 });
    request.flush(TEST_EXECUTION);
    expect(navigate).toHaveBeenCalledWith(['/execucao', 31, 41]);
    expect(page.busy()).toBe(false);
    http.verify({ ignoreCancelled: true });
  });

  it('identifica o reinício de um treino concluído e cria uma nova execução', async () => {
    const { harness, page, http } = await loadWorkout(null, TEST_WORKOUT, true);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const button = harness.routeNativeElement!.querySelector<HTMLButtonElement>('.page-heading .primary-button')!;
    expect(button.textContent).toContain('Refazer Treino');
    expect(harness.routeNativeElement?.querySelector('.repeat-note')?.textContent).toContain('mantidos no histórico');

    button.click();
    const request = http.expectOne('/api/workout-executions');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ workoutId: TEST_WORKOUT.id });
    request.flush(TEST_EXECUTION);

    expect(navigate).toHaveBeenCalledWith(['/execucao', TEST_EXECUTION.id, TEST_EXECUTION.exercises[0].id]);
    expect(page.busy()).toBe(false);
    http.verify({ ignoreCancelled: true });
  });

  it('mostra erro e mantém os exercícios bloqueados quando o início falha', async () => {
    const { harness, page, http } = await loadWorkout(null, TEST_WORKOUT);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    page.startOrContinue();
    harness.detectChanges();
    http.expectOne('/api/workout-executions').flush({}, { status: 500, statusText: 'Erro' });
    harness.detectChanges();
    expect(page.busy()).toBe(false);
    expect(page.activeForWorkout()).toBeNull();
    expect(harness.routeNativeElement?.querySelector<HTMLButtonElement>('.planned-exercise')?.disabled).toBe(true);
    expect(harness.routeNativeElement?.querySelector<HTMLButtonElement>('.page-heading .primary-button')?.disabled).toBe(false);
    expect(harness.routeNativeElement?.querySelector('[role="alert"]')?.textContent).toContain('Não foi possível iniciar');
    expect(navigate).not.toHaveBeenCalled();
    http.verify({ ignoreCancelled: true });
  });

  it('consulta o histórico sem iniciar treino, mantendo a execução bloqueada', async () => {
    const { harness, page, http } = await loadWorkout(null, TEST_WORKOUT);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const toggle = harness.routeNativeElement!.querySelector<HTMLButtonElement>('.history-toggle')!;
    expect(toggle.disabled).toBe(false);
    toggle.click();
    harness.detectChanges();
    expect(harness.routeNativeElement?.textContent).toContain('Carregando histórico...');
    const request = http.expectOne('/api/exercises/11/history');
    expect(request.request.method).toBe('GET');
    request.flush([{ executionId: 30, number: 2, load: 80, repetitions: 10,
      recordedAt: '2026-12-01T10:00:00Z', observation: 'Aumentar carga' }]);
    harness.detectChanges();
    const history = harness.routeNativeElement?.querySelector('.history-panel');
    expect(history?.textContent).toContain('Série #2');
    expect(history?.textContent).toContain('80 kg × 10 repetições');
    expect(history?.textContent).toContain('Aumentar carga');
    expect(page.activeForWorkout()).toBeNull();
    expect(harness.routeNativeElement?.querySelector<HTMLButtonElement>('.planned-exercise')?.disabled).toBe(true);
    expect(harness.routeNativeElement?.querySelector('[role="timer"]')).toBeNull();
    toggle.click();
    harness.detectChanges();
    expect(harness.routeNativeElement?.querySelector('.history-panel')).toBeNull();
    expect(page.history()).toEqual([]);
    expect(navigate).not.toHaveBeenCalled();
    http.expectNone(request => request.method !== 'GET');
    http.verify({ ignoreCancelled: true });
  });

  it('cancela consultas ao trocar exercício e permite repetir falha sem confundir com histórico vazio', async () => {
    const workout = { ...TEST_WORKOUT, exercises: [
      ...TEST_WORKOUT.exercises, { ...TEST_WORKOUT.exercises[0], id: 22, exerciseId: 12, exerciseName: 'Remada', order: 2 },
    ] };
    const { harness, page, http } = await loadWorkout(null, workout);
    page.toggleHistory(11);
    harness.detectChanges();
    const previous = http.expectOne('/api/exercises/11/history');
    page.toggleHistory(12);
    harness.detectChanges();
    expect(previous.cancelled).toBe(true);
    http.expectOne('/api/exercises/12/history').flush({}, { status: 500, statusText: 'Erro' });
    harness.detectChanges();
    expect(harness.routeNativeElement?.querySelector('.history-panel [role="alert"]')?.textContent).toContain('Não foi possível carregar');
    expect(harness.routeNativeElement?.textContent).not.toContain('Ainda não há registros anteriores');
    harness.routeNativeElement!.querySelector<HTMLButtonElement>('.retry-button')!.click();
    harness.detectChanges();
    http.expectOne('/api/exercises/12/history').flush([]);
    harness.detectChanges();
    expect(harness.routeNativeElement?.querySelector('.empty-history')?.textContent).toContain('Ainda não há registros anteriores');
    expect(harness.routeNativeElement?.querySelector('.history-panel [role="alert"]')).toBeNull();
    page.toggleHistory(11);
    harness.detectChanges();
    const closing = http.expectOne('/api/exercises/11/history');
    page.toggleHistory(11);
    harness.detectChanges();
    expect(closing.cancelled).toBe(true);
    http.expectNone(request => request.method !== 'GET');
    http.verify({ ignoreCancelled: true });
  });
});
