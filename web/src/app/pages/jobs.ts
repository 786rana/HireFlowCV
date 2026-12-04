import { HttpClient, HttpParams } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { API, AuthService, Job, Paged, Resume, errorText } from '../core';

@Component({
  selector: 'app-jobs',
  imports: [FormsModule, RouterLink],
  template: `
    <h1>Find a job</h1>
    <form class="card row" (ngSubmit)="search(1)">
      <div class="grow"><label for="q">Job title</label><input id="q" name="q" [(ngModel)]="q" /></div>
      <div class="grow"><label for="location">Location</label><input id="location" name="location" [(ngModel)]="location" /></div>
      <div class="grow">
        <label for="type">Type</label>
        <select id="type" name="type" [(ngModel)]="type">
          <option value="">Any</option>
          <option value="FullTime">Full time</option>
          <option value="PartTime">Part time</option>
          <option value="Contract">Contract</option>
          <option value="Internship">Internship</option>
        </select>
      </div>
      <div class="grow"><label for="exp">Max experience (years)</label><input id="exp" name="exp" type="number" min="0" [(ngModel)]="maxExperience" /></div>
      <div class="grow"><label for="salary">Min salary</label><input id="salary" name="salary" type="number" min="0" [(ngModel)]="minSalary" /></div>
      <div><label><input name="remote" type="checkbox" [(ngModel)]="remote" style="width: auto" /> Remote only</label></div>
      <button class="primary" type="submit">Search</button>
    </form>

    @if (message()) { <p [class]="messageIsError() ? 'error' : 'ok'">{{ message() }}</p> }

    @for (job of result().items; track job.id) {
      <div class="card">
        <div class="row">
          <div class="grow">
            <h2>{{ job.title }}</h2>
            <div class="muted">{{ job.companyName }} · {{ job.location }}{{ job.isRemote ? ' · Remote' : '' }} · {{ job.employmentType }} · {{ job.minExperienceYears }}+ yrs</div>
          </div>
          @if (job.salaryMin || job.salaryMax) { <span class="badge">{{ job.salaryMin ?? '' }} – {{ job.salaryMax ?? '' }}</span> }
        </div>
        <p>{{ job.description }}</p>
        @if (auth.role() === 'Candidate') {
          <div class="row">
            <select [attr.aria-label]="'CV for ' + job.title" [ngModel]="chosenResume()" (ngModelChange)="chosenResume.set($event)" name="resume-{{ job.id }}">
              @for (r of resumes(); track r.id) { <option [value]="r.id">{{ r.title }}</option> }
            </select>
            <button class="primary" type="button" (click)="apply(job)" [disabled]="!chosenResume()">Apply</button>
            <button type="button" (click)="toggleSave(job)" [attr.aria-pressed]="savedIds().has(job.id)">{{ savedIds().has(job.id) ? 'Saved' : 'Save' }}</button>
          </div>
          @if (!resumes().length) { <p class="muted">Create a CV first under <a routerLink="/resumes">My CVs</a> to apply.</p> }
        } @else if (!auth.session()) {
          <p class="muted"><a routerLink="/login">Log in</a> as a job seeker to apply.</p>
        }
      </div>
    } @empty {
      <p class="muted">No jobs match your search.</p>
    }

    @if (result().total > result().pageSize) {
      <div class="row">
        <button type="button" (click)="search(result().page - 1)" [disabled]="result().page <= 1">Previous</button>
        <span class="muted">Page {{ result().page }} of {{ pages() }}</span>
        <button type="button" (click)="search(result().page + 1)" [disabled]="result().page >= pages()">Next</button>
      </div>
    }
  `,
})
export class JobsPage implements OnInit {
  private http = inject(HttpClient);
  protected auth = inject(AuthService);
  q = ''; location = ''; type = ''; remote = false;
  maxExperience: number | null = null;
  minSalary: number | null = null;
  result = signal<Paged<Job>>({ items: [], total: 0, page: 1, pageSize: 20 });
  resumes = signal<Resume[]>([]);
  savedIds = signal<Set<string>>(new Set());
  chosenResume = signal('');
  message = signal('');
  messageIsError = signal(false);

  pages = () => Math.ceil(this.result().total / this.result().pageSize);

  ngOnInit() {
    this.search(1);
    if (this.auth.role() === 'Candidate') {
      this.http.get<Resume[]>(`${API}/resumes`).subscribe(r => {
        this.resumes.set(r);
        this.chosenResume.set(r[0]?.id ?? '');
      });
      this.http.get<Job[]>(`${API}/saved-jobs`).subscribe(j => this.savedIds.set(new Set(j.map(x => x.id))));
    }
  }

  search(page: number) {
    let params = new HttpParams().set('page', page);
    if (this.q) params = params.set('q', this.q);
    if (this.location) params = params.set('location', this.location);
    if (this.type) params = params.set('type', this.type);
    if (this.remote) params = params.set('remote', true);
    if (this.maxExperience !== null) params = params.set('maxExperience', this.maxExperience);
    if (this.minSalary !== null) params = params.set('minSalary', this.minSalary);
    this.http.get<Paged<Job>>(`${API}/jobs`, { params }).subscribe(r => this.result.set(r));
  }

  toggleSave(job: Job) {
    const saved = this.savedIds().has(job.id);
    const request = saved ? this.http.delete(`${API}/jobs/${job.id}/save`) : this.http.post(`${API}/jobs/${job.id}/save`, null);
    request.subscribe({
      next: () => this.savedIds.update(ids => {
        const next = new Set(ids);
        if (saved) next.delete(job.id); else next.add(job.id);
        return next;
      }),
      error: e => { this.messageIsError.set(true); this.message.set(errorText(e)); },
    });
  }

  apply(job: Job) {
    this.http.post(`${API}/jobs/${job.id}/apply`, { resumeId: this.chosenResume() }).subscribe({
      next: () => { this.messageIsError.set(false); this.message.set(`Applied to ${job.title}.`); },
      error: e => { this.messageIsError.set(true); this.message.set(errorText(e)); },
    });
  }
}
