import { Injectable } from '@angular/core';
import { delay, Observable, of, throwError } from 'rxjs';
import { AuthGateway, AuthSession, GoogleChallenge, GoogleLoginResult, RegisterAccount, RegisterResult, RegistrationPolicy } from '../../core/auth/auth.gateway';

@Injectable()
export class MockAuthGateway implements AuthGateway {
  private readonly pendingAccounts = new Map<string, { name: string }>();

  registrationPolicy(): Observable<RegistrationPolicy> {
    return of({ terms: 'mock-1', privacyPolicy: 'mock-1', emailConfirmationRequired: true });
  }

  googleChallenge(): Observable<GoogleChallenge> {
    return throwError(() => new Error('Google indisponível no mock.'));
  }

  googleLogin(): Observable<GoogleLoginResult> {
    return throwError(() => new Error('Google indisponível no mock.'));
  }

  login(email: string, password: string): Observable<AuthSession | null> {
    const user = email.trim().toLowerCase() === 'teste@workouttracker.local' && password.length > 0
      ? {
        id: 'mock-user-1',
        name: 'Pessoa de teste',
        email: 'teste@workouttracker.local',
      }
      : null;

    return of(user ? {
      accessToken: 'mock-access-token',
      accessTokenExpiresAt: new Date(Date.now() + 15 * 60_000).toISOString(),
      sessionIdleExpiresAt: new Date(Date.now() + 120 * 60_000).toISOString(),
      user,
    } : null).pipe(delay(350));
  }

  register(account: RegisterAccount): Observable<RegisterResult> {
    const email = account.email.trim().toLowerCase();
    if (email === 'teste@workouttracker.local' || this.pendingAccounts.has(email)) {
      return of<RegisterResult>('email-taken').pipe(delay(350));
    }

    this.pendingAccounts.set(email, { name: account.name.trim() });
    return of<RegisterResult>('created').pipe(delay(350));
  }

  refresh(): Observable<AuthSession | null> {
    return of(null);
  }

  logout(): Observable<void> {
    return of(void 0);
  }

  confirmEmail(): Observable<void> {
    return of(void 0);
  }

  resendConfirmation(): Observable<void> {
    return of(void 0);
  }

  requestPasswordReset(): Observable<void> {
    return of(void 0);
  }

  resetPassword(): Observable<void> {
    return of(void 0);
  }
}