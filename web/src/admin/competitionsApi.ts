import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { apiFetch } from '../api/client';

export type CompetitionSummary = {
  id: string;
  name: string;
  season: string;
  source: string;
  isArchived: boolean;
  teamCount: number;
  matchdayCount: number;
  matchCount: number;
};

export type CompetitionTeamItem = {
  teamId: string;
  name: string;
  code: string;
  color: string;
  hasMatches: boolean;
};

export type CompetitionDetail = {
  id: string;
  name: string;
  season: string;
  source: string;
  isArchived: boolean;
  teams: CompetitionTeamItem[];
};

export type SaveCompetitionInput = {
  name: string;
  season: string;
};

export const ADMIN_COMPETITIONS_QUERY_KEY = ['admin', 'competitions'] as const;

export function competitionDetailKey(id: string) {
  return ['admin', 'competitions', id] as const;
}

export function useAdminCompetitions() {
  return useQuery({
    queryKey: ADMIN_COMPETITIONS_QUERY_KEY,
    queryFn: () => apiFetch<CompetitionSummary[]>('/api/admin/competitions'),
  });
}

export function useAdminCompetitionDetail(id: string | null) {
  return useQuery({
    queryKey: id ? competitionDetailKey(id) : ['admin', 'competitions', 'none'],
    queryFn: () => apiFetch<CompetitionDetail>(`/api/admin/competitions/${id}`),
    enabled: id !== null,
  });
}

export function useCreateCompetition() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (input: SaveCompetitionInput) =>
      apiFetch<CompetitionDetail>('/api/admin/competitions', {
        method: 'POST',
        body: JSON.stringify(input),
      }),
    onSuccess: async (detail) => {
      queryClient.setQueryData(competitionDetailKey(detail.id), detail);
      await queryClient.invalidateQueries({
        queryKey: ADMIN_COMPETITIONS_QUERY_KEY,
      });
    },
  });
}

export function useAddCompetitionTeam() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      competitionId,
      teamId,
    }: {
      competitionId: string;
      teamId: string;
    }) =>
      apiFetch<CompetitionDetail>(
        `/api/admin/competitions/${competitionId}/teams`,
        {
          method: 'POST',
          body: JSON.stringify({ teamId }),
        },
      ),
    onSuccess: async (detail) => {
      queryClient.setQueryData(competitionDetailKey(detail.id), detail);
      await queryClient.invalidateQueries({
        queryKey: ADMIN_COMPETITIONS_QUERY_KEY,
      });
    },
  });
}

export function useRemoveCompetitionTeam() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      competitionId,
      teamId,
    }: {
      competitionId: string;
      teamId: string;
    }) =>
      apiFetch<CompetitionDetail>(
        `/api/admin/competitions/${competitionId}/teams/${teamId}`,
        {
          method: 'DELETE',
        },
      ),
    onSuccess: async (detail) => {
      queryClient.setQueryData(competitionDetailKey(detail.id), detail);
      await queryClient.invalidateQueries({
        queryKey: ADMIN_COMPETITIONS_QUERY_KEY,
      });
    },
  });
}

export function useArchiveCompetition() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, archive }: { id: string; archive: boolean }) =>
      apiFetch<CompetitionDetail>(
        `/api/admin/competitions/${id}/${archive ? 'archive' : 'unarchive'}`,
        { method: 'POST' },
      ),
    onSuccess: async (detail) => {
      queryClient.setQueryData(competitionDetailKey(detail.id), detail);
      await queryClient.invalidateQueries({
        queryKey: ADMIN_COMPETITIONS_QUERY_KEY,
      });
    },
  });
}
