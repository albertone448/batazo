import { useMutation } from '@tanstack/react-query';
import { apiFetchNoContent } from '../api/client';

export type LoginInput = {
  email: string;
  password: string;
};

export function useLogin() {
  return useMutation({
    mutationFn: (input: LoginInput) =>
      apiFetchNoContent('/api/auth/login', {
        method: 'POST',
        body: JSON.stringify(input),
      }),
  });
}
