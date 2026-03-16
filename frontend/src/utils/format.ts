export function formatDateTime(value: string | null): string {
  if (!value) {
    return '-';
  }

  const date = new Date(value);

  return date.toLocaleString(undefined, {
    year: 'numeric',
    month: 'short',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit'
  });
}

export function isOverdue(value: string | null): boolean {
  if (!value) {
    return false;
  }

  return new Date(value).getTime() < Date.now();
}
