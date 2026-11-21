import { HttpErrorResponse } from '@angular/common/http';

// Turns an API error (ProblemDetails) into one readable message.
export function problemMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) {
      return 'Cannot reach the server. Please check your connection.';
    }

    const body = error.error;

    // Validation errors look like: { errors: { Field: ['message'] } }
    const firstValidation = body?.errors
      ? (Object.values(body.errors) as string[][])[0]?.[0]
      : null;
      
    if (firstValidation) {
      return firstValidation;
    }

    if (typeof body?.title === 'string') {
      return body.title;
    }
  }

  return 'Something went wrong. Please try again.';
}