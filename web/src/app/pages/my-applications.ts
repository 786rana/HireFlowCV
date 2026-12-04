import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { API, Application } from '../core';

@Component({
  selector: 'app-my-applications',
  imports: [DatePipe],
  template: `
    <h1>My applications</h1>
    <div class="card">
      <table>
        <thead><tr><th>Job</th><th>Company</th><th>Applied</th><th>Status</th></tr></thead>
        <tbody>
          @for (a of applications(); track a.id) {
            <tr><td>{{ a.jobTitle }}</td><td>{{ a.companyName }}</td><td>{{ a.createdAt | date: 'yyyy-MM-dd' }}</td><td><span class="badge">{{ a.status }}</span></td></tr>
          } @empty {
            <tr><td colspan="4" class="muted">You have not applied to any jobs yet.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
})
export class MyApplicationsPage implements OnInit {
  private http = inject(HttpClient);
  applications = signal<Application[]>([]);

  ngOnInit() {
    this.http.get<Application[]>(`${API}/applications/my-applications`).subscribe(a => this.applications.set(a));
  }
}
