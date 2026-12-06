import { Alert, Badge, Button, Card, Group, List, PasswordInput, Stack, Text, TextInput, Title } from '@mantine/core';
import { useState, type FormEvent } from 'react';
import { queryKeys } from '../../api/queryKeys';
import { updateMe } from '../../api/endpoints';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import type { UpdateMeRequest } from '../../api/types';
import { getErrorMessage, getFieldErrors, getValidationMessages } from '../../utils/errors';
import { useCurrentUser } from '../../auth/useAuth';
import { notifySuccess } from "../../utils/notifications.ts";
import { isApiStatus } from "../../api/client.ts";

export function AccountSettings() {
    const user = useCurrentUser();
    const queryClient = useQueryClient();

    const [username, setUsername] = useState(user.username);
    const [password, setPassword] = useState('');
    const [confirm, setConfirm] = useState('');

    const update = useMutation({
        mutationFn: updateMe,
        onSuccess: (updated) => {
            queryClient.setQueryData(queryKeys.me, updated);
            setPassword('');
            setConfirm('');
            notifySuccess('Account updated');
        },
    });

    const body: UpdateMeRequest = {};
    if (username.trim() && username.trim() !== user.username) body.username = username.trim();
    if (password) body.password = password;
    const hasChanges = Object.keys(body).length > 0;
    const mismatch = password !== '' && confirm !== password;

    const fieldErrors = getFieldErrors(update.error);
    const usernameError = isApiStatus(update.error, 409) ? 'This username is already taken.' : fieldErrors.username;
    const validationMessages = getValidationMessages(update.error);
    const otherError = update.error && !usernameError ? getErrorMessage(update.error) : null;

    const handleSubmit = (event: FormEvent) => {
        event.preventDefault();
        if (!hasChanges || mismatch) return;
        update.mutate(body);
    };

    return (
        <Card maw={560}>
            <form onSubmit={handleSubmit}>
                <Stack gap="md">
                    <Group justify="space-between">
                        <Title order={3}>My account</Title>
                        <Badge variant="light" color={user.role === 'admin' ? 'grape' : 'gray'} size="lg">
                            {user.role}
                        </Badge>
                    </Group>
                    <Text size="sm" c="dimmed">
                        Change your username or password. Leave the password fields empty to keep your current password.
                    </Text>

                    <TextInput
                        label="Username"
                        value={username}
                        onChange={(e) => setUsername(e.currentTarget.value)}
                        error={usernameError}
                        required
                    />
                    <PasswordInput
                        label="New password"
                        autoComplete="new-password"
                        value={password}
                        onChange={(e) => setPassword(e.currentTarget.value)}
                    />
                    <PasswordInput
                        label="Confirm new password"
                        autoComplete="new-password"
                        value={confirm}
                        onChange={(e) => setConfirm(e.currentTarget.value)}
                        error={mismatch && confirm !== '' ? 'Passwords do not match.' : undefined}
                        disabled={password === ''}
                    />

                    {otherError && (
                        <Alert color="red" variant="light">
                            {validationMessages.length > 0 ? (
                                <List size="sm" spacing={2}>
                                    {validationMessages.map((message) => (
                                        <List.Item key={message}>{message}</List.Item>
                                    ))}
                                </List>
                            ) : (
                                otherError
                            )}
                        </Alert>
                    )}

                    <Group justify="flex-end">
                        <Button type="submit" loading={update.isPending} disabled={!hasChanges || mismatch}>
                            Save changes
                        </Button>
                    </Group>
                </Stack>
            </form>
        </Card>
    );
}
