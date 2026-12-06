import { Navigate, Outlet, useLocation } from 'react-router';
import { Alert, Button, Center, Loader, Stack } from '@mantine/core';
import { getErrorMessage } from '../utils/errors.ts';
import { useAuth } from './useAuth.ts';

export function RequireAuth() {
    const { token, user, userError, logout } = useAuth();
    const location = useLocation();

    if (!token) {
        return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />;
    }

    if (userError && !user) {
        return (
            <Center h="100vh">
                <Stack w={420}>
                    <Alert color="red" title="Could not load your account">
                        {getErrorMessage(userError)}
                    </Alert>
                    <Button onClick={logout}>Back to login</Button>
                </Stack>
            </Center>
        );
    }

    if (!user) {
        return (
            <Center h="100vh">
                <Loader />
            </Center>
        );
    }

    return <Outlet />;
}

export function RequireAdmin() {
    const { isAdmin } = useAuth();
    return isAdmin ? <Outlet /> : <Navigate to="/dashboard" replace />;
}

