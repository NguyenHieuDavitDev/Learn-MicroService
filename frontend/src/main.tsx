import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import { AuthProvider, useAuth } from './context/AuthContext';
import { LoginPage } from './components/LoginPage';
import { PageLoader } from './components/ui/PageLoader';
import App from './App.tsx'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <AuthProvider>
      <Root />
    </AuthProvider>
  </StrictMode>,
)

function Root() {
  const { user, loading } = useAuth();
  if (loading) return <PageLoader />;
  return user ? <App /> : <LoginPage />;
}
