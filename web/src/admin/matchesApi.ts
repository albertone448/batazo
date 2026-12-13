import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { apiFetch, apiFetchNoContent } from '../api/client';

export type MatchStatus =
  'Scheduled' | 'InPlay' | 'Finished' | 'Suspended' | 'Cancelled';

export type AdminCompetitionInfo = {
  id: string;
  name: string;
  season: string;
  source: string;
  isArchived: boolean;
};

export type AdminCompetitionTeamOption = {
  id: string;
  name: string;
  code: string;
  color: string;
};

export type AdminMatchdayItem = {
  id: string;
  order: number;
  number: number | null;
  name: string;
  isSpecial: boolean;
  matchCount: number;
};

export type AdminMatchItem = {
  id: string;
  competitionId: string;
  matchdayId: string;
  homeTeamId: string;
  homeTeamName: string;
  homeTeamCode: string;
  homeTeamColor: string;
  awayTeamId: string;
  awayTeamName: string;
  awayTeamCode: string;
  awayTeamColor: string;
  kickoffAt: string;
  status: MatchStatus;
  hasStarted: boolean;
  homeScore: number | null;
  awayScore: number | null;
  canEditOrDelete: boolean;
  predictionCount: number;
  version: number;
};

export type AdminCompetitionMatchesData = {
  competition: AdminCompetitionInfo;
  teams: AdminCompetitionTeamOption[];
  matchdays: AdminMatchdayItem[];
  matches: AdminMatchItem[];
  defaultMatchdayId: string | null;
};

export type CreateMatchdayPayload = {
  isSpecial: boolean;
  name?: string;
};

export type CreateMatchPayload = {
  matchdayId: string;
  homeTeamId: string;
  awayTeamId: string;
  kickoffAt: string;
};

export type UpdateMatchPayload = CreateMatchPayload & {
  version: number;
};

export type SetMatchResultPayload = {
  homeScore: number;
  awayScore: number;
  version: number;
};

export type ChangeMatchStatusPayload = {
  action: 'Start' | 'Suspend' | 'Cancel' | 'Reschedule';
  newKickoffAt?: string;
  version: number;
};

export function adminCompetitionMatchesKey(competitionId: string) {
  return ['admin', 'competitions', competitionId, 'matches'] as const;
}

export function useAdminCompetitionMatches(competitionId: string | undefined) {
  return useQuery({
    queryKey: competitionId
      ? adminCompetitionMatchesKey(competitionId)
      : ['admin', 'competitions', 'none', 'matches'],
    queryFn: () =>
      apiFetch<AdminCompetitionMatchesData>(
        `/api/admin/competitions/${competitionId}/matches`,
      ),
    enabled: Boolean(competitionId),
  });
}

export function useCreateMatchday(competitionId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (payload: CreateMatchdayPayload) =>
      apiFetch<AdminMatchdayItem>(
        `/api/admin/competitions/${competitionId}/matchdays`,
        {
          method: 'POST',
          body: JSON.stringify(payload),
        },
      ),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: adminCompetitionMatchesKey(competitionId),
      });
      void queryClient.invalidateQueries({
        queryKey: ['admin', 'competitions'],
      });
    },
  });
}

export function useCreateMatch(competitionId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (payload: CreateMatchPayload) =>
      apiFetch<AdminMatchItem>(
        `/api/admin/competitions/${competitionId}/matches`,
        {
          method: 'POST',
          body: JSON.stringify(payload),
        },
      ),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: adminCompetitionMatchesKey(competitionId),
      });
      void queryClient.invalidateQueries({
        queryKey: ['admin', 'competitions'],
      });
    },
  });
}

export function useUpdateMatch(competitionId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({
      matchId,
      payload,
    }: {
      matchId: string;
      payload: UpdateMatchPayload;
    }) =>
      apiFetch<AdminMatchItem>(`/api/admin/matches/${matchId}`, {
        method: 'PUT',
        body: JSON.stringify(payload),
      }),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: adminCompetitionMatchesKey(competitionId),
      });
    },
  });
}

export function useDeleteMatch(competitionId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (matchId: string) =>
      apiFetchNoContent(`/api/admin/matches/${matchId}`, {
        method: 'DELETE',
      }),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: adminCompetitionMatchesKey(competitionId),
      });
      void queryClient.invalidateQueries({
        queryKey: ['admin', 'competitions'],
      });
    },
  });
}

export function useSetMatchResult(competitionId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({
      matchId,
      payload,
    }: {
      matchId: string;
      payload: SetMatchResultPayload;
    }) =>
      apiFetch<AdminMatchItem>(`/api/admin/matches/${matchId}/result`, {
        method: 'POST',
        body: JSON.stringify(payload),
      }),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: adminCompetitionMatchesKey(competitionId),
      });
      void queryClient.invalidateQueries({ queryKey: ['pools'] });
    },
  });
}

export type ImportMatchesCsvPayload = {
  csvContent: string;
  matchdayId?: string | null;
  createNewMatchday: boolean;
  specialMatchdayName?: string | null;
  utcOffsetMinutes: number;
  dryRun: boolean;
};

export type ImportMatchCsvRow = {
  lineNumber: number;
  homeCode: string;
  awayCode: string;
  homeTeamName: string | null;
  awayTeamName: string | null;
  rawKickoff: string;
  kickoffAtUtc: string | null;
  error: string | null;
};

export type ImportMatchesCsvResult = {
  imported: boolean;
  hasErrors: boolean;
  importedCount: number;
  matchdayId: string | null;
  matchdayName: string | null;
  rows: ImportMatchCsvRow[];
};

export function useImportMatchesCsv(competitionId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (payload: ImportMatchesCsvPayload) =>
      apiFetch<ImportMatchesCsvResult>(
        `/api/admin/competitions/${competitionId}/matches/import-csv`,
        {
          method: 'POST',
          body: JSON.stringify(payload),
        },
      ),
    onSuccess: (data) => {
      if (data.imported) {
        void queryClient.invalidateQueries({
          queryKey: adminCompetitionMatchesKey(competitionId),
        });
        void queryClient.invalidateQueries({
          queryKey: ['admin', 'competitions'],
        });
      }
    },
  });
}

export function useChangeMatchStatus(competitionId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({
      matchId,
      payload,
    }: {
      matchId: string;
      payload: ChangeMatchStatusPayload;
    }) =>
      apiFetch<AdminMatchItem>(`/api/admin/matches/${matchId}/status`, {
        method: 'POST',
        body: JSON.stringify(payload),
      }),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: adminCompetitionMatchesKey(competitionId),
      });
      void queryClient.invalidateQueries({ queryKey: ['pools'] });
    },
  });
}
