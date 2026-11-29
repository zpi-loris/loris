import { notifications } from "@mantine/notifications";
import { getErrorMessage } from "./errors.ts";

export function notifyError(title: string, error: unknown): void {
    notifications.show({ color: 'red', title, message: getErrorMessage(error), autoClose: 8000 });
}

export function notifySuccess(title: string, message?: string): void {
    notifications.show({ color: 'green', title, message: message ?? '' });
}