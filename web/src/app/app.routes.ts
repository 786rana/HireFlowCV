import { Routes } from '@angular/router';
import { roleGuard } from './core';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'jobs' },
  { path: 'login', loadComponent: () => import('./pages/auth').then(m => m.LoginPage) },
  { path: 'register', loadComponent: () => import('./pages/auth').then(m => m.RegisterPage) },
  { path: 'jobs', loadComponent: () => import('./pages/jobs').then(m => m.JobsPage) },
  {
    path: 'dashboard', canActivate: [roleGuard('Candidate')],
    loadComponent: () => import('./pages/dashboard').then(m => m.DashboardPage),
  },
  {
    path: 'resumes', canActivate: [roleGuard('Candidate')],
    loadComponent: () => import('./pages/resumes').then(m => m.ResumesPage),
  },
  {
    path: 'cv-check', canActivate: [roleGuard('Candidate')],
    loadComponent: () => import('./pages/cv-check').then(m => m.CvCheckPage),
  },
  {
    path: 'saved-jobs', canActivate: [roleGuard('Candidate')],
    loadComponent: () => import('./pages/saved-jobs').then(m => m.SavedJobsPage),
  },
  {
    path: 'applications', canActivate: [roleGuard('Candidate')],
    loadComponent: () => import('./pages/my-applications').then(m => m.MyApplicationsPage),
  },
  {
    path: 'employer', canActivate: [roleGuard('Employer')],
    loadComponent: () => import('./pages/employer').then(m => m.EmployerPage),
  },
  {
    path: 'admin', canActivate: [roleGuard('Admin')],
    loadComponent: () => import('./pages/admin').then(m => m.AdminPage),
  },
  { path: '**', redirectTo: 'jobs' },
];
