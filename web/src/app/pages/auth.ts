import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService, Role, errorText } from '../core';

@Component({
  selector: 'app-login',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="card" style="max-width: 420px; margin: 40px auto">
      <h1>Log in</h1>
      <form (ngSubmit)="submit()">
        <label for="email">Email</label>
        <input id="email" name="email" type="email" [(ngModel)]="email" required autocomplete="username" />
        <label for="password">Password</label>
        <input id="password" name="password" type="password" [(ngModel)]="password" required autocomplete="current-password" />
        @if (error()) { <p class="error">{{ error() }}</p> }
        <p><button class="primary" type="submit" [disabled]="busy()">Log in</button></p>
      </form>
      <p class="muted">No account? <a routerLink="/register">Sign up</a></p>
    </div>
  `,
})
export class LoginPage {
  private auth = inject(AuthService);
  email = '';
  password = '';
  error = signal('');
  busy = signal(false);

  submit() {
    this.busy.set(true);
    this.error.set('');
    this.auth.login(this.email, this.password).subscribe({
      error: e => { this.error.set(errorText(e)); this.busy.set(false); },
    });
  }
}

@Component({
  selector: 'app-register',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="card" style="max-width: 420px; margin: 40px auto">
      <h1>Create your account</h1>
      <form (ngSubmit)="submit()">
        <label for="role">I am a</label>
        <select id="role" name="role" [(ngModel)]="role">
          <option value="Candidate">Job seeker</option>
          <option value="Employer">Employer</option>
        </select>
        <label for="fullName">Full name</label>
        <input id="fullName" name="fullName" [(ngModel)]="fullName" required />
        @if (role === 'Employer') {
          <label for="companyName">Company name</label>
          <input id="companyName" name="companyName" [(ngModel)]="companyName" required />
        }
        <label for="email">Email</label>
        <input id="email" name="email" type="email" [(ngModel)]="email" required autocomplete="username" />
        <label for="password">Password (8+ characters, mixed case, digit, symbol)</label>
        <input id="password" name="password" type="password" [(ngModel)]="password" required minlength="8" autocomplete="new-password" />
        @if (error()) { <p class="error">{{ error() }}</p> }
        <p><button class="primary" type="submit" [disabled]="busy()">Sign up</button></p>
      </form>
      <p class="muted">Already registered? <a routerLink="/login">Log in</a></p>
    </div>
  `,
})
export class RegisterPage {
  private auth = inject(AuthService);
  role: Role = 'Candidate';
  fullName = '';
  companyName = '';
  email = '';
  password = '';
  error = signal('');
  busy = signal(false);

  submit() {
    this.busy.set(true);
    this.error.set('');
    this.auth.register({
      fullName: this.fullName, email: this.email, password: this.password, role: this.role,
      companyName: this.role === 'Employer' ? this.companyName : undefined,
    }).subscribe({
      error: e => { this.error.set(errorText(e)); this.busy.set(false); },
    });
  }
}
