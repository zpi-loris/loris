const TOKEN_KEY = 'loris.token';
const EXPIRES_AT_KEY = 'loris.token.expiresAt';

export function getTokenExpiry(token: string): number | null {
    try {
        const payload = token.split('.')[1];
        if (!payload) return null;
        const json = atob(payload.replace(/-/g, '+').replace(/_/g, '/'));
        const exp = (JSON.parse(json) as { exp?: unknown }).exp;
        return typeof exp === 'number' ? exp * 1000 : null;
    } catch {
        return null;
    }
}

export const tokenStorage = {
    get(): string | null {
        return window.localStorage.getItem(TOKEN_KEY);
    },
    getExpiry(): number | null {
        const expiresAt = Date.parse(window.localStorage.getItem(EXPIRES_AT_KEY) ?? '');
        if (!Number.isNaN(expiresAt)) return expiresAt;
        const token = window.localStorage.getItem(TOKEN_KEY);
        return token ? getTokenExpiry(token) : null;
    },
    getValid(): string | null {
        const token = window.localStorage.getItem(TOKEN_KEY);
        if (!token) return null;
        const exp = this.getExpiry();
        if (exp !== null && exp <= Date.now()) {
            this.clear();
            return null;
        }
        return token;
    },
    set(token: string, expiresAt?: string): void {
        window.localStorage.setItem(TOKEN_KEY, token);
        if (expiresAt) window.localStorage.setItem(EXPIRES_AT_KEY, expiresAt);
        else window.localStorage.removeItem(EXPIRES_AT_KEY);
    },
    clear(): void {
        window.localStorage.removeItem(TOKEN_KEY);
        window.localStorage.removeItem(EXPIRES_AT_KEY);
    },
};
