import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';

export const routes: Routes = [
	{ path: '', pathMatch: 'full', redirectTo: 'entrar' },
	{
		path: 'entrar',
		loadComponent: () => import('./features/autenticacao/login/login').then((module) => module.Login),
	},
	{
		path: 'criar-conta',
		loadComponent: () => import('./features/autenticacao/cadastro/cadastro').then((module) => module.Cadastro),
	},
	{
		path: 'confirmar-email',
		loadComponent: () => import('./features/autenticacao/confirmar-email').then((module) => module.ConfirmarEmail),
	},
	{
		path: 'recuperar-senha',
		loadComponent: () => import('./features/autenticacao/recuperar-senha').then((module) => module.RecuperarSenha),
	},
	{
		path: 'redefinir-senha',
		loadComponent: () => import('./features/autenticacao/redefinir-senha').then((module) => module.RedefinirSenha),
	},
	{
		path: '',
		canActivate: [authGuard],
		loadComponent: () => import('./layout/main-layout/main-layout').then((module) => module.MainLayout),
		children: [
			{
				path: 'home',
				loadComponent: () => import('./features/home/home').then((module) => module.Home),
			},
			{
				path: 'cardio',
				loadComponent: () => import('./features/cardio/cardio').then((module) => module.Cardio),
			},
			{
				path: 'cardio/:id',
				loadComponent: () => import('./features/cardio/cardio').then((module) => module.Cardio),
			},
			{
				path: 'medidas',
				loadComponent: () => import('./features/medidas/medidas').then((module) => module.Medidas),
			},
			{
				path: 'grupos-treino',
				loadComponent: () => import('./features/grupos-treino/grupos-treino').then((module) => module.GruposTreino),
			},
			{
				path: 'grupos-musculares',
				loadComponent: () => import('./features/grupos-musculares/grupos-musculares').then((module) => module.GruposMusculares),
			},
			{
				path: 'exercicios',
				loadComponent: () => import('./features/exercicios/exercicios').then((module) => module.Exercicios),
			},
			{
				path: 'grupos-treino/:groupId/treinos',
				loadComponent: () => import('./features/treinos/treinos').then((module) => module.Treinos),
			},
			{
				path: 'treinos/:workoutId',
				loadComponent: () => import('./features/treinos/detalhes-treino').then((module) => module.DetalhesTreino),
			},
			{
				path: 'execucao/:executionId/:planId',
				loadComponent: () => import('./features/execucao-treino/execucao-treino').then((module) => module.ExecucaoTreino),
			},
			{
				path: 'execucao/:executionId',
				loadComponent: () => import('./features/execucao-treino/execucao-treino').then((module) => module.ExecucaoTreino),
			},
		],
	},
	{ path: '**', redirectTo: 'entrar' },
];
