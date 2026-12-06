import { createContext, useContext } from 'react';
import type { UserResponse } from '../api/types';

export interface AuthContextValue {
    token: string | null;
    user: UserResponse | null;
    userError: unknown;
    isAdmin: boolean;
    login: (username: string, password: string) => Promise<void>;
    logout: () => void;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

export function useAuth(): AuthContextValue {
    const ctx = useContext(AuthContext);
    if (!ctx) throw new Error('useAuth must be used inside <AuthProvider>');
    return ctx;
}

export function useCurrentUser(): UserResponse {
    const { user } = useAuth();
    if (!user) throw new Error('useCurrentUser used outside an authenticated route');
    return user;
}