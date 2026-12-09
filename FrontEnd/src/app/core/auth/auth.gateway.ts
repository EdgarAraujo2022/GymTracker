import { InjectionToken } from '@angular/core';
import { Observable } from 'rxjs';

export interface AuthUser {
  id: string | number;
  name: string;
  email: string;
}

export interface RegisterAccount {
  name: string;
  email: string;
  password: string;
  termsAccepted: boolean;
  termsVersion: string;
  privacyPolicyVersion: string;
}

export type RegisterResult = 'created' | 'created-without-confirmation' | 'email-taken';

export interface RegistrationPolicy {
  terms: string;
  privacyPolicy: string;
  emailConfirmationRequired: boolean;
}

export interface AuthSession {
  accessToken: string;
  accessTokenExpiresAt: string;
  sessionIdleExpiresAt: string;
  user: AuthUser;
}

export interface GoogleChallenge {
  clientId: string;
  nonce: string;
}

export type GoogleLoginResult =
  | { kind: 'authenticated'; session: AuthSession }
  | { kind: 'consent-required' }
  | { kind: 'existing-email' };

export interface AuthGateway {
  registrationPolicy(): Observable<RegistrationPolicy>;
  login(email: string, password: string): Observable<AuthSession | null>;
  googleChallenge(): Observable<GoogleChallenge>;
  googleLogin(credential: string, policy?: RegistrationPolicy): Observable<GoogleLoginResult>;
  register(account: RegisterAccount): Observable<RegisterResult>;
  refresh(): Observable<AuthSession | null>;
  logout(): Observable<void>;
  confirmEmail(userId: string, token: string): Observable<void>;
  resendConfirmation(email: string): Observable<void>;
  requestPasswordReset(email: string): Observable<void>;
  resetPassword(email: string, token: string, newPassword: string): Observable<void>;
}

export const AUTH_GATEWAY = new InjectionToken<AuthGateway>('AUTH_GATEWAY');
