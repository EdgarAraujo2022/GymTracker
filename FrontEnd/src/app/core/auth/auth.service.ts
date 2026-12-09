import { inject, Injectable, signal } from '@angular/core';
import { catchError, defer, finalize, map, Observable, of, shareReplay } from 'rxjs';
import { AUTH_GATEWAY, AuthSession, AuthUser, RegisterAccount, RegisterResult, RegistrationPolicy } from './auth.gateway';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly gateway = inject(AUTH_GATEWAY);
  private readonly currentUser = signal<AuthUser | null>(null);
  private readonly currentAccessToken = signal<string | null>(null);
  private version = 0;
  private refreshRequest: { version: number; result: Observable<boolean> } | null = null;
  readonly user = this.currentUser.asReadonly();
  readonly accessToken = this.currentAccessToken.asReadonly();

  get sessionVersion(): number { return this.version; }

  login(email: string, password: string): Observable<boolean> {
    return this.gateway.login(email, password).pipe(map((user) => {
      this.version++;
      return this.setSession(user);
    }));
  }

  googleChallenge() {
    return this.gateway.googleChallenge();
  }

  googleLogin(credential: string, policy?: RegistrationPolicy) {
    return this.gateway.googleLogin(credential, policy).pipe(map(result => {
      if (result.kind === 'authenticated') {
        this.version++;
        this.setSession(result.session);
      }
      return result;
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
    const version = this.version;
    if (this.refreshRequest?.version === version) return this.refreshRequest.result;

    const result = defer(() => this.gateway.refresh()).pipe(
      map(session => version === this.version && session !== null && this.setSession(session)),
      finalize(() => {
        if (this.refreshRequest?.result === result) this.refreshRequest = null;
      }),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    this.refreshRequest = { version, result };
    return result;
  }

  expireSession(version: number): boolean {
    if (this.version !== version || this.currentUser() === null) return false;
    this.version++;
    this.setSession(null);
    return true;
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
    this.version++;
    this.setSession(null);
    return logoutRequest;
  }

  private setSession(session: AuthSession | null): boolean {
    this.currentUser.set(session?.user ?? null);
    this.currentAccessToken.set(session?.accessToken ?? null);
    return session !== null;
  }
}