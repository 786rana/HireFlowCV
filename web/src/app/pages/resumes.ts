import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { API, Resume, errorText } from '../core';

const blankResume = (): Resume => ({
  title: 'My CV', fullName: '', email: '', phone: '', city: '', summary: '',
  educations: [], experiences: [], skills: [],
});

@Component({
  selector: 'app-resumes',
  imports: [FormsModule],
  template: `
    <h1>My CVs</h1>
    @if (!editing()) {
      <p><button class="primary" type="button" (click)="edit(blankResume())">New CV</button></p>
      @for (r of resumes(); track r.id) {
        <div class="card row">
          <div class="grow"><strong>{{ r.title }}</strong><div class="muted">{{ r.fullName }} · {{ r.skills.length }} skills</div></div>
          <button type="button" (click)="edit(r)">Edit</button>
          <button type="button" (click)="print(r)">Print / save as PDF</button>
          <button class="danger" type="button" (click)="remove(r)">Delete</button>
        </div>
      } @empty {
        <p class="muted">You have no CVs yet.</p>
      }
    } @else {
      @if (editing(); as r) {
        <form class="card" (ngSubmit)="save()">
          <label for="title">CV name</label><input id="title" name="title" [(ngModel)]="r.title" required />
          <div class="row">
            <div class="grow"><label for="fullName">Full name</label><input id="fullName" name="fullName" [(ngModel)]="r.fullName" required /></div>
            <div class="grow"><label for="email">Email</label><input id="email" name="email" type="email" [(ngModel)]="r.email" required /></div>
            <div class="grow"><label for="phone">Phone</label><input id="phone" name="phone" [(ngModel)]="r.phone" /></div>
            <div class="grow"><label for="city">City</label><input id="city" name="city" [(ngModel)]="r.city" /></div>
          </div>
          <label for="summary">Professional summary</label>
          <textarea id="summary" name="summary" [(ngModel)]="r.summary"></textarea>

          <h2 style="margin-top: 16px">Experience</h2>
          @for (x of r.experiences; track $index) {
            <div class="card">
              <div class="row">
                <div class="grow"><label>Company<input [name]="'xc' + $index" [(ngModel)]="x.company" /></label></div>
                <div class="grow"><label>Role<input [name]="'xr' + $index" [(ngModel)]="x.role" /></label></div>
                <div class="grow"><label>From<input [name]="'xs' + $index" [(ngModel)]="x.startDate" placeholder="2022-01" /></label></div>
                <div class="grow"><label>To<input [name]="'xe' + $index" [(ngModel)]="x.endDate" placeholder="Present" /></label></div>
              </div>
              <label>What you did<textarea [name]="'xd' + $index" [(ngModel)]="x.description"></textarea></label>
              <button class="danger" type="button" (click)="r.experiences.splice($index, 1)">Remove</button>
            </div>
          }
          <button type="button" (click)="r.experiences.push({ company: '', role: '', startDate: '', endDate: '', description: '' })">Add experience</button>

          <h2 style="margin-top: 16px">Education</h2>
          @for (x of r.educations; track $index) {
            <div class="card row">
              <div class="grow"><label>Institution<input [name]="'ei' + $index" [(ngModel)]="x.institution" /></label></div>
              <div class="grow"><label>Degree<input [name]="'ed' + $index" [(ngModel)]="x.degree" /></label></div>
              <div class="grow"><label>From<input [name]="'es' + $index" [(ngModel)]="x.startYear" /></label></div>
              <div class="grow"><label>To<input [name]="'ee' + $index" [(ngModel)]="x.endYear" /></label></div>
              <button class="danger" type="button" (click)="r.educations.splice($index, 1)">Remove</button>
            </div>
          }
          <button type="button" (click)="r.educations.push({ institution: '', degree: '', startYear: '', endYear: '' })">Add education</button>

          <label for="skills" style="margin-top: 16px">Skills (comma separated)</label>
          <input id="skills" name="skills" [ngModel]="r.skills.join(', ')" (ngModelChange)="setSkills(r, $event)" />

          @if (error()) { <p class="error">{{ error() }}</p> }
          <p class="row">
            <button class="primary" type="submit">Save CV</button>
            <button type="button" (click)="editing.set(null)">Cancel</button>
          </p>
        </form>
      }
    }
  `,
})
export class ResumesPage implements OnInit {
  private http = inject(HttpClient);
  resumes = signal<Resume[]>([]);
  editing = signal<Resume | null>(null);
  error = signal('');
  protected blankResume = blankResume;

  ngOnInit() { this.load(); }

  load() { this.http.get<Resume[]>(`${API}/resumes`).subscribe(r => this.resumes.set(r)); }

  edit(r: Resume) {
    this.error.set('');
    this.editing.set(structuredClone(r));
  }

  setSkills(r: Resume, value: string) {
    r.skills = value.split(',').map(s => s.trim()).filter(Boolean);
  }

  save() {
    const r = this.editing()!;
    const request = r.id ? this.http.put(`${API}/resumes/${r.id}`, r) : this.http.post(`${API}/resumes`, r);
    request.subscribe({
      next: () => { this.editing.set(null); this.load(); },
      error: e => this.error.set(errorText(e)),
    });
  }

  remove(r: Resume) {
    if (confirm(`Delete "${r.title}"? This cannot be undone.`))
      this.http.delete(`${API}/resumes/${r.id}`).subscribe(() => this.load());
  }

  print(r: Resume) {
    const esc = (s: string) => s.replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]!));
    const html = `<!doctype html><title>${esc(r.title)}</title>
      <style>body{font-family:Arial,sans-serif;max-width:700px;margin:30px auto;color:#111}h1{margin:0}h2{border-bottom:1px solid #999;margin-top:22px}</style>
      <h1>${esc(r.fullName)}</h1><div>${esc([r.email, r.phone, r.city].filter(Boolean).join(' · '))}</div>
      ${r.summary ? `<h2>Summary</h2><p>${esc(r.summary)}</p>` : ''}
      ${r.experiences.length ? '<h2>Experience</h2>' + r.experiences.map(x => `<p><strong>${esc(x.role)}</strong>, ${esc(x.company)} (${esc(x.startDate)} – ${esc(x.endDate)})<br>${esc(x.description)}</p>`).join('') : ''}
      ${r.educations.length ? '<h2>Education</h2>' + r.educations.map(x => `<p><strong>${esc(x.degree)}</strong>, ${esc(x.institution)} (${esc(x.startYear)} – ${esc(x.endYear)})</p>`).join('') : ''}
      ${r.skills.length ? `<h2>Skills</h2><p>${r.skills.map(esc).join(', ')}</p>` : ''}`;
    const w = window.open('', '_blank');
    if (!w) return;
    w.document.write(html);
    w.document.close();
    w.print();
  }
}
