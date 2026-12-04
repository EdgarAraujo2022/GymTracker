import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AuthService } from '../../core/auth/auth.service';
import { GruposTreino } from './grupos-treino';
import { provideRouter } from '@angular/router';

describe('GruposTreino', () => {
  let fixture: ComponentFixture<GruposTreino>;
  let http: HttpTestingController;
  beforeEach(async () => {
    const user = signal({ id: 'a', name: 'A', email: 'a@example.com' });
    await TestBed.configureTestingModule({
      imports: [GruposTreino],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: AuthService, useValue: { user } }],
    }).compileComponents();
    fixture = TestBed.createComponent(GruposTreino);
    http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/workout-groups').flush([
      { id: 1, name: 'Rotina', description: null, isActive: true, isCurrent: true },
      { id: 2, name: 'Outro', description: '', isActive: true, isCurrent: false },
    ]);
    http.expectOne('/api/workouts?includeInactive=true').flush([]);
    fixture.detectChanges();
  });
  afterEach(() => http.verify());

  it('valida o nome e exibe edição no card correspondente', () => {
    const component = fixture.componentInstance;
    component.addGroup();
    component.saveGroup();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#name-error')?.textContent).toContain('Informe o nome');
    component.editGroup(component.data.userGroups()[1]);
    fixture.detectChanges();
    const entries = fixture.nativeElement.querySelectorAll('.group-entry');
    expect(entries[1].querySelector('.group-form-section')).toBeTruthy();
    expect(fixture.nativeElement.textContent).toContain('0 treinos cadastrados');
    expect(fixture.nativeElement.querySelector('.workouts-action')?.getAttribute('href')).toBe('/grupos-treino/1/treinos');
  });

  it('não informa sucesso quando o backend rejeita o cadastro', () => {
    const component = fixture.componentInstance;
    component.addGroup();
    component.form.controls.name.setValue('Rotina');
    component.saveGroup();
    http.expectOne('/api/workout-groups').flush('Erro', { status: 500, statusText: 'Erro' });
    expect(component.feedback()?.type).toBe('error');
    expect(component.formVisible()).toBe(true);
  });
});
