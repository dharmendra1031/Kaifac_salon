import { lazy, Suspense, type PropsWithChildren, useEffect, useState } from 'react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router';
import { ApiError, apiBaseUrl, apiRequest } from '../core/apiClient';
import { administrationConsolePermissions } from '../core/permissions';
import type { InitialSetupStatus } from '../core/types';
import { LoginPage } from '../features/auth/LoginPage';
import { SetupPage } from '../features/setup/SetupPage';
import { BrandMark, Icon, PageLoader, ActionButton } from '../shared/ui';
import { ActionFeedback } from '../shared/ActionFeedback';
import { useFormKeyboardNavigation } from '../shared/useFormKeyboardNavigation';
import { AdminShell } from './AdminShell';
import { useAuth } from './AuthProvider';
import { useLocale } from './LocaleProvider';

const AdministrationPage = lazy(() =>
  import('../features/administration/AdministrationPage').then((module) => ({
    default: module.AdministrationPage,
  })),
);
const AppointmentsPage = lazy(() =>
  import('../features/appointments/AppointmentsPage').then((module) => ({
    default: module.AppointmentsPage,
  })),
);
const AttendancePage = lazy(() =>
  import('../features/attendance/AttendancePage').then((module) => ({
    default: module.AttendancePage,
  })),
);
const CustomersPage = lazy(() =>
  import('../features/customers/CustomersPage').then((module) => ({
    default: module.CustomersPage,
  })),
);
const CommissionsPage = lazy(() =>
  import('../features/commissions/CommissionsPage').then((module) => ({
    default: module.CommissionsPage,
  })),
);
const DashboardPage = lazy(() =>
  import('../features/dashboard/DashboardPage').then((module) => ({
    default: module.DashboardPage,
  })),
);
const EmployeePerformanceDashboard = lazy(() =>
  import('../features/dashboard/EmployeePerformanceDashboard').then((module) => ({
    default: module.EmployeePerformanceDashboard,
  })),
);
const EmployeesPage = lazy(() =>
  import('../features/employees/EmployeesPage').then((module) => ({
    default: module.EmployeesPage,
  })),
);
const InventoryPurchasePage = lazy(() =>
  import('../features/inventory/InventoryPurchasePage').then((module) => ({
    default: module.InventoryPurchasePage,
  })),
);
const LoyaltyPage = lazy(() =>
  import('../features/loyalty/LoyaltyPage').then((module) => ({ default: module.LoyaltyPage })),
);
const MembershipPlansPage = lazy(() =>
  import('../features/membershipPlans/MembershipPlansPage').then((module) => ({
    default: module.MembershipPlansPage,
  })),
);
const MembershipSubscriptionsPage = lazy(() =>
  import('../features/membershipSubscriptions/MembershipSubscriptionsPage').then((module) => ({
    default: module.MembershipSubscriptionsPage,
  })),
);
const ProductsPage = lazy(() =>
  import('../features/products/ProductsPage').then((module) => ({ default: module.ProductsPage })),
);
const ReportsPage = lazy(() =>
  import('../features/reports/ReportsPage').then((module) => ({ default: module.ReportsPage })),
);
const PayrollPage = lazy(() =>
  import('../features/payroll/PayrollPage').then((module) => ({ default: module.PayrollPage })),
);
const ServicePackagesPage = lazy(() =>
  import('../features/servicePackages/ServicePackagesPage').then((module) => ({
    default: module.ServicePackagesPage,
  })),
);
const ServicesPage = lazy(() =>
  import('../features/services/ServicesPage').then((module) => ({ default: module.ServicesPage })),
);

export function App() {
  useFormKeyboardNavigation();
  return (
    <BrowserRouter>
      <ActionFeedback />
      <Suspense fallback={<PageLoader />}>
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
            <Route
              path="/employee-performance"
              element={
                <PermissionRoute required={['reports.view']}>
                  <EmployeePerformanceDashboard />
                </PermissionRoute>
              }
            />
            <Route
              path="/services"
              element={
                <PermissionRoute required={['services.view']}>
                  <ServicesPage />
                </PermissionRoute>
              }
            />
            <Route
              path="/service-packages"
              element={
                <PermissionRoute anyOf={['packages.view', 'services.view']}>
                  <ServicePackagesPage />
                </PermissionRoute>
              }
            />
            <Route
              path="/branch-service-prices"
              element={
                <PermissionRoute required={['services.view']}>
                  <ServicePackagesPage />
                </PermissionRoute>
              }
            />
            <Route
              path="/customers"
              element={
                <PermissionRoute required={['customers.view']}>
                  <CustomersPage />
                </PermissionRoute>
              }
            />
            <Route
              path="/membership-plans"
              element={
                <PermissionRoute required={['membership.view']}>
                  <MembershipPlansPage />
                </PermissionRoute>
              }
            />
            <Route
              path="/membership-subscriptions"
              element={
                <PermissionRoute required={['membership.view']}>
                  <MembershipSubscriptionsPage />
                </PermissionRoute>
              }
            />
            <Route
              path="/loyalty"
              element={
                <PermissionRoute required={['loyalty.view']}>
                  <LoyaltyPage />
                </PermissionRoute>
              }
            />
            <Route
              path="/employees"
              element={
                <PermissionRoute required={['employees.view']}>
                  <EmployeesPage />
                </PermissionRoute>
              }
            />
            <Route
              path="/attendance"
              element={
                <PermissionRoute required={['attendance.view']}>
                  <AttendancePage />
                </PermissionRoute>
              }
            />
            <Route
              path="/commissions"
              element={
                <PermissionRoute required={['commission.view']}>
                  <CommissionsPage />
                </PermissionRoute>
              }
            />
            <Route
              path="/payroll"
              element={
                <PermissionRoute required={['payroll.view']}>
                  <PayrollPage />
                </PermissionRoute>
              }
            />
            <Route
              path="/products"
              element={
                <PermissionRoute required={['products.view']}>
                  <ProductsPage />
                </PermissionRoute>
              }
            />
            <Route
              path="/inventory"
              element={
                <PermissionRoute anyOf={['inventory.view', 'purchase.view', 'products.view']}>
                  <InventoryPurchasePage />
                </PermissionRoute>
              }
            />
            <Route
              path="/appointments"
              element={
                <PermissionRoute required={['appointments.view']}>
                  <AppointmentsPage />
                </PermissionRoute>
              }
            />
            <Route
              path="/reports"
              element={
                <PermissionRoute required={['reports.view']}>
                  <ReportsPage />
                </PermissionRoute>
              }
            />
            <Route
              path="/administration"
              element={
                <PermissionRoute anyOf={administrationConsolePermissions}>
                  <AdministrationPage />
                </PermissionRoute>
              }
            />
          </Route>
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </Suspense>
    </BrowserRouter>
  );
}

