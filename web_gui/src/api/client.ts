import { API_BASE_URL } from '../config';
import type { ProblemDetails } from './types';
import { tokenStorage } from '../auth/tokenStorage';

export type Problem = ProblemDetails & Record<string, unknown>;

export class ApiError extends Error {
    readonly status: number;
    readonly problem: Problem | null;

    constructor(status: number, problem: Problem | null, message: string) {
        super(message);
        this.name = 'ApiError';
        this.status = status;
        this.problem = problem;
    }
}

type QueryPrimitive = string | number | boolean;
export type QueryParams = Record<string, QueryPrimitive | QueryPrimitive[] | null | undefined>;

export interface RequestOptions {
    method?: 'GET' | 'POST' | 'PATCH' | 'PUT' | 'DELETE';
    query?: QueryParams;
    body?: unknown;
    auth?: boolean;
    signal?: AbortSignal;
}

let unauthorizedHandler: (() => void) | null = null;

export function setUnauthorizedHandler(handler: (() => void) | null): void {
    unauthorizedHandler = handler;
}

export function buildUrl(path: string, query?: QueryParams): string {
    const url = new URL(API_BASE_URL + path);
    if (query) {
        for (const [key, value] of Object.entries(query)) {
            if (value === undefined || value === null) continue;
            const values = Array.isArray(value) ? value : [value];
            for (const v of values) url.searchParams.append(key, String(v));
        }
    }
    return url.toString();
}

function parseBody(text: string): unknown {
    if (!text) return undefined;
    try {
        return JSON.parse(text);
    } catch {
        return text;
    }
}

function isObject(value: unknown): value is Record<string, unknown> {
    return typeof value === 'object' && value !== null && !Array.isArray(value);
}

export function isApiStatus(error: unknown, status: number): error is ApiError {
    return error instanceof ApiError && error.status === status;
}

export async function apiFetch<T>(path: string, options: RequestOptions = {}): Promise<T> {
    const { method = 'GET', query, body, auth = true, signal } = options;

    const headers: Record<string, string> = { Accept: 'application/json' };
    if (body !== undefined) headers['Content-Type'] = 'application/json';

    const token = auth ? tokenStorage.get() : null;
    if (token) headers.Authorization = `Bearer ${token}`;

    let response: Response;
    try {
        response = await fetch(buildUrl(path, query), {
            method,
            headers,
            body: body !== undefined ? JSON.stringify(body) : undefined,
            signal,
        });
    } catch (error) {
        if (error instanceof DOMException && error.name === 'AbortError') throw error;
        throw new ApiError(0, null, 'Cannot reach the server');
    }

    if (response.status === 401 && auth) unauthorizedHandler?.();

    const data = parseBody(await response.text());

    if (!response.ok) {
        const problem = isObject(data) ? (data as Problem) : null;
        const message =
            problem?.detail ||
            problem?.title ||
            (typeof data === 'string' && data) ||
            `Request failed with status ${response.status}`;
        throw new ApiError(response.status, problem, message);
    }

    return data as T;
}
