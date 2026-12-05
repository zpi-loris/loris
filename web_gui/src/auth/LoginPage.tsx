import { type FormEvent, useState } from 'react';
import { Alert, Button, Center, Paper, PasswordInput, Stack, TextInput, Title } from '@mantine/core';
import { Navigate, useLocation, useNavigate } from 'react-router';
import { getErrorMessage } from '../utils/errors.ts';
import { Logo } from '../components/Logo.tsx';
import { isApiStatus } from '../api/client.ts';
import { useAuth } from './useAuth.ts';


export function LoginPage() {
    const { token, login } = useAuth();
    const navigate = useNavigate();
    const location = useLocation();
    const from = (location.state as { from?: string } | null)?.from ?? '/dashboard';

    const [username, setUsername] = useState('');
    const [password, setPassword] = useState('');
    const [error, setError] = useState<string | null>(null);
    const [submitting, setSubmitting] = useState(false);

    if (token) return <Navigate to={from} replace />;

    const handleSubmit = async (event: FormEvent) => {
        event.preventDefault();
        setError(null);
        setSubmitting(true);
        try {
            await login(username.trim(), password);
            navigate(from, { replace: true });
        } catch (err) {
            setError(isApiStatus(err, 401) ? 'Invalid username or password.' : getErrorMessage(err));
            setSubmitting(false);
        }
    };

    return (
        <Center mih="100vh" bg="gray.0">
            <Paper withBorder shadow="sm" p={36} w={400}>
                <form onSubmit={handleSubmit}>
                    <Stack gap="md">
                        <Center>
                            <Logo />
                        </Center>
                        <Stack gap={2} ta="center">
                            <Title order={2} fz={22}>
                                Sign in
                            </Title>
                        </Stack>

                        {error && (
                            <Alert color="red" variant="light">
                                {error}
                            </Alert>
                        )}

                        <TextInput
                            label="Username"
                            autoComplete="username"
                            value={username}
                            onChange={(e) => setUsername(e.currentTarget.value)}
                            required
                            autoFocus
                        />
                        <PasswordInput
                            label="Password"
                            autoComplete="current-password"
                            value={password}
                            onChange={(e) => setPassword(e.currentTarget.value)}
                            required
                        />
                        <Button type="submit" fullWidth loading={submitting} mt="xs">
                            Sign in
                        </Button>
                    </Stack>
                </form>
            </Paper>
        </Center>
    );
}
