import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { API, Company, Job } from '../core';

interface AdminStats { users: number; candidates: number; employers: number; jobs: number; applications: number }
interface AdminUser { id: string; fullName: string; email: string; isBlocked: boolean }

@Component({
  selector: 'app-admin',
  template: `
    <h1>Admin dashboard</h1>
    @if (stats(); as s) {
      <div class="row">
        @for (item of [['Users', s.users], ['Candidates', s.candidates], ['Employers', s.employers], ['Jobs', s.jobs], ['Applications', s.applications]]; track item[0]) {
          <div class="card grow"><div class="muted">{{ item[0] }}</div><strong style="font-size: 24px">{{ item[1] }}</strong></div>
        }
      </div>
    }

    <h2>Employers</h2>
    <div class="card">
      <table>
        <thead><tr><th>Company</th><th>City</th><th>Status</th><th></th></tr></thead>
        <tbody>
          @for (c of employers(); track c.id) {
            <tr>
              <td>{{ c.name }}</td><td>{{ c.city }}</td><td><span class="badge">{{ c.verification }}</span></td>
              <td class="row">
                @if (c.verification !== 'Verified') { <button type="button" (click)="verify(c, 'Verified')">Verify</button> }
                @if (c.verification !== 'Blocked') { <button class="danger" type="button" (click)="verify(c, 'Blocked')">Block</button> }
              </td>
            </tr>
          }
        </tbody>
      </table>
    </div>

    <h2>Jobs</h2>
    <div class="card">
      <table>
        <thead><tr><th>Title</th><th>Company</th><th>Status</th><th></th></tr></thead>
        <tbody>
          @for (j of jobs(); track j.id) {
            <tr>
              <td>{{ j.title }}</td><td>{{ j.companyName }}</td><td><span class="badge">{{ j.status }}</span></td>
              <td>@if (j.status !== 'Removed') { <button class="danger" type="button" (click)="removeJob(j)">Remove</button> }</td>
            </tr>
          }
        </tbody>
      </table>
    </div>

    <h2>Users</h2>
    <div class="card">
      <table>
        <thead><tr><th>Name</th><th>Email</th><th></th></tr></thead>
        <tbody>
          @for (u of users(); track u.id) {
            <tr>
              <td>{{ u.fullName }}</td><td>{{ u.email }}</td>
              <td><button type="button" (click)="setBlocked(u, !u.isBlocked)">{{ u.isBlocked ? 'Unblock' : 'Block' }}</button></td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
})
export class AdminPage implements OnInit {
  private http = inject(HttpClient);
  stats = signal<AdminStats | null>(null);
  employers = signal<Company[]>([]);
  jobs = signal<Job[]>([]);
  users = signal<AdminUser[]>([]);

  ngOnInit() { this.reload(); }

  reload() {
    this.http.get<AdminStats>(`${API}/admin/stats`).subscribe(s => this.stats.set(s));
    this.http.get<Company[]>(`${API}/admin/employers`).subscribe(e => this.employers.set(e));
    this.http.get<Job[]>(`${API}/admin/jobs`).subscribe(j => this.jobs.set(j));
    this.http.get<AdminUser[]>(`${API}/admin/users`).subscribe(u => this.users.set(u));
  }

  verify(c: Company, status: string) {
    this.http.post(`${API}/admin/employers/${c.id}/verification`, null, { params: { status } }).subscribe(() => this.reload());
  }

  removeJob(j: Job) { this.http.post(`${API}/admin/jobs/${j.id}/remove`, null).subscribe(() => this.reload()); }

  setBlocked(u: AdminUser, blocked: boolean) {
    this.http.post(`${API}/admin/users/${u.id}/block`, null, { params: { blocked } }).subscribe(() => this.reload());
  }
}
