import { Routes } from '@angular/router';
import { authGuard } from './core/auth.guard';
import { ShellComponent } from './layout/shell.component';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Entrar • Alto Desempenho Concursos',
    loadComponent: () => import('./pages/auth/login.page').then((m) => m.LoginPage),
  },
  {
    path: '',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        title: 'Dashboard • Alto Desempenho Concursos',
        loadComponent: () => import('./pages/dashboard/dashboard.page').then((m) => m.DashboardPage),
      },
      {
        path: 'disciplinas',
        title: 'Disciplinas • Alto Desempenho Concursos',
        loadComponent: () => import('./pages/disciplinas/disciplinas.page').then((m) => m.DisciplinasPage),
      },
      {
        path: 'topicos',
        title: 'Tópicos • Alto Desempenho Concursos',
        loadComponent: () => import('./pages/topicos/topicos.page').then((m) => m.TopicosPage),
      },
      {
        path: 'raio-x',
        title: 'Raio X • Alto Desempenho Concursos',
        loadComponent: () => import('./pages/raio-x/raio-x.page').then((m) => m.RaioXPage),
      },
      {
        path: 'plano-estudo',
        title: 'Plano de estudo • Alto Desempenho Concursos',
        loadComponent: () => import('./pages/plano/plano.page').then((m) => m.PlanoPage),
      },
      {
        path: 'estrategias',
        title: 'Estratégias de questões • Alto Desempenho Concursos',
        loadComponent: () => import('./pages/estrategias/estrategias.page').then((m) => m.EstrategiasPage),
      },
      {
        path: 'controle-horas',
        title: 'Controle de horas • Alto Desempenho Concursos',
        loadComponent: () => import('./pages/horas/horas.page').then((m) => m.HorasPage),
      },
      {
        path: 'desempenho',
        title: 'Desempenho por tópico • Alto Desempenho Concursos',
        loadComponent: () => import('./pages/desempenho/desempenho.page').then((m) => m.DesempenhoPage),
      },
      {
        path: 'registros-aula',
        title: 'Registros de aula • Alto Desempenho Concursos',
        loadComponent: () => import('./pages/aulas/aulas.page').then((m) => m.AulasPage),
      },
      {
        path: 'simulados',
        title: 'Simulados • Alto Desempenho Concursos',
        loadComponent: () => import('./pages/simulados/simulados.page').then((m) => m.SimuladosPage),
      },
      {
        path: 'checklists',
        title: 'Checklists de revisão • Alto Desempenho Concursos',
        loadComponent: () => import('./pages/checklists/checklists.page').then((m) => m.ChecklistsPage),
      },
      {
        path: 'materiais',
        title: 'Materiais de estudo • Alto Desempenho Concursos',
        loadComponent: () => import('./pages/materiais/materiais.page').then((m) => m.MateriaisPage),
      },
      {
        path: 'progresso-pdfs',
        title: 'Progresso de PDFs • Alto Desempenho Concursos',
        loadComponent: () => import('./pages/progresso-pdfs/progresso-pdfs.page').then((m) => m.ProgressoPdfsPage),
      },
      {
        path: 'analises',
        title: 'Análises de matéria • Alto Desempenho Concursos',
        loadComponent: () => import('./pages/analises/analises.page').then((m) => m.AnalisesPage),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
