import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';
import { I18nService } from './i18n/i18n.service';
import { Role } from './models';

export const authGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  return auth.loggedIn() ? true : inject(Router).createUrlTree(['/login']);
};

/** First start: ask for the language before showing the login screen. */
export const firstRunGuard: CanActivateFn = () => {
  return inject(I18nService).chosen() ? true : inject(Router).createUrlTree(['/language']);
};

export const roleGuard =
  (roles: Role[]): CanActivateFn =>
  () => {
    const auth = inject(AuthService);
    const role = auth.user()?.role;
    if (role && roles.includes(role)) return true;
    return inject(Router).createUrlTree([auth.loggedIn() ? '/home' : '/login']);
  };
