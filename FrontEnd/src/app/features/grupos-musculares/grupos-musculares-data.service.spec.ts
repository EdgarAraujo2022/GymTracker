import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AuthService } from '../../core/auth/auth.service';
import { PartialSaveError } from '../../data-access/owned-api-collection';
import { GruposMuscularesDataService } from './grupos-musculares-data.service';

describe('GruposMuscularesDataService', () => {
  let http: HttpTestingController;
  let data: GruposMuscularesDataService;
  const group = { id: 1, name: 'Peito', description: null, isActive: true, imageReference: null };
  beforeEach(() => {
    const user = signal({ id: 'a', name: 'A', email: 'a@example.com' });
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), { provide: AuthService, useValue: { user } }] });
    http = TestBed.inject(HttpTestingController);
    data = TestBed.inject(GruposMuscularesDataService);
    TestBed.tick();
    http.expectOne('/api/muscle-groups?includeInactive=true').flush([group, { ...group, id: 2, isActive: false, imageReference: '/assets/img/grupo_muscular/peito.png' }]);
  });
  afterEach(() => http.verify());

  it('inclui inativos na administração e envia apenas os campos suportados', () => {
    expect(data.userGroups()).toHaveLength(2);
    expect(data.userGroups()[1].photo).toBe('/assets/img/grupo_muscular/peito.png');
    expect(data.availableGroups().map(item => item.id)).toEqual([1]);
    data.createGroup('Peito', '').subscribe();
    const request = http.expectOne('/api/muscle-groups');
    expect(request.request.body).toEqual({ name: 'Peito', description: '' });
    request.flush({ ...group, id: 3 });
    expect(data.userGroups().filter(item => item.name === 'Peito')).toHaveLength(3);
  });

  it('informa falha parcial e preserva os dados já salvos', () => {
    let failure: unknown;
    data.updateGroup(1, { name: 'Novo', description: '', active: false }, true).subscribe({ error: error => failure = error });
    http.expectOne('/api/muscle-groups/1').flush({ ...group, name: 'Novo' });
    const status = http.expectOne('/api/muscle-groups/1/active');
    expect(status.request.body).toEqual({ isActive: false });
    status.flush('Erro', { status: 500, statusText: 'Erro' });
    http.expectOne('/api/muscle-groups?includeInactive=true').flush([{ ...group, name: 'Novo' }]);
    expect(failure).toBeInstanceOf(PartialSaveError);
    expect(data.userGroups()[0]).toMatchObject({ name: 'Novo', active: true });
  });
});
