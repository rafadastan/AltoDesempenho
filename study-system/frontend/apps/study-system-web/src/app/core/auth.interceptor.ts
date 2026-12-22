import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, switchMap, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (!req.url.startsWith(environment.apiUrl)) {
    return next(req);
  }

  const token = auth.accessToken();
  const autorizada = token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : req;

  return next(autorizada).pipe(
    catchError((erro: HttpErrorResponse) => {
      const url = req.url;
      const podeRenovar =
        erro.status === 401 &&
        !!token &&
        !!auth.refreshToken() &&
        !url.includes('/auth/login') &&
        !url.includes('/auth/refresh') &&
        !url.includes('/auth/confirmar-email') &&
        !url.includes('/auth/cadastro');

      if (!podeRenovar) return throwError(() => erro);

      return auth.tentarRefresh().pipe(
        switchMap((novoToken) =>
          next(req.clone({ setHeaders: { Authorization: `Bearer ${novoToken}` } })),
        ),
        catchError((erroRenovacao) => {
          auth.limparSessao();
          router.navigate(['/login']);
          return throwError(() => erroRenovacao);
        }),
      );
    }),
  );
};
