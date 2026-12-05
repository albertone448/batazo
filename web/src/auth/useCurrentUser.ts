import { useQuery } from '@tanstack/react-query';
import { ApiError, apiFetch } from '../api/client';

export type CurrentUser = {
  id: string;
  username: string;
  email: string;
  isAdmin: boolean;
};

export const CURRENT_USER_QUERY_KEY = ['auth', 'me'] as const;

async function fetchCurrentUser(): Promise<CurrentUser | null> {
  try {
    return await apiFetch<CurrentUser>('/api/auth/me');
  } catch (error) {
    if (error instanceof ApiError && error.status === 401) {
      return null;
    }
    throw error;
  }
}

export function useCurrentUser() {
  return useQuery({
    queryKey: CURRENT_USER_QUERY_KEY,
    queryFn: fetchCurrentUser,
    staleTime: 5 * 60_000,
  });
}
