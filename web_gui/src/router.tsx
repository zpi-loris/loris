import { createBrowserRouter, Navigate } from 'react-router';
import { AppLayout } from "./AppLayout.tsx";
import { DashboardPage } from "./features/dashboard/DashboardPage.tsx";
import { PendingDevicesPage } from "./features/devices/PendingDevicesPage.tsx";
import { IgnoredDevicesPage } from "./features/devices/IgnoredDevicesPage.tsx";
import { ActiveDevicesPage } from "./features/devices/ActiveDevicesPage.tsx";

export const router = createBrowserRouter([
    {
        element: <AppLayout />,
        children: [
            { index: true, element: <Navigate to="/dashboard" replace /> },
            { path: 'dashboard', element: <DashboardPage /> },
            { path: 'devices', element: <Navigate to="/devices/active" replace /> },
            { path: 'devices/active', element: <ActiveDevicesPage /> },
            { path: 'devices/pending', element: <PendingDevicesPage /> },
            { path: 'devices/ignored', element: <IgnoredDevicesPage /> },
        ]
    }
]);