import { ApiError } from "../api/client.ts";
import type { ValidationProblemDetails } from "../api/types.ts";

export class NameConflictError extends Error {
    constructor() {
        super('This friendly name is already used by another device.');
        this.name = 'NameConflictError';
    }
}

export function getErrorMessage(error: unknown): string {
    if (error instanceof Error) return error.message;
    return 'Something went wrong.';
}

export function getFieldErrors(error: unknown): Record<string, string> {
    if (!(error instanceof ApiError) || error.status !== 400) return {};
    const errors = (error.problem as ValidationProblemDetails | null)?.errors ?? {};
    const result: Record<string, string> = {};
    for (const [field, messages] of Object.entries(errors)) {
        const key = field.replace(/^\$\.?/, '').toLowerCase();
        result[key] = messages.join(' ');
    }
    return result;
}

export function getValidationMessages(error: unknown): string[] {
    if (!(error instanceof ApiError) || error.status !== 400) return [];
    const errors = (error.problem as ValidationProblemDetails | null)?.errors ?? {};
    return Object.values(errors).flat();
}