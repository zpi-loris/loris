import { useState } from 'react';
import { ActionIcon, Badge, Button, Group, Paper, Table, Text, Tooltip } from '@mantine/core';
import { modals } from '@mantine/modals';
import { IconPencil, IconTrash, IconUserPlus } from '@tabler/icons-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { deleteUser, getUsers } from '../../api/endpoints';
import { queryKeys } from '../../api/queryKeys';
import type { UserResponse } from '../../api/types';
import { useCurrentUser } from '../../auth/useAuth';
import { QueryContent } from '../../components/QueryState';
import { UserFormModal } from './UserFormModal';
import { notifyError, notifySuccess } from "../../utils/notifications.ts";

type ModalState = { mode: 'create' } | { mode: 'edit'; user: UserResponse } | null;

export function UsersAdmin() {
    const me = useCurrentUser();
    const queryClient = useQueryClient();
    const [modal, setModal] = useState<ModalState>(null);

    const query = useQuery({ queryKey: queryKeys.users, queryFn: ({ signal }) => getUsers(undefined, signal) });

    const remove = useMutation({
        mutationFn: (user: UserResponse) => deleteUser(user.id),
        onSuccess: (_, user) => notifySuccess('User deleted', user.username),
        onError: (error) => notifyError('Could not delete user', error),
        onSettled: () => queryClient.invalidateQueries({ queryKey: queryKeys.users }),
    });

    const confirmDelete = (user: UserResponse) =>
        modals.openConfirmModal({
            title: `Delete ${user.username}?`,
            centered: true,
            children: <Text size="sm">Deleting a user cannot be reverted, are you sure you want to proceed?</Text>,
            labels: { confirm: 'Delete', cancel: 'Cancel' },
            confirmProps: { color: 'red' },
            onConfirm: () => remove.mutate(user),
        });

    return (
        <>
            <Group justify="space-between" mb="md">
                <Text c="dimmed" size="sm">
                    Create, edit and delete other users' accounts
                </Text>
                <Button leftSection={<IconUserPlus size={18} />} onClick={() => setModal({ mode: 'create' })}>
                    Create user
                </Button>
            </Group>

            <QueryContent query={query}>
                {(users) => (
                    <Paper withBorder>
                        <Table verticalSpacing="sm" horizontalSpacing="md" highlightOnHover>
                            <Table.Thead bg="gray.1">
                                <Table.Tr>
                                    <Table.Th>Username</Table.Th>
                                    <Table.Th>Role</Table.Th>
                                    <Table.Th w={120} />
                                </Table.Tr>
                            </Table.Thead>
                            <Table.Tbody>
                                {[...users]
                                    .sort((a, b) => a.username.localeCompare(b.username))
                                    .map((user) => {
                                        const isSelf = user.id === me.id;
                                        return (
                                            <Table.Tr key={user.id}>
                                                <Table.Td>
                                                    <Text fw={600} span>
                                                        {user.username}
                                                    </Text>
                                                    {isSelf && (
                                                        <Text span c="dimmed" size="sm">
                                                            {' '}
                                                            (you)
                                                        </Text>
                                                    )}
                                                </Table.Td>
                                                <Table.Td>
                                                    <Badge variant="light" color={user.role === 'admin' ? 'grape' : 'gray'}>
                                                        {user.role}
                                                    </Badge>
                                                </Table.Td>
                                                <Table.Td>
                                                    <Group gap={4} justify="flex-end" wrap="nowrap">
                                                        <Tooltip label="Edit">
                                                            <ActionIcon variant="subtle" color="gray" onClick={() => setModal({ mode: 'edit', user })} style={{ cursor: 'pointer' }}>
                                                                <IconPencil size={18} />
                                                            </ActionIcon>
                                                        </Tooltip>
                                                        <Tooltip label={isSelf ? 'You cannot delete yourself' : 'Delete'}>
                                                            <ActionIcon
                                                                variant="subtle"
                                                                color="red"
                                                                disabled={isSelf}
                                                                onClick={() => confirmDelete(user)}
                                                                style={isSelf ? undefined : { cursor: 'pointer' }}
                                                            >
                                                                <IconTrash size={18} />
                                                            </ActionIcon>
                                                        </Tooltip>
                                                    </Group>
                                                </Table.Td>
                                            </Table.Tr>
                                        );
                                    })}
                            </Table.Tbody>
                        </Table>
                    </Paper>
                )}
            </QueryContent>

            {modal?.mode === 'create' && <UserFormModal onClose={() => setModal(null)} />}
            {modal?.mode === 'edit' && (
                <UserFormModal
                    user={modal.user}
                    isSelf={modal.user.id === me.id}
                    onClose={() => setModal(null)}
                />
            )}
        </>
    );
}
