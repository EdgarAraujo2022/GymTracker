import { inject, Injectable, signal } from '@angular/core';
import { catchError, map, Observable, of } from 'rxjs';
import { AUTH_GATEWAY, AuthSession, AuthUser, RegisterAccount, RegisterResult } from './auth.gateway';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly gateway = inject(AUTH_GATEWAY);
  private readonly currentUser = signal<AuthUser | null>(null);
  private readonly currentAccessToken = signal<string | null>(null);
  readonly user = this.currentUser.asReadonly();
  readonly accessToken = this.currentAccessToken.asReadonly();

  login(email: string, password: string): Observable<boolean> {
    return this.gateway.login(email, password).pipe(map((user) => {
      return this.setSession(user);
    }));
  }

  register(account: RegisterAccount): Observable<RegisterResult> {
    return this.gateway.register(account);
  }

  registrationPolicy() {
    return this.gateway.registrationPolicy();
  }

  restoreSession(): Observable<boolean> {
    if (this.currentUser()) return of(true);
    return this.refreshSession();
  }

  refreshSession(): Observable<boolean> {
    return this.gateway.refresh().pipe(
      map(session => this.setSession(session)),
      catchError(() => {
        this.setSession(null);
        return of(false);
      }),
    );
  }

  confirmEmail(userId: string, token: string): Observable<void> {
    return this.gateway.confirmEmail(userId, token);
  }

  resendConfirmation(email: string): Observable<void> {
    return this.gateway.resendConfirmation(email);
  }

  requestPasswordReset(email: string): Observable<void> {
    return this.gateway.requestPasswordReset(email);
  }

  resetPassword(email: string, token: string, newPassword: string): Observable<void> {
    return this.gateway.resetPassword(email, token, newPassword);
  }

  logout(): Observable<void> {
    const logoutRequest = this.gateway.logout().pipe(catchError(() => of(void 0)));
    this.setSession(null);
    return logoutRequest;
  }

  private setSession(session: AuthSession | null): boolean {
    this.currentUser.set(session?.user ?? null);
    this.currentAccessToken.set(session?.accessToken ?? null);
    return session !== null;
  }
}