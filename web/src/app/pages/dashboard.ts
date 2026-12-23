import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { API, Application, Resume, errorText } from '../core';
import { average, completeness, resumeSections, shortlistRate } from './dashboard.helper';

@Component({
  selector: 'app-dashboard',
  imports: [DatePipe, RouterLink],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss',
})
export class DashboardPage {
  private readonly resumes = signal<Resume[]>([]);
  private readonly applications = signal<Application[]>([]);
  readonly loaded = signal(false);
  readonly error = signal('');

  // The API returns CVs newest first.
  readonly scored = computed(() => this.resumes().map(r => ({ ...r, score: completeness(r) })));
  readonly latest = computed(() => this.scored().at(0));
  readonly sections = computed(() => {
    const latest = this.latest();
    return latest ? resumeSections(latest) : [];
  });
  readonly stats = computed(() => this.buildStats());

  constructor() {
    const http = inject(HttpClient);
    forkJoin([
      http.get<Resume[]>(`${API}/resumes`),
      http.get<Application[]>(`${API}/applications/my-applications`),
    ]).pipe(takeUntilDestroyed()).subscribe({
      next: ([resumes, applications]) => {
        this.resumes.set(resumes);
        this.applications.set(applications);
        this.loaded.set(true);
      },
      error: e => this.error.set(errorText(e)),
    });
  }

  private buildStats() {
    return [
      { label: 'Resumes created', value: `${this.resumes().length}`, note: 'Total resumes' },
      { label: 'Average completeness', value: `${average(this.scored().map(r => r.score))}%`, note: 'Across all resumes' },
      { label: 'Applications', value: `${this.applications().length}`, note: 'Sent so far' },
      { label: 'Shortlisting rate', value: `${shortlistRate(this.applications())}%`, note: 'Of your applications' },
    ];
  }
}
