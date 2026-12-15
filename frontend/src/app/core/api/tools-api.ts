import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { Tool } from '../models';

/** Calls ToolsController. */
@Injectable({ providedIn: 'root' })
export class ToolsApi {
  private readonly http = inject(HttpClient);

  list(): Observable<Tool[]> {
    return this.http.get<Tool[]>('/api/tools');
  }
}
