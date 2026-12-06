import { createBrowserRouter, Navigate } from 'react-router';
import { AppLayout } from "./AppLayout.tsx";
import { DashboardPage } from "./features/dashboard/DashboardPage.tsx";
import { PendingDevicesPage } from "./features/devices/PendingDevicesPage.tsx";
import { IgnoredDevicesPage } from "./features/devices/IgnoredDevicesPage.tsx";
import { ActiveDevicesPage } from "./features/devices/ActiveDevicesPage.tsx";
import { RequireAdmin, RequireAuth } from "./auth/guards.tsx";
import { LoginPage } from "./auth/LoginPage.tsx";
import { SettingsPage } from "./features/settings/SettingsPage.tsx";
import { AutomationsPage } from "./features/automations/AutomationsPage.tsx";
import { EditAutomationsPage } from "./features/automations/EditAutomationsPage.tsx";

export const router = createBrowserRouter([
    { path: '/login', element: <LoginPage /> },
    {
        element: <RequireAuth />,
        children: [
            {
                element: <AppLayout />,
                children: [
                    { index: true, element: <Navigate to="/dashboard" replace /> },
                    { path: 'dashboard', element: <DashboardPage /> },
                    { path: 'devices', element: <Navigate to="/devices/active" replace /> },
                    { path: 'devices/active', element: <ActiveDevicesPage /> },
                    { path: 'devices/pending', element: <PendingDevicesPage /> },
                    { path: 'devices/ignored', element: <IgnoredDevicesPage /> },
                    { path: 'settings', element: <SettingsPage tab="account" /> },
                    { path: 'automations', element: <AutomationsPage tab="active" /> },
                    { path: 'automations/logs', element: <AutomationsPage tab="history" /> },
                    {
                        element: <RequireAdmin />,
                        children: [
                            { path: 'automations/edit', element: <EditAutomationsPage /> },
                            { path: 'settings/users', element: <SettingsPage tab="users" /> },
                        ],
                    },
                ]
            }
        ]
    }
]);