import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { apiFetch } from '../api/client';
import type { MatchStatus } from '../admin/matchesApi';

export type PoolMatchday = {
  id: string;
  order: number;
  name: string;
  isSpecial: boolean;
  matchCount: number;
};

export type MyPrediction = {
  homeGoals: number;
  awayGoals: number;
  points: number | null;
  hitType: string | null;
  createdAt: string;
  updatedAt: string;
};

export type PoolMatchItem = {
  id: string;
  matchdayId: string;
  homeTeamName: string;
  homeTeamCode: string;
  homeTeamColor: string;
  awayTeamName: string;
  awayTeamCode: string;
  awayTeamColor: string;
  kickoffAt: string;
  status: MatchStatus;
  homeScore: number | null;
  awayScore: number | null;
  isOpen: boolean;
  canViewOthers: boolean;
  myPrediction: MyPrediction | null;
};

export type PoolMatchesData = {
  matchdays: PoolMatchday[];
  matches: PoolMatchItem[];
  defaultMatchdayId: string | null;
};

export type PredictionInput = {
  matchId: string;
  homeGoals: number;
  awayGoals: number;
};

export type SavePredictionsBatchResult = {
  saved: {
    matchId: string;
    homeGoals: number;
    awayGoals: number;
    updatedAt: string;
  }[];
  closedMatchIds: string[];
};

export type PoolMatchPredictionItem = {
  userId: string;
  username: string;
  homeGoals: number;
  awayGoals: number;
  points: number | null;
  hitType: string | null;
  isCurrentUser: boolean;
};

export function usePoolMatches(poolId: string) {
  return useQuery({
    queryKey: ['pools', poolId, 'matches'],
    queryFn: () => apiFetch<PoolMatchesData>(`/api/pools/${poolId}/matches`),
  });
}

export function useMatchPredictions(
  poolId: string,
  matchId: string,
  enabled: boolean,
) {
  return useQuery({
    queryKey: ['pools', poolId, 'matches', matchId, 'predictions'],
    queryFn: () =>
      apiFetch<PoolMatchPredictionItem[]>(
        `/api/pools/${poolId}/matches/${matchId}/predictions`,
      ),
    enabled,
  });
}

export function useSavePredictionsBatch(poolId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (items: PredictionInput[]) =>
      apiFetch<SavePredictionsBatchResult>(`/api/pools/${poolId}/predictions`, {
        method: 'PUT',
        body: JSON.stringify({ items }),
      }),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: ['pools', poolId, 'matches'],
      });
    },
  });
}
