import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'chat' },
  {
    path: 'chat',
    title: 'Chat · API Agent',
    loadComponent: () => import('./features/chat/chat-page').then((m) => m.ChatPage),
  },
  {
    path: 'tools',
    title: 'Tools · API Agent',
    loadComponent: () => import('./features/tools/tools-page').then((m) => m.ToolsPage),
  },
  { path: '**', redirectTo: 'chat' },
];
