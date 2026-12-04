import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { API, Job } from '../core';

@Component({
  selector: 'app-saved-jobs',
  imports: [RouterLink],
  template: `
    <h1>Saved jobs</h1>
    @for (job of jobs(); track job.id) {
      <div class="card">
        <div class="row">
          <div class="grow">
            <h2>{{ job.title }}</h2>
            <div class="muted">{{ job.companyName }} · {{ job.location }}{{ job.isRemote ? ' · Remote' : '' }} · {{ job.employmentType }}</div>
          </div>
          <button type="button" (click)="remove(job)">Remove</button>
        </div>
        <p>{{ job.description }}</p>
      </div>
    } @empty {
      <p class="muted">You have no saved jobs. <a routerLink="/jobs">Browse jobs</a> and press Save to keep them here. Jobs that close or expire are hidden.</p>
    }
  `,
})
export class SavedJobsPage implements OnInit {
  private http = inject(HttpClient);
  jobs = signal<Job[]>([]);

  ngOnInit() {
    this.http.get<Job[]>(`${API}/saved-jobs`).subscribe(j => this.jobs.set(j));
  }

  remove(job: Job) {
    this.http.delete(`${API}/jobs/${job.id}/save`).subscribe(() => this.jobs.update(list => list.filter(j => j.id !== job.id)));
  }
}
