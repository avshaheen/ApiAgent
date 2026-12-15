import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';

import { ToolsApi } from '../../core/api/tools-api';
import { Tool } from '../../core/models';
import { prettyJson } from '../../shared/json';

/** Every function the AI may call, with the description and parameter schema the AI receives. */
@Component({
  selector: 'app-tools-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page">
      <h2>Tools</h2>
      <p class="muted intro">
        These are sent to the AI with every question. The AI reads the <strong>name</strong>, the
        <strong>description</strong> and the <strong>parameters</strong> (a JSON schema made from the C# method by
        AIFunctionFactory) and decides by itself which ones to call.
      </p>

      <div class="grid">
        @for (tool of tools(); track tool.name) {
          <article class="card tool">
            <div class="top">
              <code class="name">{{ tool.name }}</code>
              <span class="badge">{{ tool.apiName }}</span>
            </div>
            <p>{{ tool.description }}</p>
            <details>
              <summary class="muted">Parameters (JSON schema)</summary>
              <pre>{{ prettyJson(tool.parameters) }}</pre>
            </details>
          </article>
        } @empty {
          <p class="muted"><span class="spinner"></span> Loading…</p>
        }
      </div>
    </div>
  `,
  styles: `
    .page {
      height: 100%;
      overflow-y: auto;
      padding: 1.5rem;
      max-width: 1100px;
      margin: 0 auto;
    }
    h2 {
      margin: 0 0 0.3rem;
    }
    .intro {
      margin: 0 0 1.25rem;
      line-height: 1.55;
    }
    .grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));
      gap: 0.9rem;
      align-items: start;
    }
    .tool {
      padding: 1rem;
    }
    .top {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 0.5rem;
    }
    .name {
      font-weight: 700;
      color: var(--primary);
    }
    p {
      margin: 0.5rem 0;
      font-size: 0.9rem;
    }
    summary {
      cursor: pointer;
      font-size: 0.82rem;
    }
    pre {
      margin: 0.4rem 0 0;
      padding: 0.6rem;
      border-radius: 6px;
      background: var(--surface-muted);
      font-size: 0.75rem;
      overflow: auto;
    }
  `,
})
export class ToolsPage {
  protected readonly tools = signal<Tool[]>([]);
  protected readonly prettyJson = prettyJson;

  constructor() {
    inject(ToolsApi)
      .list()
      .subscribe((list) => this.tools.set(list));
  }
}
