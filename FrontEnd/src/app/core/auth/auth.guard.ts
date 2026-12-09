import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of, throwError } from 'rxjs';
import { AuthService } from './auth.service';

export const authGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  return auth.user() !== null
    ? true
    : auth.restoreSession().pipe(
      map(isAuthenticated => isAuthenticated || router.createUrlTree(['/entrar'])),
      catchError((error: unknown) => error instanceof HttpErrorResponse
        ? of(router.createUrlTree(['/entrar'], { queryParams: { motivo: 'indisponivel' } }))
        : throwError(() => error)),
    );
};