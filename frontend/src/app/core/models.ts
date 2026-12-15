// The shapes of the JSON the API sends back (they match the ...VM classes in C#).

export type MessageRole = 'User' | 'Assistant';

/** One external API call the agent made while writing an answer. */
export interface ToolCall {
  toolName: string;
  /** JSON text, e.g. {"city":"Dubai"} */
  arguments: string;
  /** JSON text of what came back, or the error message */
  result: string;
  failed: boolean;
}

export interface Message {
  id: string;
  role: MessageRole;
  content: string;
  toolCalls: ToolCall[];
  createdAt: string;
}

export interface Conversation {
  id: string;
  title: string;
  createdAt: string;
  updatedAt: string;
}

export interface ConversationDetail extends Conversation {
  messages: Message[];
}

/** Returned by POST /api/conversations/{id}/messages */
export interface AskQuestionResult {
  userMessage: Message;
  assistantMessage: Message;
  conversationTitle: string;
}

/** A function the AI can call, as the AI sees it. */
export interface Tool {
  name: string;
  description: string;
  apiName: string;
  /** JSON schema of the parameters */
  parameters: unknown;
}

/** RFC 9457 problem details returned by the API. */
export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}
