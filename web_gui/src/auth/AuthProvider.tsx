import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { setUnauthorizedHandler } from '../api/client';
import { getMe, login as apiLogin } from '../api/endpoints';
import { queryKeys } from '../api/queryKeys';
import { tokenStorage } from './tokenStorage';
import { AuthContext, type AuthContextValue } from './useAuth';

export function AuthProvider({ children }: { children: ReactNode }) {
    const queryClient = useQueryClient();
    const [token, setToken] = useState<string | null>(() => tokenStorage.getValid());

    const logout = useCallback(() => {
        tokenStorage.clear();
        setToken(null);
        queryClient.clear();
    }, [queryClient]);

    useEffect(() => {
        setUnauthorizedHandler(logout);
        return () => setUnauthorizedHandler(null);
    }, [logout]);

    useEffect(() => {
        if (!token) return;
        const exp = tokenStorage.getExpiry();
        if (exp === null) return;
        const delay = Math.min(Math.max(exp - Date.now(), 0), 2 ** 31 - 1);
        const id = window.setTimeout(logout, delay);
        return () => window.clearTimeout(id);
    }, [token, logout]);

    const meQuery = useQuery({
        queryKey: queryKeys.me,
        queryFn: ({ signal }) => getMe(signal),
        enabled: token !== null,
        staleTime: 5 * 60000,
        retry: false,
    });

    const login = useCallback(
        async (username: string, password: string) => {
            const { token: newToken, expiresAt } = await apiLogin({ username, password });
            tokenStorage.set(newToken, expiresAt);
            queryClient.removeQueries({ queryKey: queryKeys.me });
            setToken(newToken);
        },
        [queryClient],
    );

    const user = token ? (meQuery.data ?? null) : null;

    const value = useMemo<AuthContextValue>(
        () => ({
            token,
            user,
            userError: meQuery.error,
            isAdmin: user?.role === 'admin',
            login,
            logout,
        }),
        [token, user, meQuery.error, login, logout],
    );

    return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}