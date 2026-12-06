import { useState, type FormEvent } from 'react';
import { Alert, Button, Group, List, Modal, PasswordInput, Select, Stack, TextInput } from '@mantine/core';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { createUser, updateUser } from '../../api/endpoints';
import { queryKeys } from '../../api/queryKeys';
import type { UpdateUserRequest, UserResponse, UserRole } from '../../api/types';
import { getErrorMessage, getValidationMessages } from '../../utils/errors';
import { notifySuccess } from "../../utils/notifications.ts";
import { isApiStatus } from "../../api/client.ts";

const ROLE_OPTIONS = [
    { value: 'viewer', label: 'Viewer' },
    { value: 'admin', label: 'Admin' },
];

export function UserFormModal({ user, isSelf, onClose }: {
    user?: UserResponse;
    isSelf?: boolean;
    onClose: () => void;
}) {
    const queryClient = useQueryClient();
    const editing = user !== undefined;

    const [username, setUsername] = useState(user?.username ?? '');
    const [password, setPassword] = useState('');
    const [role, setRole] = useState<UserRole>(user?.role ?? 'viewer');

    const save = useMutation({
        mutationFn: () => {
            if (!editing) return createUser({ username: username.trim(), password, role });
            const body: UpdateUserRequest = {};
            if (username.trim() !== user.username) body.username = username.trim();
            if (password) body.password = password;
            if (role !== user.role) body.role = role;
            return updateUser(user.id, body);
        },
        onSuccess: async (saved) => {
            notifySuccess(editing ? 'User updated' : 'User created', saved.username);
            await queryClient.invalidateQueries({ queryKey: queryKeys.users });
            if (isSelf) await queryClient.invalidateQueries({ queryKey: queryKeys.me });
            onClose();
        },
    });

    const usernameError = isApiStatus(save.error, 409) ? 'This username is already taken.' : undefined;
    const validationMessages = getValidationMessages(save.error);
    const otherError = save.error && !usernameError ? getErrorMessage(save.error) : null;

    const handleSubmit = (event: FormEvent) => {
        event.preventDefault();
        save.mutate();
    };

    return (
        <Modal opened onClose={onClose} centered title={editing ? `Edit ${user.username}` : 'Create user'}>
            <form onSubmit={handleSubmit}>
                <Stack gap="md">
                    <TextInput
                        label="Username"
                        value={username}
                        onChange={(e) => setUsername(e.currentTarget.value)}
                        error={usernameError}
                        required
                        data-autofocus
                    />
                    <PasswordInput
                        label={editing ? 'New password' : 'Password'}
                        description={editing ? 'Leave empty to keep the current password' : undefined}
                        autoComplete="new-password"
                        value={password}
                        onChange={(e) => setPassword(e.currentTarget.value)}
                        required={!editing}
                    />
                    <Select
                        label="Role"
                        data={ROLE_OPTIONS}
                        value={role}
                        onChange={(v) => v && setRole(v as UserRole)}
                        allowDeselect={false}
                        disabled={isSelf}
                        description={isSelf ? 'You cannot change your own role' : undefined}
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
                        <Button variant="default" onClick={onClose}>
                            Cancel
                        </Button>
                        <Button type="submit" loading={save.isPending}>
                            {editing ? 'Save' : 'Create user'}
                        </Button>
                    </Group>
                </Stack>
            </form>
        </Modal>
    );
}
