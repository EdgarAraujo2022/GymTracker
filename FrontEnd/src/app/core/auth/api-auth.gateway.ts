import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, map, Observable, of, throwError } from 'rxjs';
import { AuthGateway, AuthSession, RegisterAccount, RegisterResult, RegistrationPolicy } from './auth.gateway';

interface ApiSessionResponse {
  accessToken: string;
  accessTokenExpiresAt: string;
  sessionIdleExpiresAt: string;
  user: { id: string; name: string; email: string };
}

@Injectable()
export class ApiAuthGateway implements AuthGateway {
  private readonly http = inject(HttpClient);
  private readonly authUrl = '/api/auth';

  registrationPolicy(): Observable<RegistrationPolicy> {
    return this.http.get<RegistrationPolicy>(`${this.authUrl}/registration-policy`);
  }

  login(email: string, password: string): Observable<AuthSession | null> {
    return this.http.post<ApiSessionResponse>(`${this.authUrl}/login`, { email, password }).pipe(
      catchError((error: unknown) => error instanceof HttpErrorResponse && error.status === 401
        ? of(null)
        : throwError(() => error)),
    );
  }

  register(account: RegisterAccount): Observable<RegisterResult> {
    return this.http.post(`${this.authUrl}/register`, {
      name: account.name,
      email: account.email,
      password: account.password,
      termsAccepted: account.termsAccepted,
      termsVersion: account.termsVersion,
      privacyPolicyVersion: account.privacyPolicyVersion,
    }).pipe(
      map(() => 'created' as const),
      catchError((error: unknown) => error instanceof HttpErrorResponse && error.status === 409
        ? of('email-taken' as const)
        : throwError(() => error)),
    );
  }

  refresh(): Observable<AuthSession | null> {
    return this.http.post<ApiSessionResponse>(`${this.authUrl}/refresh`, {}).pipe(
      catchError((error: unknown) => error instanceof HttpErrorResponse && error.status === 401
        ? of(null)
        : throwError(() => error)),
    );
  }

  logout(): Observable<void> {
    return this.http.post<void>(`${this.authUrl}/logout`, {});
  }

  confirmEmail(userId: string, token: string): Observable<void> {
    return this.http.post<void>(`${this.authUrl}/email-confirmation/confirm`, { userId, token });
  }

  resendConfirmation(email: string): Observable<void> {
    return this.http.post<void>(`${this.authUrl}/email-confirmation/resend`, { email });
  }

  requestPasswordReset(email: string): Observable<void> {
    return this.http.post<void>(`${this.authUrl}/password/forgot`, { email });
  }

  resetPassword(email: string, token: string, newPassword: string): Observable<void> {
    return this.http.post<void>(`${this.authUrl}/password/reset`, { email, token, newPassword });
  }

}