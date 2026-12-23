import { HttpClient } from '@angular/common/http';
import { Component, inject, input, linkedSignal, output, signal } from '@angular/core';
import { API, errorText } from '../core';

@Component({
  selector: 'app-ai-suggest',
  template: `
    <div class="row">
      <button type="button" [disabled]="busy() || !text().trim()" (click)="suggest()">
        {{ busy() ? 'Writing…' : 'Improve with AI' }}
      </button>
      <span class="muted">Sends this text to OpenAI.</span>
    </div>
    @if (error()) { <p class="error">{{ error() }}</p> }
    @if (suggestion()) {
      <div class="card">
        <p style="white-space: pre-line">{{ suggestion() }}</p>
        <div class="row">
          <button class="primary" type="button" (click)="byAccept.emit(suggestion())">Use this</button>
          <button type="button" (click)="suggestion.set('')">Discard</button>
        </div>
      </div>
    }
  `,
})
export class AiSuggest {
  private http = inject(HttpClient);
  readonly section = input.required<'Summary' | 'Experience'>();
  readonly text = input.required<string>();
  readonly jobTitle = input<string>();
  readonly byAccept = output<string>();
  readonly busy = signal(false);
  // Both clear when the text changes, so nothing stale is offered for it.
  readonly suggestion = linkedSignal({ source: this.text, computation: () => '' });
  readonly error = linkedSignal({ source: this.text, computation: () => '' });

  suggest() {
    const text = this.text();
    this.busy.set(true);
    this.error.set('');
    this.http.post<{ suggestion: string }>(`${API}/resume-assistant`, { section: this.section(), text, jobTitle: this.jobTitle() })
      .subscribe({
        next: r => {
          this.busy.set(false);
          if (text === this.text()) this.suggestion.set(r.suggestion);
        },
        error: e => {
          this.busy.set(false);
          this.error.set(errorText(e));
        },
      });
  }
}
