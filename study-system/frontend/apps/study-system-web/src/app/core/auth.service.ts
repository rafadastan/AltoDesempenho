import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, finalize, map, of, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import {
  CadastroInput,
  ConfirmarEmailInput,
  LoginInput,
  TokenOutput,
  UsuarioOutput,
} from './models';

const CHAVE_ACCESS = 'studysystem.accessToken';
const CHAVE_REFRESH = 'studysystem.refreshToken';
const CHAVE_USUARIO = 'studysystem.usuario';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly base = `${environment.apiUrl}/auth`;

  private readonly _accessToken = signal<string | null>(localStorage.getItem(CHAVE_ACCESS));
  private readonly _refreshToken = signal<string | null>(localStorage.getItem(CHAVE_REFRESH));
  private readonly _usuario = signal<UsuarioOutput | null>(this.lerUsuario());

  readonly accessToken = this._accessToken.asReadonly();
  readonly refreshToken = this._refreshToken.asReadonly();
  readonly usuario = this._usuario.asReadonly();
  readonly autenticado = computed(() => !!this._accessToken());

  private refreshEmAndamento: Observable<string> | null = null;

  cadastrar(input: CadastroInput): Observable<UsuarioOutput> {
    return this.http.post<UsuarioOutput>(`${this.base}/cadastro`, input);
  }

  confirmarEmail(input: ConfirmarEmailInput): Observable<TokenOutput> {
    return this.http
      .post<TokenOutput>(`${this.base}/confirmar-email`, input)
      .pipe(map((token) => this.aplicarSessao(token)));
  }

  login(input: LoginInput): Observable<TokenOutput> {
    return this.http
      .post<TokenOutput>(`${this.base}/login`, input)
      .pipe(map((token) => this.aplicarSessao(token)));
  }

  carregarUsuario(): Observable<UsuarioOutput> {
    return this.http.get<UsuarioOutput>(`${this.base}/me`).pipe(
      map((usuario) => {
        this._usuario.set(usuario);
        localStorage.setItem(CHAVE_USUARIO, JSON.stringify(usuario));
        return usuario;
      }),
    );
  }

  /** Usado pelo interceptor para renovar o access token uma única vez. */
  tentarRefresh(): Observable<string> {
    const refresh = this._refreshToken();
    if (!refresh) return throwError(() => new Error('Sem refresh token'));
    if (this.refreshEmAndamento) return this.refreshEmAndamento;

    this.refreshEmAndamento = this.http
      .post<TokenOutput>(`${this.base}/refresh`, { refreshToken: refresh })
      .pipe(
        map((token) => this.aplicarSessao(token).accessToken),
        catchError((erro: HttpErrorResponse) => {
          this.limparSessao();
          return throwError(() => erro);
        }),
        finalize(() => (this.refreshEmAndamento = null)),
      );
    return this.refreshEmAndamento;
  }

  logout(): void {
    const refresh = this._refreshToken();
    if (refresh) {
      this.http.post(`${this.base}/logout`, { refreshToken: refresh }).pipe(
        catchError(() => of(null)),
        finalize(() => this.encerrarSessaoLocal()),
      ).subscribe();
    } else {
      this.encerrarSessaoLocal();
    }
  }

  limparSessao(): void {
    this._accessToken.set(null);
    this._refreshToken.set(null);
    this._usuario.set(null);
    localStorage.removeItem(CHAVE_ACCESS);
    localStorage.removeItem(CHAVE_REFRESH);
    localStorage.removeItem(CHAVE_USUARIO);
  }

  private encerrarSessaoLocal(): void {
    this.limparSessao();
    this.router.navigate(['/login']);
  }

  private aplicarSessao(token: TokenOutput): TokenOutput {
    this._accessToken.set(token.accessToken);
    this._refreshToken.set(token.refreshToken);
    this._usuario.set(token.usuario);
    localStorage.setItem(CHAVE_ACCESS, token.accessToken);
    localStorage.setItem(CHAVE_REFRESH, token.refreshToken);
    localStorage.setItem(CHAVE_USUARIO, JSON.stringify(token.usuario));
    return token;
  }

  private lerUsuario(): UsuarioOutput | null {
    try {
      const bruto = localStorage.getItem(CHAVE_USUARIO);
      return bruto ? (JSON.parse(bruto) as UsuarioOutput) : null;
    } catch {
      return null;
    }
  }
}
