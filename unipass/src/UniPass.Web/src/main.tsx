import { StrictMode, Suspense, Component, type ReactNode } from 'react'
import { createRoot } from 'react-dom/client'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { BrowserRouter } from 'react-router-dom'
import App from './app/App'
import './styles/ui.css'
import './styles/obsidian.css'
import { Button, Busy } from './components/ui'
class Boundary extends Component<{ children: ReactNode }> {
  state = { failed: false }
  static getDerivedStateFromError() {
    return { failed: true }
  }
  render() {
    if (!this.state.failed) return this.props.children
    return (
      <main className="mx-auto max-w-lg p-8">
        <h1>Page unavailable</h1>
        <p>
          The page could not load. Check your connection. Verify any pending changes before trying
          again.
        </p>
        <Button onClick={() => window.location.reload()}>Reload page</Button>
      </main>
    )
  }
}
const client = new QueryClient({
  defaultOptions: {
    queries: { retry: false, staleTime: 30000, refetchOnWindowFocus: false },
    mutations: { retry: false, gcTime: 0 },
  },
})
createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={client}>
      <BrowserRouter>
        <Boundary>
          <Suspense fallback={<Busy />}>
            <App />
          </Suspense>
        </Boundary>
      </BrowserRouter>
    </QueryClientProvider>
  </StrictMode>,
)
