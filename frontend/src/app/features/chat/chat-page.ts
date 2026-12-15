import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import { ConversationsApi } from '../../core/api/conversations-api';
import { Conversation, Message } from '../../core/models';
import { formatRelative } from '../../shared/format';
import { ToolSteps } from './tool-steps';

/** The chat with the agent. The open conversation's id is in the URL: /chat?c=<id> */
@Component({
  selector: 'app-chat-page',
  imports: [RouterLink, ToolSteps],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './chat-page.html',
  styleUrl: './chat-page.css',
})
export class ChatPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(ConversationsApi);

  private readonly scroller = viewChild<ElementRef<HTMLElement>>('scroller');

  protected readonly conversations = signal<Conversation[]>([]);
  protected readonly activeId = signal<string | null>(null);
  protected readonly messages = signal<Message[]>([]);
  protected readonly draft = signal('');
  protected readonly sending = signal(false);

  protected readonly canSend = computed(() => this.draft().trim().length > 0 && !this.sending());
  protected readonly activeTitle = computed(
    () => this.conversations().find((c) => c.id === this.activeId())?.title ?? 'New chat',
  );

  protected readonly examples = [
    'What is the weather in Dubai right now?',
    'Will it rain in London in the next 3 days?',
    'Convert 250 USD to AED',
    "I'm going to Japan. How much is 500 AED in their currency?",
    'What are the public holidays in Germany this year?',
    'What time is it in New York, and is it warmer there or in Dubai?',
  ];
  protected readonly formatRelative = formatRelative;

  constructor() {
    this.api.list().subscribe((list) => this.conversations.set(list));

    // Open the conversation from the URL (?c=...), or show an empty "new chat".
    this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      const id = params.get('c');
      if (id === this.activeId()) {
        return;
      }
      this.activeId.set(id);
      this.messages.set([]);
      if (id) {
        this.api.get(id).subscribe({
          next: (conversation) => {
            this.messages.set(conversation.messages);
            this.scrollToBottom();
          },
          error: () => void this.router.navigate(['/chat']),
        });
      }
    });
  }

  protected newChat(): void {
    void this.router.navigate(['/chat']);
  }

  protected remove(conversation: Conversation): void {
    if (!confirm(`Delete "${conversation.title}"?`)) {
      return;
    }
    this.api.delete(conversation.id).subscribe(() => {
      this.conversations.update((list) => list.filter((c) => c.id !== conversation.id));
      if (this.activeId() === conversation.id) {
        this.newChat();
      }
    });
  }

  protected useExample(text: string): void {
    this.draft.set(text);
    void this.send();
  }

  protected onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey && !event.isComposing) {
      event.preventDefault();
      void this.send();
    }
  }

  protected async send(): Promise<void> {
    const question = this.draft().trim();
    if (!question || this.sending()) {
      return;
    }
    this.sending.set(true);
    this.draft.set('');

    // Show the question straight away with a temporary id.
    const temporary: Message = { id: 'temp', role: 'User', content: question, toolCalls: [], createdAt: new Date().toISOString() };

    try {
      // 1. First question in a new chat? Create the conversation.
      let id = this.activeId();
      if (!id) {
        const created = await firstValueFrom(this.api.create());
        id = created.id;
        this.activeId.set(id);
        this.conversations.update((list) => [created, ...list]);
        void this.router.navigate([], { relativeTo: this.route, queryParams: { c: id } });
      }

      this.messages.update((list) => [...list, temporary]);
      this.scrollToBottom();

      // 2. Ask. This can take a while: the agent may call several APIs before answering.
      const result = await firstValueFrom(this.api.ask(id, question));

      // 3. Replace the temporary message with the saved ones.
      this.messages.update((list) => [...list.filter((m) => m.id !== 'temp'), result.userMessage, result.assistantMessage]);
      const now = new Date().toISOString();
      this.conversations.update((list) => {
        const current = list.find((c) => c.id === id);
        return current ? [{ ...current, title: result.conversationTitle, updatedAt: now }, ...list.filter((c) => c.id !== id)] : list;
      });
      this.scrollToBottom();
    } catch {
      // The error toast is shown by the HTTP interceptor. Give the question back.
      this.messages.update((list) => list.filter((m) => m.id !== 'temp'));
      this.draft.set(question);
    } finally {
      this.sending.set(false);
    }
  }

  private scrollToBottom(): void {
    const element = this.scroller()?.nativeElement;
    if (element) {
      requestAnimationFrame(() => (element.scrollTop = element.scrollHeight));
    }
  }
}
