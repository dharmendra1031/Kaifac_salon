import { type PropsWithChildren, useEffect, useState } from 'react';
import {
  BrowserRouter,
  Navigate,
  Route,
  Routes,
} from 'react-router';
import { ApiError, apiBaseUrl, apiRequest } from '../core/apiClient';
import type { InitialSetupStatus } from '../core/types';
import { AdministrationPage } from '../features/administration/AdministrationPage';
import { LoginPage } from '../features/auth/LoginPage';
import { CustomersPage } from '../features/customers/CustomersPage';
import { DashboardPage } from '../features/dashboard/DashboardPage';
import { LoyaltyPage } from '../features/loyalty/LoyaltyPage';
import { MembershipPlansPage } from '../features/membershipPlans/MembershipPlansPage';
import { MembershipSubscriptionsPage } from '../features/membershipSubscriptions/MembershipSubscriptionsPage';
import { ServicePackagesPage } from '../features/servicePackages/ServicePackagesPage';
import { ServicesPage } from '../features/services/ServicesPage';
import { SetupPage } from '../features/setup/SetupPage';
import { BrandMark, Button, Icon, PageLoader } from '../shared/ui';
import { AdminShell } from './AdminShell';
import { useAuth } from './AuthProvider';

export function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<StartupGate />} />
        <Route path="/setup" element={<SetupPage />} />
        <Route path="/login" element={<LoginPage />} />
        <Route
          element={
            <ProtectedRoute>
              <AdminShell />
            </ProtectedRoute>
          }
        >
          <Route path="/dashboard" element={<DashboardPage />} />
          <Route path="/services" element={<ServicesPage />} />
          <Route path="/service-packages" element={<ServicePackagesPage />} />
          <Route path="/customers" element={<CustomersPage />} />
          <Route path="/membership-plans" element={<MembershipPlansPage />} />
          <Route
            path="/membership-subscriptions"
            element={<MembershipSubscriptionsPage />}
          />
          <Route path="/loyalty" element={<LoyaltyPage />} />
          <Route path="/administration" element={<AdministrationPage />} />
        </Route>
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </BrowserRouter>
  );
}

function StartupGate() {
  const { session, isBootstrapping } = useAuth();
  const [status, setStatus] = useState<InitialSetupStatus | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const [retryKey, setRetryKey] = useState(0);

  useEffect(() => {
    let isMounted = true;
    setError(null);

    apiRequest<InitialSetupStatus>('/api/setup/status')
      .then((response) => {
        if (isMounted) setStatus(response);
      })
      .catch((requestError: unknown) => {
        if (!isMounted) return;
        setError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, 'Cannot connect to the API'),
        );
      });

    return () => {
      isMounted = false;
    };
  }, [retryKey]);

  if (isBootstrapping || (!status && !error)) {
    return <PageLoader />;
  }

  if (error) {
    return (
      <main className="connection-page">
        <div className="connection-card">
          <BrandMark />
          <span className="connection-card__icon"><Icon name="alert" size={28} /></span>
          <span className="eyebrow">Connection required</span>
          <h1>We could not reach the Kaifac API.</h1>
          <p>{error.message}</p>
          <div className="connection-card__details">
            <small>Configured API</small>
            <code>{apiBaseUrl}</code>
          </div>
          <Button onClick={() => setRetryKey((value) => value + 1)} leadingIcon="arrow">
            Try again
          </Button>
        </div>
      </main>
    );
  }

  if (!status?.isSetupCompleted) {
    return <Navigate to="/setup" replace />;
  }

  return <Navigate to={session ? '/dashboard' : '/login'} replace />;
}

function ProtectedRoute({ children }: PropsWithChildren) {
  const { session, isBootstrapping } = useAuth();

  if (isBootstrapping) {
    return <PageLoader label="Verifying secure session" />;
  }

  if (!session) {
    return <Navigate to="/login" replace />;
  }

  return children;
}
