import { type FormEvent, useState } from 'react';
import { Alert, Button, Group, Modal, Stack, Text, TextInput } from '@mantine/core';
import type { DeviceResponse } from '../../api/types';
import { getErrorMessage, NameConflictError } from '../../utils/errors';
import { useAcceptDevice } from './hooks';

export function AcceptDeviceModal({ device, onClose }: { device: DeviceResponse; onClose: () => void }) {
    const [friendlyName, setFriendlyName] = useState('');
    const accept = useAcceptDevice();

    const nameError = accept.error instanceof NameConflictError ? accept.error.message : null;
    const otherError = accept.error && !nameError ? getErrorMessage(accept.error) : null;

    const handleSubmit = (event: FormEvent) => {
        event.preventDefault();
        accept.mutate({ device, friendlyName }, { onSuccess: onClose });
    };

    return (
        <Modal
            opened
            onClose={onClose}
            centered
            size="lg"
            title={
                <Text fw={700} size="lg">
                    Accept Device: {device.friendlyName}
                </Text>
            }
        >
            <form onSubmit={handleSubmit}>
                <Stack gap="md">
                    <Text size="sm" c="dimmed">
                        Assign a custom friendly name to identify this device (leave this field blank to leave the name as is).
                    </Text>
                    <TextInput
                        label="Friendly Name"
                        placeholder={device.friendlyName}
                        value={friendlyName}
                        onChange={(e) => {
                            setFriendlyName(e.currentTarget.value);
                            if (accept.error) accept.reset();
                        }}
                        error={nameError}
                        data-autofocus
                    />
                    {otherError && (
                        <Alert color="red" variant="light">
                            {otherError}
                        </Alert>
                    )}
                    <Group justify="flex-end">
                        <Button variant="default" onClick={onClose}>
                            Cancel
                        </Button>
                        <Button type="submit" loading={accept.isPending}>
                            Confirm &amp; Connect
                        </Button>
                    </Group>
                </Stack>
            </form>
        </Modal>
    );
}
