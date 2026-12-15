import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { vi } from 'vitest';
import { ApiAuthGateway } from './api-auth.gateway';
import { AUTH_GATEWAY } from './auth.gateway';
import { API_ORIGIN, authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('API em outra origem', () => {
    const origin = 'https://api.example.test';
    let http: HttpTestingController;
    let auth: AuthService;
    let client: HttpClient;

    beforeEach(() => {
      TestBed.configureTestingModule({ providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: AUTH_GATEWAY, useClass: ApiAuthGateway },
        { provide: API_ORIGIN, useValue: origin },
      ] });
      http = TestBed.inject(HttpTestingController);
      auth = TestBed.inject(AuthService);
      client = TestBed.inject(HttpClient);
    });

    afterEach(() => http.verify({ ignoreCancelled: true }));

    it('envia login, renovação e repetição à API configurada com credenciais', async () => {
      const login = firstValueFrom(auth.login('pessoa@example.test', 'senha'));
      const loginRequest = http.expectOne(`${origin}/api/auth/login`);
      expect(loginRequest.request.withCredentials).toBe(true);
      const session = (token: string) => ({
        accessToken: token, accessTokenExpiresAt: '2026-12-05T12:15:00Z',
        sessionIdleExpiresAt: '2026-12-05T14:00:00Z',
        user: { id: 'user-1', name: 'Pessoa', email: 'pessoa@example.test' },
      });
      loginRequest.flush(session('old-token'));
      expect(await login).toBe(true);

      client.get('/api/exercises').subscribe();
      const first = http.expectOne(`${origin}/api/exercises`);
      expect(first.request.headers.get('Authorization')).toBe('Bearer old-token');
      first.flush({}, { status: 401, statusText: 'Unauthorized' });
      const refresh = http.expectOne(`${origin}/api/auth/refresh`);
      expect(refresh.request.withCredentials).toBe(true);
      refresh.flush(session('new-token'));
      const retry = http.expectOne(`${origin}/api/exercises`);
      expect(retry.request.withCredentials).toBe(true);
      expect(retry.request.headers.get('Authorization')).toBe('Bearer new-token');
      retry.flush([]);

      client.get('/assets/default-exercise.svg').subscribe();
      const asset = http.expectOne('/assets/default-exercise.svg');
      expect(asset.request.headers.has('Authorization')).toBe(false);
      expect(asset.request.withCredentials).toBe(false);
      asset.flush('image');

      client.get('https://other.example.test/api/exercises').subscribe();
      const external = http.expectOne('https://other.example.test/api/exercises');
      expect(external.request.headers.has('Authorization')).toBe(false);
      expect(external.request.withCredentials).toBe(false);
      external.flush([]);
    });
});

