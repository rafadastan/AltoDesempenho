import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth.service';

interface ItemNav {
  rota: string;
  rotulo: string;
  icone: string;
}

interface GrupoNav {
  rotulo: string;
  itens: ItemNav[];
}

@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './shell.component.html',
})
export class ShellComponent {
  private readonly auth = inject(AuthService);
  readonly usuario = this.auth.usuario;

  readonly grupos: GrupoNav[] = [
    {
      rotulo: 'Visão geral',
      itens: [{ rota: '/dashboard', rotulo: 'Dashboard', icone: '◈' }],
    },
    {
      rotulo: 'Conteúdo',
      itens: [
        { rota: '/disciplinas', rotulo: 'Disciplinas', icone: '▤' },
        { rota: '/topicos', rotulo: 'Tópicos', icone: '≡' },
        { rota: '/raio-x', rotulo: 'Raio X', icone: '◎' },
      ],
    },
    {
      rotulo: 'Planejamento',
      itens: [
        { rota: '/plano-estudo', rotulo: 'Plano de estudo', icone: '▦' },
        { rota: '/estrategias', rotulo: 'Estratégias', icone: '◈' },
      ],
    },
    {
      rotulo: 'Acompanhamento',
      itens: [
        { rota: '/controle-horas', rotulo: 'Controle de horas', icone: '◷' },
        { rota: '/desempenho', rotulo: 'Desempenho', icone: '↗' },
        { rota: '/registros-aula', rotulo: 'Registros de aula', icone: '▶' },
      ],
    },
    {
      rotulo: 'Avaliação',
      itens: [
        { rota: '/simulados', rotulo: 'Simulados', icone: '✓' },
        { rota: '/checklists', rotulo: 'Checklists', icone: '☰' },
      ],
    },
    {
      rotulo: 'Materiais',
      itens: [
        { rota: '/materiais', rotulo: 'Materiais', icone: '▣' },
        { rota: '/progresso-pdfs', rotulo: 'Progresso PDFs', icone: '◫' },
        { rota: '/analises', rotulo: 'Análises', icone: '✎' },
      ],
    },
  ];

  iniciais(): string {
    const nome = this.usuario()?.nome ?? 'Usuário';
    return nome
      .split(' ')
      .filter(Boolean)
      .slice(0, 2)
      .map((p) => p[0]?.toUpperCase())
      .join('');
  }

  sair(): void {
    this.auth.logout();
  }
}
