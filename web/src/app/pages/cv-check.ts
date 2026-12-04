import { HttpClient } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { API, errorText } from '../core';

interface CvCheckResult { keywordMatchPercent: number; matched: string[]; missing: string[]; disclaimer: string }

@Component({
  selector: 'app-cv-check',
  imports: [FormsModule],
  template: `
    <h1>CV checker</h1>
    <form class="card" (ngSubmit)="check()">
      <label for="cv">Paste your CV text</label>
      <textarea id="cv" name="cv" [(ngModel)]="cvText" required style="min-height: 160px"></textarea>
      <label for="jd">Paste the job description</label>
      <textarea id="jd" name="jd" [(ngModel)]="jobDescription" required style="min-height: 160px"></textarea>
      @if (error()) { <p class="error">{{ error() }}</p> }
      <p><button class="primary" type="submit">Check keyword match</button></p>
    </form>

    @if (result(); as r) {
      <div class="card">
        <h2>Keyword match: {{ r.keywordMatchPercent }}%</h2>
        <p><strong>Found in your CV:</strong> {{ r.matched.join(', ') || 'none' }}</p>
        <p><strong>Missing from your CV:</strong> {{ r.missing.join(', ') || 'none' }}</p>
        <p class="muted">{{ r.disclaimer }}</p>
      </div>
    }
  `,
})
export class CvCheckPage {
  private http = inject(HttpClient);
  cvText = '';
  jobDescription = '';
  result = signal<CvCheckResult | null>(null);
  error = signal('');

  check() {
    this.error.set('');
    this.http.post<CvCheckResult>(`${API}/cv-analysis`, { cvText: this.cvText, jobDescription: this.jobDescription })
      .subscribe({ next: r => this.result.set(r), error: e => this.error.set(errorText(e)) });
  }
}
