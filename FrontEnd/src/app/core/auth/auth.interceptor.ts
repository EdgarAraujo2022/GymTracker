import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/')) return next(request);

  const auth = inject(AuthService);
  const token = auth.accessToken();
  const apiRequest = request.clone({
    withCredentials: true,
    ...(token ? { setHeaders: { Authorization: `Bearer ${token}` } } : {}),
  });

  return next(apiRequest).pipe(catchError((error: unknown) => {
    const isAuthEndpoint = request.url.startsWith('/api/auth/');
    if (!(error instanceof HttpErrorResponse) || error.status !== 401 || isAuthEndpoint || !token) {
      return throwError(() => error);
    }

    return auth.refreshSession().pipe(switchMap(refreshed => {
      const newToken = auth.accessToken();
      return refreshed && newToken
        ? next(request.clone({ withCredentials: true, setHeaders: { Authorization: `Bearer ${newToken}` } }))
        : throwError(() => error);
    }));
  }));
};