import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { apiFetch, apiFetchNoContent } from '../api/client';

export type ActiveCompetitionOption = {
  id: string;
  name: string;
  season: string;
};

export type ScoringRules = {
  exactPoints: number;
  differencePoints: number;
  outcomePoints: number;
};

export type PoolSummary = {
  id: string;
  name: string;
  competitionName: string;
  competitionSeason: string;
  isAdmin: boolean;
  memberCount: number;
  scoringRules: ScoringRules;
  joinedAt: string;
};

export type PoolDetail = {
  id: string;
  name: string;
  competitionId: string;
  competitionName: string;
  competitionSeason: string;
  isAdmin: boolean;
  inviteCode: string | null;
  memberCount: number;
  scoringRules: ScoringRules;
  createdAt: string;
};

export type CreatePoolPayload = {
  name: string;
  competitionId: string;
  exactPoints: number;
  differencePoints: number;
  outcomePoints: number;
};

export type JoinPoolResult = {
  poolId: string;
  poolName: string;
  alreadyMember: boolean;
};

export type PoolMemberItem = {
  userId: string;
  username: string;
  joinedAt: string;
  isAdmin: boolean;
  isCurrentUser: boolean;
};

export type PoolStandingRow = {
  position: number;
  userId: string;
  username: string;
  points: number;
  exactCount: number;
  differenceCount: number;
  predictedCount: number;
  isCurrentUser: boolean;
};

export type PoolStandings = {
  matchdayId: string | null;
  rows: PoolStandingRow[];
};

export function useMyPools() {
  return useQuery({
    queryKey: ['pools'],
    queryFn: () => apiFetch<PoolSummary[]>('/api/pools'),
  });
}

export function usePoolDetail(poolId: string | undefined) {
  return useQuery({
    queryKey: poolId ? ['pools', poolId] : ['pools', 'none'],
    queryFn: () => apiFetch<PoolDetail>(`/api/pools/${poolId}`),
    enabled: Boolean(poolId),
  });
}

export function useActiveCompetitions() {
  return useQuery({
    queryKey: ['competitions', 'active'],
    queryFn: () =>
      apiFetch<ActiveCompetitionOption[]>('/api/competitions/active'),
  });
}

export function useCreatePool() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (payload: CreatePoolPayload) =>
      apiFetch<PoolDetail>('/api/pools', {
        method: 'POST',
        body: JSON.stringify(payload),
      }),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['pools'] });
    },
  });
}

export function useJoinPool() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (inviteCode: string) =>
      apiFetch<JoinPoolResult>('/api/pools/join', {
        method: 'POST',
        body: JSON.stringify({ inviteCode }),
      }),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['pools'] });
    },
  });
}

export function usePoolMembers(poolId: string) {
  return useQuery({
    queryKey: ['pools', poolId, 'members'],
    queryFn: () => apiFetch<PoolMemberItem[]>(`/api/pools/${poolId}/members`),
  });
}

export function usePoolStandings(poolId: string, matchdayId: string | null) {
  return useQuery({
    queryKey: ['pools', poolId, 'standings', matchdayId ?? 'all'],
    queryFn: () => {
      const qs = matchdayId
        ? `?matchdayId=${encodeURIComponent(matchdayId)}`
        : '';
      return apiFetch<PoolStandings>(`/api/pools/${poolId}/standings${qs}`);
    },
  });
}

export function useRegenerateInviteCode(poolId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: () =>
      apiFetch<{ inviteCode: string }>(
        `/api/pools/${poolId}/invite-code/regenerate`,
        { method: 'POST' },
      ),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['pools', poolId] });
    },
  });
}

export function useRemovePoolMember(poolId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (userId: string) =>
      apiFetchNoContent(`/api/pools/${poolId}/members/${userId}`, {
        method: 'DELETE',
      }),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: ['pools', poolId, 'members'],
      });
      void queryClient.invalidateQueries({ queryKey: ['pools', poolId] });
      void queryClient.invalidateQueries({ queryKey: ['pools'] });
    },
  });
}

export function useLeavePool(poolId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: () =>
      apiFetchNoContent(`/api/pools/${poolId}/leave`, { method: 'POST' }),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['pools'] });
      queryClient.removeQueries({ queryKey: ['pools', poolId] });
    },
  });
}
