import { HttpErrorResponse } from '@angular/common/http';

export function apiErrorMessage(error: unknown, fallback: string): string {
  if (error instanceof HttpErrorResponse && [400, 404, 409].includes(error.status)) {
    const body: unknown = error.error;
    if (typeof body === 'object' && body !== null && 'title' in body && typeof body.title === 'string') {
      return body.title;
    }
  }
  return fallback;
}
