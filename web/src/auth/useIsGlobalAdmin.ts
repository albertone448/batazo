import { useCurrentUser } from './useCurrentUser';

export function useIsGlobalAdmin(): boolean {
  const { data } = useCurrentUser();
  return data?.isAdmin ?? false;
}
