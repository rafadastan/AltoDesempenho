import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { mensagemErro } from '../../core/format';

type Aba = 'login' | 'cadastro' | 'confirmar';

@Component({
  selector: 'app-login-page',
  imports: [FormsModule],
  templateUrl: './login.page.html',
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly aba = signal<Aba>('login');
  readonly carregando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly mensagem = signal<string | null>(null);

  login = { emailOuUserName: '', senha: '' };
  cadastro = { nome: '', userName: '', email: '', senha: '', aceiteLgpd: false };
  confirmacao = { email: '', codigo: '' };

  trocarAba(aba: Aba): void {
    this.aba.set(aba);
    this.erro.set(null);
    this.mensagem.set(null);
  }

  entrar(): void {
    if (!this.login.emailOuUserName.trim() || !this.login.senha) {
      this.erro.set('Informe e-mail/usuário e senha.');
      return;
    }
    this.executar(() => this.auth.login(this.login), () => {
      this.router.navigate(['/dashboard']);
    });
  }

  cadastrar(): void {
    if (!this.cadastro.nome.trim() || !this.cadastro.userName.trim() || !this.cadastro.email.trim() || !this.cadastro.senha) {
      this.erro.set('Preencha todos os campos do cadastro.');
      return;
    }
    if (!this.cadastro.aceiteLgpd) {
      this.erro.set('É necessário aceitar a política de privacidade (LGPD).');
      return;
    }
    this.executar(
      () => this.auth.cadastrar({ ...this.cadastro }),
      (usuario) => {
        this.confirmacao.email = usuario.email;
        this.login.emailOuUserName = usuario.email;
        this.mensagem.set(`Conta criada! Enviamos um código de 6 dígitos para ${usuario.email}. Em desenvolvimento, o código aparece no log da API.`);
        this.aba.set('confirmar');
      },
    );
  }

  confirmar(): void {
    if (!this.confirmacao.email.trim() || !this.confirmacao.codigo.trim()) {
      this.erro.set('Informe o e-mail e o código recebido.');
      return;
    }
    this.executar(() => this.auth.confirmarEmail({ ...this.confirmacao }), () => {
      this.router.navigate(['/dashboard']);
    });
  }

  private executar<T>(acao: () => import('rxjs').Observable<T>, sucesso: (valor: T) => void): void {
    this.erro.set(null);
    this.mensagem.set(null);
    this.carregando.set(true);
    acao().subscribe({
      next: (valor) => {
        this.carregando.set(false);
        sucesso(valor);
      },
      error: (erro: HttpErrorResponse) => {
        this.carregando.set(false);
        this.erro.set(mensagemErro(erro));
      },
    });
  }
}
