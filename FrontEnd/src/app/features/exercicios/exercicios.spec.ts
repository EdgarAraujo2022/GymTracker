import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AuthService } from '../../core/auth/auth.service';
import { Exercicios } from './exercicios';

describe('Exercicios', () => {
  let fixture: ComponentFixture<Exercicios>;
  let http: HttpTestingController;
  beforeEach(async () => {
    const user = signal({ id: 'a', name: 'A', email: 'a@example.com' });
    await TestBed.configureTestingModule({
      imports: [Exercicios],
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: AuthService, useValue: { user } }],
    }).compileComponents();
    fixture = TestBed.createComponent(Exercicios);
    http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/muscle-groups?includeInactive=true').flush([
      { id: 1, name: 'Peito', description: null, isActive: true, imageReference: null },
      { id: 2, name: 'Costas', description: null, isActive: false, imageReference: null },
    ]);
    http.expectOne('/api/exercises?includeInactive=true').flush([
      { id: 1, muscleGroupId: 2, muscleGroupName: 'Costas', name: 'Remada', description: null, isActive: true, imageReference: null },
    ]);
    fixture.detectChanges();
  });
  afterEach(() => http.verify());

  it('valida grupo obrigatório, exibe apenas grupos ativos e desabilita imagens', () => {
    const component = fixture.componentInstance;
    component.addExercise();
    component.saveExercise();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#muscle-group-error')?.textContent).toContain('grupo muscular ativo');
    const options = [...fixture.nativeElement.querySelectorAll('#exercise-muscle-group option')].map(option => option.textContent.trim());
    expect(options).toEqual(['Selecione um grupo muscular', 'Peito']);
    expect(fixture.nativeElement.querySelector('.photo-controls button').disabled).toBe(true);
  });

  it('permite inativar exercício cujo grupo muscular está inativo', () => {
    const component = fixture.componentInstance;
    component.editExercise(component.data.userExercises()[0]);
    component.form.controls.active.setValue(false);
    component.saveExercise();
    const status = http.expectOne('/api/exercises/1/active');
    status.flush({ id: 1, muscleGroupId: 2, muscleGroupName: 'Costas', name: 'Remada', description: null, isActive: false, imageReference: null });
    expect(component.feedback()?.type).toBe('success');
    expect(component.data.userExercises()[0].active).toBe(false);
  });
});
