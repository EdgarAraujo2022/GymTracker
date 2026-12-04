import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from './auth.service';

export const authGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  return auth.user() !== null
    ? true
    : auth.restoreSession().pipe(map(isAuthenticated => isAuthenticated || router.createUrlTree(['/entrar'])));
};