import type { Routes } from '@angular/router';

export const RUTAS_APP: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./pages/login/login.component').then((m) => m.LoginComponent),
  },
  {
    path: 'login',
    loadComponent: () => import('./pages/login/login.component').then((m) => m.LoginComponent),
  },
  {
    path: 'inicio/:usuario',
    loadComponent: () => import('./pages/shell/shell.component').then((m) => m.ShellComponent),
    children: [
      {
        path: '',
        loadComponent: () => import('./pages/inicio/inicio.component').then((m) => m.InicioComponent),
      },
      {
        path: 'socios',
        loadComponent: () => import('./pages/socios/socios.component').then((m) => m.SociosComponent),
      },
      {
        path: 'membresias',
        loadComponent: () => import('./pages/membresias/membresias.component').then((m) => m.MembresiasComponent),
      },
      {
        path: 'pagos',
        loadComponent: () => import('./pages/pagos/pagos.component').then((m) => m.PagosComponent),
      },
      {
        path: 'clases',
        loadComponent: () => import('./pages/clases/clases.component').then((m) => m.ClasesComponent),
      },
      {
        path: 'entrenadores',
        loadComponent: () => import('./pages/entrenadores/entrenadores.component').then((m) => m.EntrenadoresComponent),
      },
      {
        path: 'asistencia',
        loadComponent: () => import('./pages/asistencia/asistencia.component').then((m) => m.AsistenciaComponent),
      },
      {
        path: 'rutinas',
        loadComponent: () => import('./pages/rutinas/rutinas.component').then((m) => m.RutinasComponent),
      },
      {
        path: 'nutricion',
        loadComponent: () => import('./pages/nutricion/nutricion.component').then((m) => m.NutricionComponent),
      },
      {
        path: 'inventario',
        loadComponent: () => import('./pages/inventario/inventario.component').then((m) => m.InventarioComponent),
      },
      {
        path: 'bitacora',
        loadComponent: () => import('./pages/bitacora/bitacora.component').then((m) => m.BitacoraComponent),
      },
      { path: '**', redirectTo: '' },
    ],
  },
  { path: '**', redirectTo: '' },
];
