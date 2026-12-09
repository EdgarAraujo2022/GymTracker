import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { AuthService } from '../../core/auth/auth.service';
import { TEST_EXERCISES, TEST_GROUPS, TEST_WORKOUT } from '../../data-access/mocks/workout-api.fixtures';
import { Treinos } from './treinos';

describe('Montagem de treinos com API', () => {
  let page: Treinos;
  let harness: RouterTestingHarness;
  let http: HttpTestingController;
  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: [
      provideRouter([{ path: 'grupos-treino/:groupId/treinos', component: Treinos }]),
      provideHttpClient(), provideHttpClientTesting(),
      { provide: AuthService, useValue: { user: signal({ id: 'a', name: 'A', email: 'a@example.com' }) } },
    ] });
    http = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create();
    page = await harness.navigateByUrl('/grupos-treino/1/treinos', Treinos);
    http.expectOne('/api/workout-groups').flush(TEST_GROUPS);
    http.expectOne('/api/workouts?includeInactive=true').flush([TEST_WORKOUT]);
    http.expectOne('/api/exercises?includeInactive=true').flush(TEST_EXERCISES);
    http.expectOne('/api/muscle-groups?includeInactive=true').flush([{ id: 1, name: 'Peito', isActive: true }]);
    harness.detectChanges();
  });
  afterEach(() => http.verify({ ignoreCancelled: true }));

  it('exige o primeiro exercício e só confirma o cadastro após a API salvar', () => {
    page.newWorkout();
    page.saveWorkout();
    expect(page.feedback()?.type).toBe('error');
    http.expectNone(request => request.method === 'POST');
    page.metadata.setValue({ name: 'Treino novo', description: '', order: 2 });
    page.prescription.setValue({ exerciseId: 11, order: 1, sets: 3, repetitions: '10-12', restSeconds: 0, suggestedWeight: 50.5, observation: '' });
    page.saveWorkout();
    expect(page.busy()).toBe(true);
    const request = http.expectOne('/api/workouts');
    expect(request.request.body).toMatchObject({ workoutGroupId: 1, name: 'Treino novo',
      exercises: [{ exerciseId: 11, order: 1, sets: 3, repetitions: '10-12', restSeconds: 0, suggestedWeight: 50.5 }] });
    request.flush({ ...TEST_WORKOUT, id: 8, name: 'Treino novo' });
    expect(page.formVisible()).toBe(false);
    expect(page.compositionId()).toBe(8);
    expect(page.feedback()?.type).toBe('success');
  });

  it('edita no contexto do card e informa conflito sem perder o formulário', () => {
    page.edit(TEST_WORKOUT);
    harness.detectChanges();
    expect(harness.routeNativeElement?.querySelector('.group-entry .inline-edit')).toBeTruthy();
    page.metadata.controls.name.setValue('Revisado');
    page.saveWorkout();
    const request = http.expectOne('/api/workouts/7');
    expect(request.request.body).not.toHaveProperty('workoutGroupId');
    request.flush({ title: 'Não foi possível editar.' }, { status: 409, statusText: 'Conflict' });
    http.expectOne('/api/workouts?includeInactive=true').flush([TEST_WORKOUT]);
    expect(page.formVisible()).toBe(true);
    expect(page.metadata.controls.name.value).toBe('Revisado');
    expect(page.feedback()?.type).toBe('error');
    page.toggleActive(TEST_WORKOUT);
    const status = http.expectOne('/api/workouts/7/active');
    expect(status.request.body).toEqual({ isActive: false });
    status.flush({ ...TEST_WORKOUT, isActive: false });
    expect(page.workouts()[0].isActive).toBe(false);
  });

  it('configura e remove a associação sem enviar exclusão ao catálogo', () => {
    page.compose(TEST_WORKOUT);
    page.editExercise(TEST_WORKOUT.exercises[0]);
    page.prescription.controls.sets.setValue(4);
    page.saveExercise();
    const request = http.expectOne('/api/workouts/7/exercises/21');
    expect(request.request.body).toMatchObject({ sets: 4, restSeconds: 60 });
    request.flush({ ...TEST_WORKOUT, exercises: [{ ...TEST_WORKOUT.exercises[0], sets: 4 }] });
    page.removeExercise(21);
    const removal = http.expectOne('/api/workouts/7/exercises/21');
    expect(removal.request.method).toBe('DELETE');
    removal.flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne('/api/workouts/7').flush({ ...TEST_WORKOUT, exercises: [] });
    expect(page.composition()?.exercises).toEqual([]);
    http.expectNone(request => request.method === 'DELETE' && request.url.startsWith('/api/exercises/'));
  });

  it('edita, limpa e valida o peso sugerido sem torná-lo obrigatório', () => {
    const workout = { ...TEST_WORKOUT, exercises: [{ ...TEST_WORKOUT.exercises[0], suggestedWeight: 50.5 }] };
    page.data.reload();
    http.expectOne('/api/workouts?includeInactive=true').flush([workout]);
    page.compose(workout);
    harness.detectChanges();
    expect(harness.routeNativeElement?.querySelector('.composition-item')?.textContent).toContain('Peso sugerido: 50.5 kg');
    page.editExercise(workout.exercises[0]);
    expect(page.prescription.controls.suggestedWeight.value).toBe(50.5);
    page.prescription.controls.suggestedWeight.setValue(-1);
    page.saveExercise();
    http.expectNone(request => request.method === 'PUT');
    page.prescription.controls.suggestedWeight.setValue(1.234);
    page.saveExercise();
    http.expectNone(request => request.method === 'PUT');
    page.prescription.controls.suggestedWeight.setValue(null);
    page.saveExercise();
    const request = http.expectOne('/api/workouts/7/exercises/21');
    expect(request.request.body.suggestedWeight).toBeNull();
    request.flush({ ...workout, exercises: [{ ...workout.exercises[0], suggestedWeight: null }] });
    expect(page.prescription.controls.suggestedWeight.value).toBeNull();
  });

  it('mostra imagem e descrição do exercício ao lado da prescrição, usando imagem padrão quando ausente', () => {
    page.data.reload();
    const workout = { ...TEST_WORKOUT, exercises: [
      { ...TEST_WORKOUT.exercises[0], imageReference: '/assets/img/treino/peito_supino_reto.png', exerciseDescription: 'Empurre a barra.', observation: 'Controle a descida.' },
      { ...TEST_WORKOUT.exercises[0], id: 22, exerciseId: 12, exerciseName: 'Outro', order: 2 },
    ] };
    http.expectOne('/api/workouts?includeInactive=true').flush([workout]);
    page.compose(page.workouts()[0]);
    harness.detectChanges();

    const cards = harness.routeNativeElement!.querySelectorAll('.composition-item');
    expect(cards[0].querySelector('img')?.getAttribute('src')).toBe('/assets/img/treino/peito_supino_reto.png');
    expect(cards[0].querySelector('img')?.getAttribute('alt')).toBe('Imagem de Supino');
    expect(cards[0].textContent).toContain('Empurre a barra.');
    expect(cards[0].textContent).toContain('2 séries · 8-10 repetições · 60 s descanso');
    expect(cards[0].textContent).toContain('Controle a descida.');
    expect(cards[1].querySelector('img')?.getAttribute('src')).toBe('/assets/default-exercise.svg');
  });

  it('recolhe e reabre a inclusão sem perder dados e abre a configuração existente', () => {
    page.compose(TEST_WORKOUT);
    harness.detectChanges();
    const root = harness.routeNativeElement!;
    const toggle: HTMLButtonElement = root.querySelector('.prescription-toggle')!;
    const form: HTMLFormElement = root.querySelector('#composition-prescription')!;
    expect(form.hidden).toBe(true);
    expect(toggle.getAttribute('aria-expanded')).toBe('false');
    expect(root.querySelector('.close-composition')).toBeTruthy();

    toggle.click();
    page.prescription.controls.repetitions.setValue('10');
    harness.detectChanges();
    expect(form.hidden).toBe(false);
    toggle.click();
    harness.detectChanges();
    expect(form.hidden).toBe(true);
    toggle.click();
    harness.detectChanges();
    expect(page.prescription.controls.repetitions.value).toBe('10');

    toggle.click();
    root.querySelector<HTMLButtonElement>('.composition-item .card-actions button')!.click();
    harness.detectChanges();
    expect(form.hidden).toBe(false);
    expect(root.querySelector('.prescription-heading h4')?.textContent).toContain('Configurar exercício');
    expect(page.prescription.controls.repetitions.value).toBe('8-10');
  });

  it('filtra exercícios ativos por grupo sem enviar o filtro à API', () => {
    page.catalog.reload();
    http.expectOne('/api/exercises?includeInactive=true').flush([
      ...TEST_EXERCISES,
      { ...TEST_EXERCISES[0], id: 12, muscleGroupId: 2, name: 'Remada' },
      { ...TEST_EXERCISES[0], id: 13, muscleGroupId: 3, name: 'Puxada' },
      { ...TEST_EXERCISES[0], id: 14, muscleGroupId: 2, name: 'Inativo', isActive: false },
    ]);
    http.expectOne('/api/muscle-groups?includeInactive=true').flush([
      { id: 1, name: 'Peito', isActive: true, isDefault: true },
      { id: 2, name: 'Costas', isActive: true, isDefault: true },
      { id: 3, name: 'Costas', isActive: false, isDefault: false },
    ]);
    page.compose(TEST_WORKOUT);
    harness.detectChanges();
    const root = harness.routeNativeElement!;
    root.querySelector<HTMLButtonElement>('.prescription-toggle')!.click();
    harness.detectChanges();
    const groupSelect = root.querySelector<HTMLSelectElement>('[formcontrolname="exerciseId"]')!;
    const groupFilter = root.querySelector<HTMLSelectElement>('.prescription-fields select:not([formcontrolname])')!;
    const groupLabels = [...groupFilter.options].map(option => option.textContent?.trim());
    expect(groupLabels).toContain('Costas');
    expect(groupLabels).toContain('Costas (pessoal) (inativo)');
    expect(groupLabels).not.toContain('Costas (padrão)');
    expect(groupSelect.textContent).not.toContain('Inativo');

    page.prescription.controls.exerciseId.setValue(11);
    groupFilter.selectedIndex = 2;
    groupFilter.dispatchEvent(new Event('change'));
    harness.detectChanges();
    expect(page.prescription.controls.exerciseId.value).toBe(0);
    expect(groupSelect.textContent).toContain('Remada');
    expect(groupSelect.textContent).not.toContain('Supino');
    expect(groupSelect.textContent).not.toContain('Puxada');
    page.prescription.patchValue({ exerciseId: 12, repetitions: '10' });
    page.saveExercise();
    const request = http.expectOne('/api/workouts/7/exercises');
    expect(request.request.body).toMatchObject({ exerciseId: 12, repetitions: '10' });
    expect(request.request.body).not.toHaveProperty('muscleGroupId');
    request.flush(TEST_WORKOUT);
    harness.detectChanges();
    expect(root.querySelector<HTMLFormElement>('#composition-prescription')!.hidden).toBe(true);

    page.newWorkout();
    harness.detectChanges();
    expect(root.querySelector('.prescription-fields')?.textContent).toContain('Grupo muscular');
    expect(page.muscleGroupFilter.value).toBe(0);
  });

  it('estima o tempo com média das faixas, descansos entre séries e troca entre exercícios', () => {
    page.data.reload();
    const workout = { ...TEST_WORKOUT, exercises: [
      { ...TEST_WORKOUT.exercises[0], sets: 4, repetitions: '12', restSeconds: 60 },
      { ...TEST_WORKOUT.exercises[0], id: 22, sets: 2, repetitions: '10-12', restSeconds: 60 },
    ] };
    http.expectOne('/api/workouts?includeInactive=true').flush([workout]);
    harness.detectChanges();
    const card = harness.routeNativeElement!.querySelector('.group-card')!;
    expect(card.textContent).toContain('2 exercícios');
    expect(card.querySelector('.workout-estimate')?.textContent).toContain('~9 min');

    page.compose(page.workouts()[0]);
    page.editExercise(workout.exercises[0]);
    page.prescription.controls.sets.setValue(1);
    page.saveExercise();
    http.expectOne('/api/workouts/7/exercises/21').flush({
      ...workout, exercises: [{ ...workout.exercises[0], sets: 1 }, workout.exercises[1]],
    });
    harness.detectChanges();
    expect(card.querySelector('.workout-estimate')?.textContent).toContain('~4 min');
  });

  it('não estima treinos vazios ou com repetições que não possam ser interpretadas', () => {
    page.data.reload();
    http.expectOne('/api/workouts?includeInactive=true').flush([
      { ...TEST_WORKOUT, exercises: [] },
      { ...TEST_WORKOUT, id: 8, order: 2, exercises: [{ ...TEST_WORKOUT.exercises[0], repetitions: 'até a falha' }] },
      { ...TEST_WORKOUT, id: 9, order: 3, exercises: [{ ...TEST_WORKOUT.exercises[0], repetitions: '12-10' }] },
      { ...TEST_WORKOUT, id: 10, order: 4, exercises: [{ ...TEST_WORKOUT.exercises[0], repetitions: '99999999999999999999' }] },
    ]);
    harness.detectChanges();
    const estimates = [...harness.routeNativeElement!.querySelectorAll('.workout-estimate')];
    expect(estimates).toHaveLength(4);
    expect(estimates.every(estimate => estimate.textContent?.includes('indisponível'))).toBe(true);
  });
});
