import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AuthService } from '../../core/auth/auth.service';
import { PartialSaveError } from '../../data-access/owned-api-collection';
import { ExerciciosDataService } from './exercicios-data.service';

describe('ExerciciosDataService', () => {
  let http: HttpTestingController;
  let data: ExerciciosDataService;
  const exercise = { id: 5, muscleGroupId: 1, muscleGroupName: 'Peito', name: 'Supino', description: null, isActive: true, imageReference: null };
  beforeEach(() => {
    const user = signal({ id: 'a', name: 'A', email: 'a@example.com' });
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), { provide: AuthService, useValue: { user } }] });
    http = TestBed.inject(HttpTestingController);
    data = TestBed.inject(ExerciciosDataService);
    TestBed.tick();
    http.expectOne('/api/muscle-groups?includeInactive=true').flush([
      { id: 1, name: 'Peito', description: null, isActive: false, imageReference: null },
      { id: 2, name: 'Costas', description: null, isActive: true, imageReference: null },
    ]);
    http.expectOne('/api/exercises?includeInactive=true').flush([exercise, { ...exercise, id: 6, isActive: false }]);
  });
  afterEach(() => http.verify());

  it('lista inclusive inativos e oferece apenas grupos ativos para novas associações', () => {
    expect(data.userExercises()).toHaveLength(2);
    expect(data.userExercises()[0].muscleGroupName).toBe('Peito');
    expect(data.availableMuscleGroups().map(group => group.id)).toEqual([2]);
    data.createExercise({ muscleGroupId: 2, name: 'Supino', description: '' }).subscribe();
    const request = http.expectOne('/api/exercises');
    expect(request.request.body).toEqual({ muscleGroupId: 2, name: 'Supino', description: '' });
    request.flush({ ...exercise, id: 7, muscleGroupId: 2, muscleGroupName: 'Costas' });
    expect(data.userExercises()).toHaveLength(3);
  });

  it('altera somente o status mesmo quando o grupo associado está inativo', () => {
    data.updateExercise(5, { muscleGroupId: 1, name: 'Supino', description: '', active: false }, true, false).subscribe();
    const status = http.expectOne('/api/exercises/5/active');
    expect(status.request.body).toEqual({ isActive: false });
    status.flush({ ...exercise, isActive: false });
    expect(data.userExercises()[0].active).toBe(false);
  });

  it('sinaliza salvamento parcial quando alteração de status falha', () => {
    let failure: unknown;
    data.updateExercise(5, { muscleGroupId: 2, name: 'Novo', description: '', active: false }, true, true)
      .subscribe({ error: error => failure = error });
    http.expectOne('/api/exercises/5').flush({ ...exercise, muscleGroupId: 2, muscleGroupName: 'Costas', name: 'Novo' });
    http.expectOne('/api/exercises/5/active').flush('Erro', { status: 500, statusText: 'Erro' });
    http.expectOne('/api/exercises?includeInactive=true').flush([{ ...exercise, muscleGroupId: 2, muscleGroupName: 'Costas', name: 'Novo' }]);
    expect(failure).toBeInstanceOf(PartialSaveError);
    expect(data.userExercises()[0]).toMatchObject({ name: 'Novo', active: true });
  });
});
