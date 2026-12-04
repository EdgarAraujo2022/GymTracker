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
    page.prescription.setValue({ exerciseId: 11, order: 1, sets: 3, repetitions: '10-12', restSeconds: 0, observation: '' });
    page.saveWorkout();
    expect(page.busy()).toBe(true);
    const request = http.expectOne('/api/workouts');
    expect(request.request.body).toMatchObject({ workoutGroupId: 1, name: 'Treino novo',
      exercises: [{ exerciseId: 11, order: 1, sets: 3, repetitions: '10-12', restSeconds: 0 }] });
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
});
