import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject, InjectionToken } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, switchMap, throwError } from 'rxjs';
import { AuthService } from './auth.service';
import { environment } from '../../../environments/environment';

export const API_ORIGIN = new InjectionToken<string>('API_ORIGIN', {
  providedIn: 'root',
  factory: () => environment.apiOrigin,
});

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/')) return next(request);

  const auth = inject(AuthService);
  const router = inject(Router);
  const token = auth.accessToken();
  const version = auth.sessionVersion;
  const apiRequest = request.clone({
    url: `${inject(API_ORIGIN)}${request.url}`,
    withCredentials: true,
    ...(token ? { setHeaders: { Authorization: `Bearer ${token}` } } : {}),
  });

  return next(apiRequest).pipe(catchError((error: unknown) => {
    const isAuthEndpoint = request.url.startsWith('/api/auth/');
    if (!(error instanceof HttpErrorResponse) || error.status !== 401 || isAuthEndpoint || !token) {
      return throwError(() => error);
    }

    if (auth.sessionVersion !== version) return throwError(() => error);

    const retry = (newToken: string) => next(apiRequest.clone({
      withCredentials: true, setHeaders: { Authorization: `Bearer ${newToken}` },
    })).pipe(catchError((retryError: unknown) => {
      if (retryError instanceof HttpErrorResponse && retryError.status === 401 &&
          auth.accessToken() === newToken && auth.expireSession(version)) {
        void router.navigate(['/entrar'], { queryParams: { motivo: 'sessao-expirada' } });
      }
      return throwError(() => retryError);
    }));

    const currentToken = auth.accessToken();
    if (currentToken && currentToken !== token) return retry(currentToken);

    return auth.refreshSession().pipe(switchMap(refreshed => {
      const newToken = auth.accessToken();
      if (auth.sessionVersion !== version) return throwError(() => error);
      if (refreshed && newToken) return retry(newToken);
      if (auth.expireSession(version)) {
        void router.navigate(['/entrar'], { queryParams: { motivo: 'sessao-expirada' } });
      }
      return throwError(() => error);
    }));
  }));
};