function StartupGate() {
  const { session, isBootstrapping } = useAuth();
  const { t } = useLocale();
  const [status, setStatus] = useState<InitialSetupStatus | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const [retryKey, setRetryKey] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    let isMounted = true;
    setStatus(null);
    setError(null);

    apiRequest<InitialSetupStatus>('/api/setup/status', { signal: controller.signal })
      .then((response) => {
        if (!isMounted) return;
        if (!isInitialSetupStatus(response)) {
          throw new ApiError(
            502,
            t('Invalid setup status'),
            t('The server returned an invalid setup status response.'),
          );
        }
        setStatus(response);
      })
      .catch((requestError: unknown) => {
        if (!isMounted || controller.signal.aborted) return;
        setError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, t('Cannot connect to the API')),
        );
      });

    return () => {
      isMounted = false;
      controller.abort();
    };
  }, [retryKey, t]);

  if (isBootstrapping || (!status && !error)) {
    return <PageLoader label={t('Checking salon setup')} />;
  }

  if (error) {
    return (
      <main className="connection-page">
        <div className="connection-card">
          <BrandMark />
          <span className="connection-card__icon">
            <Icon name="alert" size={28} />
          </span>
          <span className="eyebrow">{t('Connection required')}</span>
          <h1>{t('We could not reach the salon API.')}</h1>
          <p>{t(error.message)}</p>
          <div className="connection-card__details">
            <small>{t('Configured API')}</small>
            <code dir="ltr">{apiBaseUrl}</code>
          </div>
          <ActionButton onClick={() => setRetryKey((value) => value + 1)} leadingIcon="arrow">
            {t('Try again')}
          </ActionButton>
        </div>
      </main>
    );
  }

  if (!status?.isSetupCompleted) return <Navigate to="/setup" replace />;
  return <Navigate to={session ? '/dashboard' : '/login'} replace />;
}

function ProtectedRoute({ children }: PropsWithChildren) {
  const { session, isBootstrapping } = useAuth();
  const { t } = useLocale();

  if (isBootstrapping) return <PageLoader label={t('Verifying secure session')} />;
  if (!session) return <Navigate to="/login" replace />;
  return children;
}

function PermissionRoute({
  required = [],
  anyOf = [],
  children,
}: PropsWithChildren<{ required?: readonly string[]; anyOf?: readonly string[] }>) {
  const { session } = useAuth();
  const { t } = useLocale();
  const granted = new Set(session?.user.permissions ?? []);
  const missingRequired = required.filter((permission) => !granted.has(permission));
  const hasAnyRequired = anyOf.length === 0 || anyOf.some((permission) => granted.has(permission));

  if (missingRequired.length === 0 && hasAnyRequired) return children;

  const missing = [...missingRequired, ...(!hasAnyRequired ? [`any of: ${anyOf.join(', ')}`] : [])];

  return (
    <section className="admin-page">
      <div className="connection-card">
        <span className="connection-card__icon">
          <Icon name="shield" size={28} />
        </span>
        <span className="eyebrow">{t('Access denied')}</span>
        <h1>{t('You do not have permission to open this module.')}</h1>
        <p>{t('Ask the salon owner to update your active role and branch access.')}</p>
        <div className="connection-card__details">
          <small>{t('Missing permissions')}</small>
          <code dir="ltr">{missing.join(', ')}</code>
        </div>
        <ActionButton onClick={() => window.history.back()} variant="secondary">
          {t('Go back')}
        </ActionButton>
      </div>
    </section>
  );
}

function isInitialSetupStatus(value: unknown): value is InitialSetupStatus {
  return Boolean(
    value &&
      typeof value === 'object' &&
      typeof (value as Partial<InitialSetupStatus>).isSetupCompleted === 'boolean',
  );
}
