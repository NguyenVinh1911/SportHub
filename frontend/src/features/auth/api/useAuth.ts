import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { tokenStorage } from '../../../lib/tokenStorage';
import { authApi } from './authApi';
import { authKeys } from './authKeys';
import type { LoginPayload, RegisterPayload } from '../types';

export function useCurrentUserQuery() {
  const hasSession = Boolean(tokenStorage.getAccessToken() || tokenStorage.getRefreshToken());

  return useQuery({
    queryKey: authKeys.currentUser(),
    queryFn: ({ signal }) => authApi.getCurrentUser(signal),
    enabled: hasSession,
    retry: false,
  });
}

export function useLoginMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: LoginPayload) => authApi.login(payload),
    onSuccess: (data) => {
      tokenStorage.setTokens(data.accessToken, data.refreshToken);
      queryClient.setQueryData(authKeys.currentUser(), data.user);
    },
  });
}

export function useRegisterMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: RegisterPayload) => authApi.register(payload),
    onSuccess: (data) => {
      tokenStorage.setTokens(data.accessToken, data.refreshToken);
      queryClient.setQueryData(authKeys.currentUser(), data.user);
    },
  });
}

export function useLogoutMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async () => {
      const refreshToken = tokenStorage.getRefreshToken();
      if (refreshToken) {
        await authApi.logout(refreshToken);
      }
    },
    onSettled: () => {
      tokenStorage.clear();
      queryClient.removeQueries({ queryKey: authKeys.all });
    },
  });
}
