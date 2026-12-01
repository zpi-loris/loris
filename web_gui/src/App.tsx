import { RouterProvider } from "react-router";
import { router } from "./router.tsx";
import { MantineProvider } from "@mantine/core";
import { theme } from "./theme.tsx";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { ModalsProvider } from "@mantine/modals";
import { Notifications } from "@mantine/notifications";

const queryClient = new QueryClient({
    defaultOptions: {
        queries: {
            staleTime: 5_000,
            refetchOnWindowFocus: true,
            retry: false
        },
    },
});

function App() {
  return (
      <QueryClientProvider client={queryClient}>
          <MantineProvider theme={theme} defaultColorScheme="light">
              <ModalsProvider>
                  <Notifications position='top-right' />
                  <RouterProvider router={router} />
              </ModalsProvider>
          </MantineProvider>
      </QueryClientProvider>
  )
}

export default App