describe('Expiração da sessão', () => {
  let http: HttpTestingController;
  let client: HttpClient;
  let auth: AuthService;
  let navigate: ReturnType<typeof vi.spyOn>;

  const session = (token: string) => ({
    accessToken: token,
    accessTokenExpiresAt: '2026-12-05T12:15:00Z',
    sessionIdleExpiresAt: '2026-12-05T14:00:00Z',
    user: { id: 'user-1', name: 'Pessoa', email: 'pessoa@example.test' },
  });

  async function login(token = 'old-token') {
    const result = firstValueFrom(auth.login('pessoa@example.test', 'senha'));
    http.expectOne('/api/auth/login').flush(session(token));
    expect(await result).toBe(true);
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [
      provideRouter([]),
      provideHttpClient(withInterceptors([authInterceptor])),
      provideHttpClientTesting(),
      { provide: AUTH_GATEWAY, useClass: ApiAuthGateway },
    ] });
    http = TestBed.inject(HttpTestingController);
    client = TestBed.inject(HttpClient);
    auth = TestBed.inject(AuthService);
    navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  });

  afterEach(() => http.verify({ ignoreCancelled: true }));

  it('redireciona quando a renovação confirma sessão expirada', async () => {
    await login();
    const errors: number[] = [];
    client.get('/api/exercises').subscribe({ error: error => errors.push(error.status) });
    http.expectOne('/api/exercises').flush({}, { status: 401, statusText: 'Unauthorized' });
    http.expectOne('/api/auth/refresh').flush({}, { status: 401, statusText: 'Unauthorized' });
    expect(auth.user()).toBeNull();
    expect(auth.accessToken()).toBeNull();
    expect(navigate).toHaveBeenCalledOnce();
    expect(navigate).toHaveBeenCalledWith(['/entrar'], { queryParams: { motivo: 'sessao-expirada' } });
    expect(errors).toEqual([401]);
  });

  it('compartilha a renovação entre requisições e repete ambas com o novo token', async () => {
    await login();
    const results: string[] = [];
    client.get<string>('/api/exercises').subscribe(value => results.push(value));
    client.get<string>('/api/muscle-groups').subscribe(value => results.push(value));
    http.expectOne('/api/exercises').flush({}, { status: 401, statusText: 'Unauthorized' });
    http.expectOne('/api/muscle-groups').flush({}, { status: 401, statusText: 'Unauthorized' });
    http.expectOne('/api/auth/refresh').flush(session('new-token'));
    const exercises = http.expectOne('/api/exercises');
    const groups = http.expectOne('/api/muscle-groups');
    expect(exercises.request.headers.get('Authorization')).toBe('Bearer new-token');
    expect(groups.request.headers.get('Authorization')).toBe('Bearer new-token');
    exercises.flush('exercises');
    groups.flush('groups');
    expect(results).toEqual(['exercises', 'groups']);
    expect(navigate).not.toHaveBeenCalled();
    expect(auth.accessToken()).toBe('new-token');
  });

  it('redireciona uma única vez quando requisições simultâneas confirmam expiração', async () => {
    await login();
    const errors: number[] = [];
    client.get('/api/exercises').subscribe({ error: error => errors.push(error.status) });
    client.get('/api/muscle-groups').subscribe({ error: error => errors.push(error.status) });
    http.expectOne('/api/exercises').flush({}, { status: 401, statusText: 'Unauthorized' });
    http.expectOne('/api/muscle-groups').flush({}, { status: 401, statusText: 'Unauthorized' });
    http.expectOne('/api/auth/refresh').flush({}, { status: 401, statusText: 'Unauthorized' });
    expect(errors).toEqual([401, 401]);
    expect(navigate).toHaveBeenCalledOnce();
    expect(auth.user()).toBeNull();
  });

  it('usa o token já renovado quando uma resposta 401 antiga chega depois', async () => {
    await login();
    client.get('/api/exercises').subscribe();
    client.get('/api/muscle-groups').subscribe();
    const first = http.expectOne('/api/exercises');
    const delayed = http.expectOne('/api/muscle-groups');
    first.flush({}, { status: 401, statusText: 'Unauthorized' });
    http.expectOne('/api/auth/refresh').flush(session('new-token'));
    http.expectOne('/api/exercises').flush([]);
    delayed.flush({}, { status: 401, statusText: 'Unauthorized' });
    const retry = http.expectOne('/api/muscle-groups');
    expect(retry.request.headers.get('Authorization')).toBe('Bearer new-token');
    retry.flush([]);
    http.expectNone('/api/auth/refresh');
    expect(navigate).not.toHaveBeenCalled();
  });

  it('não encerra a sessão por falha de conexão na renovação', async () => {
    await login();
    const errors: number[] = [];
    client.get('/api/exercises').subscribe({ error: error => errors.push(error.status) });
    http.expectOne('/api/exercises').flush({}, { status: 401, statusText: 'Unauthorized' });
    http.expectOne('/api/auth/refresh').flush({}, { status: 503, statusText: 'Unavailable' });
    expect(auth.user()?.id).toBe('user-1');
    expect(errors).toEqual([503]);
    expect(navigate).not.toHaveBeenCalled();
  });

  it('não tenta renovar uma resposta de acesso proibido', async () => {
    await login();
    const errors: number[] = [];
    client.get('/api/exercises').subscribe({ error: error => errors.push(error.status) });
    http.expectOne('/api/exercises').flush({}, { status: 403, statusText: 'Forbidden' });
    http.expectNone('/api/auth/refresh');
    expect(errors).toEqual([403]);
    expect(auth.user()?.id).toBe('user-1');
    expect(navigate).not.toHaveBeenCalled();
  });

  it('redireciona se a requisição continuar não autorizada após renovar', async () => {
    await login();
    client.get('/api/exercises').subscribe({ error: () => {} });
    http.expectOne('/api/exercises').flush({}, { status: 401, statusText: 'Unauthorized' });
    http.expectOne('/api/auth/refresh').flush(session('new-token'));
    http.expectOne('/api/exercises').flush({}, { status: 401, statusText: 'Unauthorized' });
    expect(auth.user()).toBeNull();
    expect(navigate).toHaveBeenCalledOnce();
  });

  it('não substitui ou encerra uma nova sessão por uma renovação antiga', async () => {
    await login();
    client.get('/api/exercises').subscribe({ error: () => {} });
    http.expectOne('/api/exercises').flush({}, { status: 401, statusText: 'Unauthorized' });
    const oldRefresh = http.expectOne('/api/auth/refresh');
    await login('another-session');
    oldRefresh.flush(session('stale-token'));
    expect(auth.accessToken()).toBe('another-session');
    expect(navigate).not.toHaveBeenCalled();
    http.expectNone('/api/exercises');
  });
});
