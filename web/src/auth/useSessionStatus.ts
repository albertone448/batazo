import { useCurrentUser } from './useCurrentUser';

export type SessionStatus = 'checking' | 'authenticated' | 'anonymous';

export function useSessionStatus(): SessionStatus {
  const { data, isPending } = useCurrentUser();

  if (isPending) {
    return 'checking';
  }

  return data ? 'authenticated' : 'anonymous';
}
