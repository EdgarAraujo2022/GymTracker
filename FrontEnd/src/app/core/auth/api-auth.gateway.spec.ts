import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom, of } from 'rxjs';
import { ApiAuthGateway } from './api-auth.gateway';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('ApiAuthGateway', () => {
  let gateway: ApiAuthGateway;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        { provide: AuthService, useValue: { accessToken: () => null, refreshSession: () => of(false) } },
        ApiAuthGateway,
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    gateway = TestBed.inject(ApiAuthGateway);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('obtém versões legais e envia aceite e versões no cadastro', async () => {
    const policyPromise = firstValueFrom(gateway.registrationPolicy());
    const policyRequest = http.expectOne('/api/auth/registration-policy');
    policyRequest.flush({ terms: 'draft-1', privacyPolicy: 'privacy-2' });
    const policy = await policyPromise;
    expect(policy).toEqual({ terms: 'draft-1', privacyPolicy: 'privacy-2' });

    const resultPromise = firstValueFrom(gateway.register({
      name: 'Pessoa',
      email: 'pessoa@example.test',
      password: 'long-enough',
      termsAccepted: true,
      termsVersion: policy.terms,
      privacyPolicyVersion: policy.privacyPolicy,
    }));

    const registration = http.expectOne('/api/auth/register');
    expect(registration.request.method).toBe('POST');
    expect(registration.request.body).toEqual({
      name: 'Pessoa',
      email: 'pessoa@example.test',
      password: 'long-enough',
      termsAccepted: true,
      termsVersion: 'draft-1',
      privacyPolicyVersion: 'privacy-2',
    });
    registration.flush({ emailConfirmationRequired: true }, { status: 201, statusText: 'Created' });

    await expect(resultPromise).resolves.toBe('created');
  });

  it('mapeia login, mantém Guid da API e inclui credenciais para cookie', async () => {
    const resultPromise = firstValueFrom(gateway.login('pessoa@example.test', 'long-enough'));

    const request = http.expectOne('/api/auth/login');
    expect(request.request.method).toBe('POST');
    expect(request.request.withCredentials).toBe(true);
    request.flush({
      accessToken: 'access-token',
      tokenType: 'Bearer',
      accessTokenExpiresAt: '2026-11-30T21:45:00Z',
      sessionIdleExpiresAt: '2026-11-30T23:30:00Z',
      user: { id: '18a45e12-71b0-4d61-9a9e-4be4e9f4e201', name: 'Pessoa', email: 'pessoa@example.test' },
    });

    const session = await resultPromise;
    expect(session?.accessToken).toBe('access-token');
    expect(session?.user.id).toBe('18a45e12-71b0-4d61-9a9e-4be4e9f4e201');
    expect(session?.user).not.toHaveProperty('mockDataUserId');
  });

  it('converte credenciais inválidas em resultado genérico nulo', async () => {
    const resultPromise = firstValueFrom(gateway.login('pessoa@example.test', 'wrong'));
    const request = http.expectOne('/api/auth/login');

    request.flush({ title: 'Credenciais inválidas.' }, { status: 401, statusText: 'Unauthorized' });

    await expect(resultPromise).resolves.toBeNull();
  });
});