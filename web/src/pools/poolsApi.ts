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
  isFinalized: boolean;
  finalizedAt: string | null;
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
  isCustomCompetition: boolean;
  isFinalized: boolean;
  finalizedAt: string | null;
  winners: string[] | null;
};

export type CreatePoolPayload = {
  name: string;
  competitionId?: string | null;
  isCustom?: boolean;
  customCompetitionName?: string | null;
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

export function useFinalizePool(poolId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: () =>
      apiFetch(`/api/pools/${poolId}/finalize`, { method: 'POST' }),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['pools', poolId] });
      void queryClient.invalidateQueries({ queryKey: ['pools'] });
    },
  });
}

export function useReopenPool(poolId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: () =>
      apiFetchNoContent(`/api/pools/${poolId}/reopen`, { method: 'POST' }),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['pools', poolId] });
      void queryClient.invalidateQueries({ queryKey: ['pools'] });
    },
  });
}

export type CustomPoolTeamOption = {
  id: string;
  name: string;
  code: string;
  color: string;
  isPrivate: boolean;
  crestUrl: string | null;
};

export type CustomPoolCatalog = {
  enrolledTeams: CustomPoolTeamOption[];
  availableGlobalTeams: CustomPoolTeamOption[];
  matchdays: {
    id: string;
    order: number;
    number: number | null;
    name: string;
    isSpecial: boolean;
    matchCount: number;
  }[];
  matches: {
    id: string;
    matchdayId: string;
    homeTeamName: string;
    homeTeamCode: string;
    homeTeamColor: string;
    awayTeamName: string;
    awayTeamCode: string;
    awayTeamColor: string;
    kickoffAt: string;
    status: string;
    homeScore: number | null;
    awayScore: number | null;
    canEditTeamsOrDelete: boolean;
    version: number;
  }[];
};

export function useCustomPoolCatalog(poolId: string) {
  return useQuery({
    queryKey: ['pools', poolId, 'custom', 'catalog'],
    queryFn: () =>
      apiFetch<CustomPoolCatalog>(`/api/pools/${poolId}/custom/catalog`),
  });
}

export function useAttachGlobalTeam(poolId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (teamId: string) =>
      apiFetch<CustomPoolTeamOption>(
        `/api/pools/${poolId}/custom/teams/attach`,
        {
          method: 'POST',
          body: JSON.stringify({ teamId }),
        },
      ),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: ['pools', poolId, 'custom', 'catalog'],
      });
    },
  });
}

export function useCreatePrivateTeam(poolId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (payload: { name: string; code: string; color: string }) =>
      apiFetch<CustomPoolTeamOption>(
        `/api/pools/${poolId}/custom/teams/create`,
        {
          method: 'POST',
          body: JSON.stringify(payload),
        },
      ),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: ['pools', poolId, 'custom', 'catalog'],
      });
    },
  });
}

export function useCreateCustomMatchday(poolId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (payload: { isSpecial: boolean; name?: string | null }) =>
      apiFetch(`/api/pools/${poolId}/custom/matchdays`, {
        method: 'POST',
        body: JSON.stringify(payload),
      }),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: ['pools', poolId, 'custom', 'catalog'],
      });
      void queryClient.invalidateQueries({
        queryKey: ['pools', poolId, 'matches'],
      });
    },
  });
}

export function useCreateCustomMatch(poolId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (payload: {
      matchdayId: string;
      homeTeamId: string;
      awayTeamId: string;
      kickoffAt: string;
    }) =>
      apiFetch(`/api/pools/${poolId}/custom/matches`, {
        method: 'POST',
        body: JSON.stringify(payload),
      }),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: ['pools', poolId, 'custom', 'catalog'],
      });
      void queryClient.invalidateQueries({
        queryKey: ['pools', poolId, 'matches'],
      });
    },
  });
}

export function useDeleteCustomMatch(poolId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (matchId: string) =>
      apiFetchNoContent(`/api/pools/${poolId}/custom/matches/${matchId}`, {
        method: 'DELETE',
      }),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: ['pools', poolId, 'custom', 'catalog'],
      });
      void queryClient.invalidateQueries({
        queryKey: ['pools', poolId, 'matches'],
      });
    },
  });
}

export function useSetCustomMatchResult(poolId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({
      matchId,
      homeScore,
      awayScore,
      version,
    }: {
      matchId: string;
      homeScore: number;
      awayScore: number;
      version: number;
    }) =>
      apiFetch(`/api/pools/${poolId}/custom/matches/${matchId}/result`, {
        method: 'POST',
        body: JSON.stringify({ homeScore, awayScore, version }),
      }),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: ['pools', poolId, 'custom', 'catalog'],
      });
      void queryClient.invalidateQueries({
        queryKey: ['pools', poolId, 'matches'],
      });
      void queryClient.invalidateQueries({
        queryKey: ['pools', poolId, 'standings'],
      });
    },
  });
}

export function useChangeCustomMatchStatus(poolId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({
      matchId,
      action,
      version,
    }: {
      matchId: string;
      action: 'Start' | 'Suspend' | 'Cancel';
      version: number;
    }) =>
      apiFetch(`/api/pools/${poolId}/custom/matches/${matchId}/status`, {
        method: 'POST',
        body: JSON.stringify({ action, version }),
      }),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: ['pools', poolId, 'custom', 'catalog'],
      });
      void queryClient.invalidateQueries({
        queryKey: ['pools', poolId, 'matches'],
      });
      void queryClient.invalidateQueries({
        queryKey: ['pools', poolId, 'standings'],
      });
    },
  });
}
