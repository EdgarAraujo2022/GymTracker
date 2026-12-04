import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AuthService } from '../../core/auth/auth.service';
import { GruposTreinoDataService } from './grupos-treino-data.service';

describe('GruposTreinoDataService', () => {
  const user = signal<{ id: string; name: string; email: string } | null>(null);
  let http: HttpTestingController;
  let data: GruposTreinoDataService;
  const group = { id: 1, name: 'Rotina', description: null, isActive: true, isCurrent: true };

  beforeEach(() => {
    user.set({ id: 'a', name: 'A', email: 'a@example.com' });
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), { provide: AuthService, useValue: { user } }] });
    http = TestBed.inject(HttpTestingController);
    data = TestBed.inject(GruposTreinoDataService);
    TestBed.tick();
  });
  afterEach(() => http.verify());

  it('lista e salva usando o contrato da API, sem enviar proprietário', () => {
    http.expectOne('/api/workout-groups').flush([group]);
    expect(data.currentGroup()?.description).toBe('');
    data.createGroup('Rotina', '').subscribe();
    const request = http.expectOne('/api/workout-groups');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ name: 'Rotina', description: '' });
    request.flush({ ...group, id: 2, isCurrent: false });
    expect(data.userGroups()).toHaveLength(2);
    data.setActive(1, false).subscribe();
    const active = http.expectOne('/api/workout-groups/1/active');
    expect(active.request.body).toEqual({ isActive: false });
    active.flush({ ...group, isActive: false, isCurrent: false });
    expect(data.currentGroup()).toBeNull();
  });

  it('seleciona no backend e atualiza todos os indicadores de grupo atual', () => {
    http.expectOne('/api/workout-groups').flush([group, { ...group, id: 2, isCurrent: false }]);
    data.selectGroup(2).subscribe();
    http.expectOne('/api/workout-groups/2/current').flush({ ...group, id: 2 });
    http.expectOne('/api/workout-groups').flush([{ ...group, isCurrent: false }, { ...group, id: 2 }]);
    expect(data.currentGroup()?.id).toBe(2);
  });

  it('descarta respostas de outra sessão e mostra erro de carregamento com nova tentativa', () => {
    const oldRequest = http.expectOne('/api/workout-groups');
    user.set({ id: 'b', name: 'B', email: 'b@example.com' });
    expect(data.userGroups()).toEqual([]);
    TestBed.tick();
    expect(oldRequest.cancelled).toBe(true);
    http.expectOne('/api/workout-groups').flush('Erro', { status: 500, statusText: 'Erro' });
    expect(data.error()).toBeTruthy();
    data.reload();
    http.expectOne('/api/workout-groups').flush([{ ...group, id: 9 }]);
    expect(data.userGroups().map(item => item.id)).toEqual([9]);
  });

  it('cancela uma gravação pendente ao trocar de usuário', () => {
    http.expectOne('/api/workout-groups').flush([group]);
    let completed = false;
    data.createGroup('Nova', '').subscribe({ next: () => completed = true });
    const request = http.expectOne('/api/workout-groups');
    user.set({ id: 'b', name: 'B', email: 'b@example.com' });
    expect(data.userGroups()).toEqual([]);
    TestBed.tick();
    expect(request.cancelled).toBe(true);
    http.expectOne('/api/workout-groups').flush([]);
    expect(completed).toBe(false);
    expect(data.userGroups()).toEqual([]);
  });
});
