import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { apiFetch, apiFetchNoContent } from '../api/client';

export type AdminTeam = {
  id: string;
  name: string;
  code: string;
  color: string;
  isArchived: boolean;
  hasMatches: boolean;
  crestUrl: string | null;
};

export type SaveTeamInput = {
  name: string;
  code: string;
  color: string;
};

export type DeleteTeamResult = {
  archived: boolean;
};

export const ADMIN_TEAMS_QUERY_KEY = ['admin', 'teams'] as const;

export function useAdminTeams() {
  return useQuery({
    queryKey: ADMIN_TEAMS_QUERY_KEY,
    queryFn: () => apiFetch<AdminTeam[]>('/api/admin/teams'),
  });
}

export function useCreateTeam() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (input: SaveTeamInput) =>
      apiFetch<AdminTeam>('/api/admin/teams', {
        method: 'POST',
        body: JSON.stringify(input),
      }),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ADMIN_TEAMS_QUERY_KEY });
    },
  });
}

export function useUpdateTeam() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, input }: { id: string; input: SaveTeamInput }) =>
      apiFetch<AdminTeam>(`/api/admin/teams/${id}`, {
        method: 'PUT',
        body: JSON.stringify(input),
      }),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ADMIN_TEAMS_QUERY_KEY });
    },
  });
}

export function useDeleteTeam() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) =>
      apiFetch<DeleteTeamResult>(`/api/admin/teams/${id}`, {
        method: 'DELETE',
      }),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ADMIN_TEAMS_QUERY_KEY });
    },
  });
}

export function useUnarchiveTeam() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) =>
      apiFetch<AdminTeam>(`/api/admin/teams/${id}/unarchive`, {
        method: 'POST',
      }),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ADMIN_TEAMS_QUERY_KEY });
    },
  });
}

export function useUploadTeamCrest() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, file }: { id: string; file: File }) => {
      const formData = new FormData();
      formData.append('file', file);
      return apiFetch<{ crestUrl: string }>(`/api/admin/teams/${id}/crest`, {
        method: 'POST',
        body: formData,
      });
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ADMIN_TEAMS_QUERY_KEY });
    },
  });
}

export function useDeleteTeamCrest() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) =>
      apiFetchNoContent(`/api/admin/teams/${id}/crest`, {
        method: 'DELETE',
      }),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ADMIN_TEAMS_QUERY_KEY });
    },
  });
}
