import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { firstValueFrom } from 'rxjs';
import { Login } from '../../features/autenticacao/login/login';
import { ApiAuthGateway } from './api-auth.gateway';
import { AUTH_GATEWAY } from './auth.gateway';
import { authGuard } from './auth.guard';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

@Component({ template: '<p>Área protegida</p>' })
class ProtectedPage {}

describe('Navegação após expiração da sessão', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [
      provideRouter([
        { path: 'entrar', component: Login },
        { path: 'protegido', component: ProtectedPage, canActivate: [authGuard] },
      ]),
      provideHttpClient(withInterceptors([authInterceptor])),
      provideHttpClientTesting(),
      { provide: AUTH_GATEWAY, useClass: ApiAuthGateway },
    ] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify({ ignoreCancelled: true }));

  it('sai da tela protegida e mostra aviso após a confirmação de expiração', async () => {
    const login = firstValueFrom(TestBed.inject(AuthService).login('pessoa@example.test', 'senha'));
    http.expectOne('/api/auth/login').flush({
      accessToken: 'token',
      accessTokenExpiresAt: '2026-12-05T12:15:00Z',
      sessionIdleExpiresAt: '2026-12-05T14:00:00Z',
      user: { id: 'user-1', name: 'Pessoa', email: 'pessoa@example.test' },
    });
    await login;
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/protegido', ProtectedPage);
    TestBed.inject(HttpClient).get('/api/exercises').subscribe({ error: () => {} });
    http.expectOne('/api/exercises').flush({}, { status: 401, statusText: 'Unauthorized' });
    http.expectOne('/api/auth/refresh').flush({}, { status: 401, statusText: 'Unauthorized' });
    await harness.fixture.whenStable();
    harness.detectChanges();
    http.expectOne('/api/auth/google/challenge').flush({}, { status: 503, statusText: 'Unavailable' });
    expect(TestBed.inject(Router).url).toBe('/entrar?motivo=sessao-expirada');
    expect(harness.routeNativeElement?.textContent).toContain('Sua sessão expirou');
  });

  it('informa falha de verificação ao abrir uma rota protegida sem conexão', async () => {
    const harness = await RouterTestingHarness.create();
    const navigation = harness.navigateByUrl('/protegido');
    await new Promise(resolve => setTimeout(resolve, 0));
    const request = http.expectOne('/api/auth/refresh');
    request.flush({}, { status: 503, statusText: 'Unavailable' });
    await navigation;
    harness.detectChanges();
    http.expectOne('/api/auth/google/challenge').flush({}, { status: 503, statusText: 'Unavailable' });
    expect(TestBed.inject(Router).url).toBe('/entrar?motivo=indisponivel');
    expect(harness.routeNativeElement?.textContent).toContain('Não foi possível verificar sua sessão');
  });
});
