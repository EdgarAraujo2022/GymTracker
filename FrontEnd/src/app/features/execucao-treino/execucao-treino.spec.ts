import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { AuthService } from '../../core/auth/auth.service';
import { TEST_EXECUTION } from '../../data-access/mocks/workout-api.fixtures';
import { ExecucaoTreino } from './execucao-treino';
import { RestSoundService } from './rest-sound.service';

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
    expect(harness.routeNativeElement?.querySelector('.performance.target')?.textContent).toContain('No alvo');
    expect(page.restRemaining()).toBeLessThanOrEqual(60);
    page.addExtraSet(page.execution()!.exercises[0]);
    expect(page.displayedSets()).toHaveLength(3);
    expect(page.activeSet()?.number).toBe(3);
    http.expectNone(request => request.method === 'PUT');
  });

  it('toca sons distintos no início, nos últimos cinco segundos e no fim do descanso', () => {
    const play = vi.spyOn(TestBed.inject(RestSoundService), 'play');
    const start = Date.now();
    const clock = vi.spyOn(Date, 'now').mockReturnValue(start);
    const tickAt = (seconds: number) => { clock.mockReturnValue(start + seconds * 1000); page['tick'](); };
    try {
      page.beginSet(TEST_EXECUTION.exercises[0], 1);
      page.form.setValue({ weightKg: '80', repetitions: '10', observation: '' });
      page.recordSet();
      expect(play).not.toHaveBeenCalled();
      http.expectOne('/api/workout-executions/31/exercises/41/sets/1').flush({
        ...TEST_EXECUTION, exercises: [{ ...TEST_EXECUTION.exercises[0], plannedRestSeconds: 60,
          sets: [{ number: 1, load: 80, repetitions: 10, recordedAt: new Date(start).toISOString(), observation: null }] }],
      });
      expect(play.mock.calls).toEqual([['start']]);
      play.mockClear();
      tickAt(54);
      expect(play).not.toHaveBeenCalled();
      for (const seconds of [55, 55.25, 56, 57, 58, 59]) tickAt(seconds);
      expect(play.mock.calls).toEqual(Array(5).fill(['countdown']));
      play.mockClear();
      tickAt(60); tickAt(61);
      expect(play.mock.calls).toEqual([['end']]);
    } finally { clock.mockRestore(); }
    harness.detectChanges();
    http.match('/api/exercises/11/history').forEach(request => request.flush([]));
  });

  it('avança ao próximo exercício pendente somente ao completar as séries planejadas', async () => {
    const router = TestBed.inject(Router);
    const set = (number: number) => ({ number, load: 40, repetitions: 10, recordedAt: new Date().toISOString(), observation: null });
    const base = TEST_EXECUTION.exercises[0];
    const build = (first: number, second: number, third: number) => ({ ...TEST_EXECUTION, exercises:
      [[41, 2, first], [42, 1, second], [43, 3, third]].map(([id, plannedSets, done], index) => ({ ...base, id, plannedSets,
        order: index + 1, sets: Array.from({ length: done }, (_, i) => set(i + 1)) })) });
    const settle = async () => {
      await harness.fixture.whenStable();
      harness.detectChanges();
      http.match('/api/exercises/11/history').forEach(request => request.flush([]));
    };
    const record = async (exerciseId: number, number: number, response: ReturnType<typeof build>) => {
      page.beginSet(page.execution()!.exercises.find(item => item.id === exerciseId)!, number);
      page.form.setValue({ weightKg: '40', repetitions: '10', observation: '' });
      page.recordSet();
      http.expectOne(`/api/workout-executions/31/exercises/${exerciseId}/sets/${number}`).flush(response);
      await settle();
    };
    page.reload();
    harness.detectChanges();
    http.expectOne('/api/workout-executions/31').flush(build(0, 1, 0));
    await settle();

    await record(41, 1, build(1, 1, 0));
    expect(router.url).toBe('/execucao/31/41');
    await record(41, 2, build(2, 1, 0));
    expect(router.url).toBe('/execucao/31/43');
    expect(harness.routeNativeElement?.querySelectorAll('.done-check')).toHaveLength(2);
    expect(harness.routeNativeElement?.querySelector('.completed-badge')).toBeNull();

    await router.navigateByUrl('/execucao/31/41');
    await settle();
    expect(harness.routeNativeElement?.querySelector('.completed-badge')).not.toBeNull();
    await record(41, 1, build(2, 1, 0));
    expect(router.url).toBe('/execucao/31/41');

    await router.navigateByUrl('/execucao/31/43');
    await settle();
    await record(43, 3, build(2, 1, 3));
    expect(router.url).toBe('/execucao/31/43');
  });

  it('bloqueia o botão e mostra carregamento até a API responder', () => {
    const button = () => harness.routeNativeElement!.querySelector<HTMLButtonElement>('.set-form [type="submit"]')!;
    page.beginSet(TEST_EXECUTION.exercises[0], 1);
    page.form.setValue({ weightKg: '40', repetitions: '8', observation: '' });
    harness.detectChanges();
    button().click();
    harness.detectChanges();
    expect(button().disabled).toBe(true);
    expect(button().textContent).toContain('Salvando...');
    button().click();
    page.recordSet();
    http.expectOne('/api/workout-executions/31/exercises/41/sets/1').flush({}, { status: 500, statusText: 'Erro' });
    harness.detectChanges();
    expect(button().disabled).toBe(false);
    expect(button().textContent).toContain('Salvar série');
  });

  it('exclui a série somente após confirmação e resposta da API', () => {
    const play = vi.spyOn(TestBed.inject(RestSoundService), 'play');
    const url = '/api/workout-executions/31/exercises/41/sets/2';
    const at = (seconds: number) => new Date(Date.now() - seconds * 1000).toISOString();
    const sets = [1, 2].map(number => ({ number, load: 60, repetitions: 10, recordedAt: at(30 - number * 10), observation: null }));
    const build = (items: typeof sets) => ({ ...TEST_EXECUTION, exercises: [{ ...TEST_EXECUTION.exercises[0], sets: items }] });
    const buttons = (text: string) => [...harness.routeNativeElement!.querySelectorAll<HTMLButtonElement>('.series-row button')]
      .filter(button => button.textContent?.includes(text));
    const click = (button: HTMLButtonElement) => { button.click(); harness.detectChanges(); };
    page.reload();
    harness.detectChanges();
    http.expectOne('/api/workout-executions/31').flush(build(sets));
    harness.detectChanges();
    http.match('/api/exercises/11/history').forEach(request => request.flush([]));
    harness.detectChanges();

    click(buttons('Excluir série')[1]);
    http.expectNone(url);
    click(buttons('Cancelar')[0]);
    expect(page.removalCandidate()).toBeNull();

    click(buttons('Excluir série')[1]);
    click(buttons('Confirmar exclusão')[0]);
    expect(buttons('Excluindo...')[0].disabled).toBe(true);
    http.expectOne(url).flush({}, { status: 500, statusText: 'Erro' });
    harness.detectChanges();
    expect(page.feedback()).toContain('excluir a série');
    expect(harness.routeNativeElement?.querySelector('.removal-confirmation .field-error')?.textContent).toContain('excluir a série');
    expect(page.execution()?.exercises[0].sets).toHaveLength(2);

    click(buttons('Confirmar exclusão')[0]);
    const request = http.expectOne(url);
    expect(request.request.method).toBe('DELETE');
    request.flush(build([sets[0]]));
    harness.detectChanges();
    http.match('/api/exercises/11/history').forEach(item => item.flush([]));
    expect(page.completedSeries(page.currentExercise()!)).toBe(1);
    expect(buttons('Registrar série')).toHaveLength(1);
    expect(play).not.toHaveBeenCalledWith('start');
  });

  it('mostra o tempo decorrido desde o início e o atualiza a cada segundo', () => {
    const start = Date.parse(TEST_EXECUTION.startedAt);
    const clock = vi.spyOn(Date, 'now');
    const labelAt = (seconds: number) => {
      clock.mockReturnValue(start + seconds * 1000);
      page['tick']();
      harness.detectChanges();
      return harness.routeNativeElement?.querySelector('.elapsed-time')?.textContent;
    };
    try {
      expect(labelAt(59)).toBe('00:59');
      expect(labelAt(60)).toBe('01:00');
      expect(labelAt(4 * 3600 + 15 * 60 + 29)).toBe('04:15:29');
    } finally { clock.mockRestore(); }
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
    expect(harness.routeNativeElement?.textContent).toMatch(/Iniciado \d{2}\/12\/2026 às \d{2}:\d{2}/);
    expect(harness.routeNativeElement?.textContent).toMatch(/Treino concluído em \d{2}\/12\/2026 às \d{2}:\d{2}\./);
    expect(harness.routeNativeElement?.querySelector('.record-button')).toBeNull();
    expect(harness.routeNativeElement?.querySelector('.elapsed-time')).toBeNull();
    expect(harness.routeNativeElement?.querySelector('.finish-button')).toBeNull();
    page.beginSet(TEST_EXECUTION.exercises[0], 1);
    expect(page.activeSet()).toBeNull();
    expect(harness.routeNativeElement?.querySelector('app-estimativa-calorias')).toBeNull();
  });

  it('leva a estimativa de calorias para a Home ao finalizar e a mostra na consulta', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const sets = [{ number: 1, load: 40, repetitions: 10, recordedAt: '2026-12-02T10:05:00Z', observation: null }];
    page.finishWorkout();
    http.expectNone('/api/workout-executions/31/finish');
    page.finishWorkout();
    http.expectOne('/api/workout-executions/31/finish').flush({
      ...TEST_EXECUTION, status: 'Completed', finishedAt: '2026-12-02T11:00:00Z', estimatedCalories: 300,
      exercises: [{ ...TEST_EXECUTION.exercises[0], sets }],
    });
    harness.detectChanges();
    http.match('/api/exercises/11/history').forEach(request => request.flush([]));
    expect(navigate).toHaveBeenCalledWith(['/home'], { state: { finishedWorkout: {
      name: 'Treino A original', calories: 300, hasSets: true,
    } } });
    expect(harness.routeNativeElement?.querySelector('app-estimativa-calorias')?.textContent).toContain('300 kcal');
  });
});
