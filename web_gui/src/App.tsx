import { RouterProvider } from "react-router";
import { router } from "./router.tsx";
import { MantineProvider } from "@mantine/core";
import { theme } from "./theme.tsx";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";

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
              <RouterProvider router={router} />
          </MantineProvider>
      </QueryClientProvider>
  )
}

export default App
