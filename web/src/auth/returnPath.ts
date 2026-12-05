// Reads the return path saved by ProtectedRoute and only accepts internal
// relative paths so external URLs cannot be injected through location state.
export function getSafeReturnPath(state: unknown): string {
  if (typeof state !== 'object' || state === null || !('from' in state)) {
    return '/';
  }

  const from = (state as { from: unknown }).from;
  if (
    typeof from !== 'string' ||
    !from.startsWith('/') ||
    from.startsWith('//')
  ) {
    return '/';
  }

  return from;
}
