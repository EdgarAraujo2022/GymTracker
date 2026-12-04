import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AuthService } from '../../core/auth/auth.service';
import { GruposMusculares } from './grupos-musculares';

describe('GruposMusculares', () => {
  let fixture: ComponentFixture<GruposMusculares>;
  let http: HttpTestingController;
  const group = { id: 1, name: 'Peito', description: null, isActive: true, imageReference: null };
  beforeEach(async () => {
    const user = signal({ id: 'a', name: 'A', email: 'a@example.com' });
    await TestBed.configureTestingModule({
      imports: [GruposMusculares],
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: AuthService, useValue: { user } }],
    }).compileComponents();
    fixture = TestBed.createComponent(GruposMusculares);
    http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/muscle-groups?includeInactive=true').flush([group]);
    fixture.detectChanges();
  });
  afterEach(() => http.verify());

  it('valida nome e informa a indisponibilidade de imagens', () => {
    const component = fixture.componentInstance;
    component.addGroup();
    component.saveGroup();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#name-error')?.textContent).toContain('Informe o nome');
    expect(fixture.nativeElement.textContent).toContain('Seleção de imagem temporariamente indisponível');
    expect(fixture.nativeElement.querySelector('.photo-controls button').disabled).toBe(true);
  });

  it('mostra erro parcial sem fechar o formulário após falha do status', () => {
    const component = fixture.componentInstance;
    component.editGroup(component.data.userGroups()[0]);
    component.form.patchValue({ name: 'Novo', active: false });
    component.saveGroup();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('fieldset').disabled).toBe(true);
    http.expectOne('/api/muscle-groups/1').flush({ ...group, name: 'Novo' });
    http.expectOne('/api/muscle-groups/1/active').flush('Erro', { status: 500, statusText: 'Erro' });
    http.expectOne('/api/muscle-groups?includeInactive=true').flush([{ ...group, name: 'Novo' }]);
    expect(component.feedback()?.message).toContain('dados foram salvos');
    expect(component.formVisible()).toBe(true);
  });
});
