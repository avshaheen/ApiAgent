import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { AskQuestionResult, Conversation, ConversationDetail } from '../models';

/** Calls ConversationsController. */
@Injectable({ providedIn: 'root' })
export class ConversationsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/conversations';

  list(): Observable<Conversation[]> {
    return this.http.get<Conversation[]>(this.baseUrl);
  }

  get(id: string): Observable<ConversationDetail> {
    return this.http.get<ConversationDetail>(`${this.baseUrl}/${id}`);
  }

  create(): Observable<Conversation> {
    return this.http.post<Conversation>(this.baseUrl, {});
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  /** Asks the agent; the API answers when all tool calls are done and the AI has written its answer. */
  ask(id: string, content: string): Observable<AskQuestionResult> {
    return this.http.post<AskQuestionResult>(`${this.baseUrl}/${id}/messages`, { content });
  }
}
