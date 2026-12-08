import { useEffect, type ReactNode } from 'react';
import { QueryClientProvider } from '@tanstack/react-query';
import { authKeys } from '../features/auth/api/authKeys';
import { setOnUnauthorized } from '../lib/http';
import { queryClient } from './queryClient';

interface AppProvidersProps {
  children: ReactNode;
}

export function AppProviders({ children }: AppProvidersProps) {
  useEffect(() => {
    setOnUnauthorized(() => {
      queryClient.removeQueries({ queryKey: authKeys.all });
    });

    return () => {
      setOnUnauthorized(null);
    };
  }, []);

  return <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>;
}
