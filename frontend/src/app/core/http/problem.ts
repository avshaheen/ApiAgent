import { HttpErrorResponse } from '@angular/common/http';

import { ProblemDetails } from '../models';

/** Turns an API error (problem details, validation errors, network failure) into a readable message. */
export function describeHttpError(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) {
      return 'Cannot reach the server. Is the API running?';
    }
    if (error.status === 429) {
      return 'Too many requests. Please wait a moment and try again.';
    }
    return describeProblem(error.error) ?? `Request failed (${error.status}).`;
  }
  if (error instanceof Error) {
    return error.message;
  }
  return 'Something went wrong.';
}

export function describeProblem(body: unknown): string | null {
  if (!body || typeof body !== 'object') {
    return typeof body === 'string' && body.length > 0 && body.length < 300 ? body : null;
  }
  const problem = body as ProblemDetails;
  if (problem.errors) {
    const first = Object.values(problem.errors).flat()[0];
    if (first) {
      return first;
    }
  }
  return problem.detail ?? problem.title ?? null;
}
