import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { API, APPLICATION_STATUSES, Application, Company, Job, errorText } from '../core';

const blankJob = () => ({
  title: '', description: '', location: '', isRemote: false, employmentType: 'FullTime',
  minExperienceYears: 0, salaryMin: null as number | null, salaryMax: null as number | null,
});

@Component({
  selector: 'app-employer',
  imports: [FormsModule, DatePipe],
  template: `
    <h1>Employer dashboard</h1>

    @if (company(); as c) {
      <div class="card">
        <h2>{{ c.name }} <span class="badge">{{ c.verification }}</span></h2>
        @if (c.verification === 'Pending') {
          <p class="muted">Your company is awaiting verification. Jobs you publish are reviewed and go live once it is verified.</p>
        }
        @if (c.verification === 'Blocked') { <p class="error">Your company is blocked. Contact support.</p> }
      </div>
    }

    <h2>Post a job</h2>
    <form class="card" (ngSubmit)="createJob()">
      <div class="row">
        <div class="grow"><label for="title">Title</label><input id="title" name="title" [(ngModel)]="job.title" required /></div>
        <div class="grow"><label for="location">Location</label><input id="location" name="location" [(ngModel)]="job.location" required /></div>
        <div class="grow">
          <label for="type">Type</label>
          <select id="type" name="type" [(ngModel)]="job.employmentType">
            <option value="FullTime">Full time</option><option value="PartTime">Part time</option>
            <option value="Contract">Contract</option><option value="Internship">Internship</option>
          </select>
        </div>
      </div>
      <div class="row">
        <div class="grow"><label for="exp">Min experience (years)</label><input id="exp" name="exp" type="number" min="0" [(ngModel)]="job.minExperienceYears" /></div>
        <div class="grow"><label for="smin">Salary from</label><input id="smin" name="smin" type="number" min="0" [(ngModel)]="job.salaryMin" /></div>
        <div class="grow"><label for="smax">Salary to</label><input id="smax" name="smax" type="number" min="0" [(ngModel)]="job.salaryMax" /></div>
        <label><input name="remote" type="checkbox" [(ngModel)]="job.isRemote" style="width: auto" /> Remote</label>
      </div>
      <label for="description">Description</label>
      <textarea id="description" name="description" [(ngModel)]="job.description" required></textarea>
      @if (error()) { <p class="error">{{ error() }}</p> }
      <p><button class="primary" type="submit">Save draft</button></p>
    </form>

    <h2>My jobs</h2>
    <div class="card">
      <table>
        <thead><tr><th>Title</th><th>Location</th><th>Status</th><th></th></tr></thead>
        <tbody>
          @for (j of jobs(); track j.id) {
            <tr>
              <td>{{ j.title }}</td><td>{{ j.location }}</td><td><span class="badge">{{ j.status }}</span></td>
              <td class="row">
                @if (j.status === 'Draft' || j.status === 'Closed') { <button type="button" (click)="publish(j)">Publish</button> }
                @if (j.status === 'Live' || j.status === 'PendingReview') { <button type="button" (click)="close(j)">Close</button> }
              </td>
            </tr>
          } @empty {
            <tr><td colspan="4" class="muted">No jobs yet.</td></tr>
          }
        </tbody>
      </table>
    </div>

    <h2>Applications</h2>
    <div class="card">
      <table>
        <thead><tr><th>Candidate</th><th>Job</th><th>Applied</th><th>Status</th><th></th></tr></thead>
        <tbody>
          @for (a of applications(); track a.id) {
            <tr>
              <td>{{ a.candidateName }}</td><td>{{ a.jobTitle }}</td><td>{{ a.createdAt | date: 'yyyy-MM-dd' }}</td>
              <td>
                <select [attr.aria-label]="'Status for ' + a.candidateName" [ngModel]="a.status" (ngModelChange)="setStatus(a, $event)" [name]="'st' + a.id">
                  @for (s of statuses; track s) { <option [value]="s">{{ s }}</option> }
                </select>
              </td>
              <td><button type="button" (click)="viewResume(a)">View CV</button></td>
            </tr>
          } @empty {
            <tr><td colspan="5" class="muted">No applications yet.</td></tr>
          }
        </tbody>
      </table>
    </div>

    @if (viewing(); as r) {
      <div class="card">
        <div class="row"><h2 class="grow">{{ r.fullName }} — {{ r.title }}</h2><button type="button" (click)="viewing.set(null)">Close</button></div>
        <p class="muted">{{ r.email }} {{ r.phone }} {{ r.city }}</p>
        <p>{{ r.summary }}</p>
        @for (x of r.experiences; track $index) { <p><strong>{{ x.role }}</strong>, {{ x.company }} ({{ x.startDate }} – {{ x.endDate }})<br />{{ x.description }}</p> }
        @for (x of r.educations; track $index) { <p><strong>{{ x.degree }}</strong>, {{ x.institution }}</p> }
        <p><strong>Skills:</strong> {{ r.skills.join(', ') }}</p>
      </div>
    }
  `,
})
export class EmployerPage implements OnInit {
  private http = inject(HttpClient);
  statuses = APPLICATION_STATUSES;
  company = signal<Company | null>(null);
  jobs = signal<Job[]>([]);
  applications = signal<Application[]>([]);
  viewing = signal<any>(null);
  error = signal('');
  job = blankJob();

  ngOnInit() {
    this.http.get<Company>(`${API}/employer/company`).subscribe(c => this.company.set(c));
    this.reload();
  }

  reload() {
    this.http.get<Job[]>(`${API}/employer/jobs`).subscribe(j => this.jobs.set(j));
    this.http.get<Application[]>(`${API}/employer/applications`).subscribe(a => this.applications.set(a));
  }

  createJob() {
    this.error.set('');
    this.http.post(`${API}/employer/jobs`, this.job).subscribe({
      next: () => { this.job = blankJob(); this.reload(); },
      error: e => this.error.set(errorText(e)),
    });
  }

  publish(j: Job) { this.http.post(`${API}/employer/jobs/${j.id}/publish`, null).subscribe(() => this.reload()); }
  close(j: Job) { this.http.post(`${API}/employer/jobs/${j.id}/close`, null).subscribe(() => this.reload()); }

  setStatus(a: Application, status: string) {
    this.http.put(`${API}/employer/applications/${a.id}/status`, { status }).subscribe(() => this.reload());
  }

  viewResume(a: Application) {
    this.http.get(`${API}/employer/applications/${a.id}/resume`).subscribe(r => this.viewing.set(r));
  }
}
