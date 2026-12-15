import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { ToolCall } from '../../core/models';
import { prettyJson } from '../../shared/json';

/**
 * Shows the "steps" of an answer: every tool the agent called, with the arguments the AI chose
 * and the data the external API returned. Uses <details> so it is closed until clicked.
 */
@Component({
  selector: 'app-tool-steps',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <details class="steps">
      <summary>
        Used {{ calls().length }} tool{{ calls().length === 1 ? '' : 's' }}:
        @for (call of calls(); track $index) {
          <span class="chip" [class.failed]="call.failed">{{ call.toolName }}</span>
        }
      </summary>

      @for (call of calls(); track $index) {
        <div class="step">
          <div class="step-title">
            <span class="number">{{ $index + 1 }}</span>
            <code>{{ call.toolName }}</code>
            @if (call.failed) {
              <span class="badge badge-failed">error</span>
            }
          </div>
          <div class="label">The AI asked for</div>
          <pre>{{ prettyJson(call.arguments) }}</pre>
          <div class="label">The API returned</div>
          <pre>{{ prettyJson(call.result) }}</pre>
        </div>
      }
    </details>
  `,
  styles: `
    .steps {
      margin-top: 0.4rem;
      font-size: 0.82rem;
      max-width: 100%;
    }
    summary {
      cursor: pointer;
      color: var(--text-muted);
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 0.3rem;
    }
    .chip {
      font-family: ui-monospace, Consolas, monospace;
      font-size: 0.75rem;
      padding: 0.1rem 0.45rem;
      border-radius: 999px;
      background: var(--primary-soft);
      color: var(--primary);
    }
    .chip.failed {
      background: var(--danger-soft);
      color: var(--danger);
    }
    .step {
      margin-top: 0.6rem;
      padding: 0.6rem 0.7rem;
      border: 1px solid var(--border);
      border-radius: var(--radius-sm);
      background: var(--surface);
    }
    .step-title {
      display: flex;
      align-items: center;
      gap: 0.45rem;
      margin-bottom: 0.3rem;
    }
    .number {
      display: inline-grid;
      place-items: center;
      width: 1.3rem;
      height: 1.3rem;
      border-radius: 50%;
      background: var(--surface-muted);
      font-size: 0.72rem;
      font-weight: 700;
    }
    .label {
      margin-top: 0.35rem;
      font-weight: 600;
      color: var(--text-muted);
      font-size: 0.75rem;
    }
    pre {
      margin: 0.2rem 0 0;
      padding: 0.5rem 0.6rem;
      max-height: 220px;
      overflow: auto;
      border-radius: 6px;
      background: var(--surface-muted);
      font-size: 0.75rem;
      white-space: pre-wrap;
      overflow-wrap: anywhere;
    }
  `,
})
export class ToolSteps {
  readonly calls = input.required<ToolCall[]>();
  protected readonly prettyJson = prettyJson;
}
