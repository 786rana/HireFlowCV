import { HttpClient, HttpInterceptorFn } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { tap } from 'rxjs';

export const API = 'http://localhost:5220/api/v1';

export type Role = 'Candidate' | 'Employer' | 'Admin';
export interface Session { token: string; role: Role; fullName: string; userId: string }

export interface Resume {
  id?: string; title: string; fullName: string; email: string; phone: string; city: string; summary: string;
  educations: { institution: string; degree: string; startYear: string; endYear: string }[];
  experiences: { company: string; role: string; startDate: string; endDate: string; description: string }[];
  skills: string[];
  updatedAt?: string;
}
export interface Job {
  id: string; title: string; description: string; location: string; isRemote: boolean; employmentType: string;
  minExperienceYears: number; salaryMin?: number; salaryMax?: number; status: string; companyName: string; createdAt: string;
}
export interface Paged<T> { items: T[]; total: number; page: number; pageSize: number }
export interface Application { id: string; jobId: string; jobTitle: string; companyName: string; candidateName: string; status: string; createdAt: string }
export interface Company { id: string; name: string; description: string; website: string; city: string; verification: string }

export const APPLICATION_STATUSES = ['Applied', 'UnderReview', 'Shortlisted', 'Interview', 'Rejected', 'Hired'];

const STORAGE_KEY = 'hireflow.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private http = inject(HttpClient);
  private router = inject(Router);
  readonly session = signal<Session | null>(JSON.parse(localStorage.getItem(STORAGE_KEY) ?? 'null'));
  readonly role = computed(() => this.session()?.role ?? null);

  login(email: string, password: string) {
    return this.http.post<Session>(`${API}/auth/login`, { email, password }).pipe(tap(s => this.store(s)));
  }

  register(body: { fullName: string; email: string; password: string; role: Role; companyName?: string }) {
    return this.http.post<Session>(`${API}/auth/register`, body).pipe(tap(s => this.store(s)));
  }

  logout() {
    localStorage.removeItem(STORAGE_KEY);
    this.session.set(null);
    this.router.navigateByUrl('/login');
  }

  homeFor(role: Role) {
    return role === 'Candidate' ? '/dashboard' : role === 'Employer' ? '/employer' : '/admin';
  }

  private store(s: Session) {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(s));
    this.session.set(s);
    this.router.navigateByUrl(this.homeFor(s.role));
  }
}

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = inject(AuthService).session()?.token;
  return next(token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req);
};

export const roleGuard = (role: Role): CanActivateFn => () => {
  const auth = inject(AuthService);
  return auth.role() === role ? true : inject(Router).parseUrl('/login');
};

export function errorText(e: any): string {
  const body = e?.error;
  if (typeof body === 'string' && body) return body;
  if (Array.isArray(body)) return body.join(' ');
  return body?.title ?? 'Something went wrong. Please try again.';
}
