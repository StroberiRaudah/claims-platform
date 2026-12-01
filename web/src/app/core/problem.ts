import { HttpErrorResponse } from '@angular/common/http';

export function problemMessage(error: HttpErrorResponse): string {
  const fieldErrors = error.error?.errors as Record<string, string[]> | undefined;
  if (fieldErrors) {
    return Object.values(fieldErrors).flat().join(' ');
  }
  return error.error?.title ?? 'Something went wrong. Try again.';
}
