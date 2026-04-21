import { AppShell, Burger, Group, NavLink, SegmentedControl, Title, Button, Text } from "@mantine/core";
import { useDisclosure } from "@mantine/hooks";
import { IconBuilding, IconApps, IconPlug, IconLogout, IconKey, IconUsers, IconReportMoney } from "@tabler/icons-react";
import { Route, Routes, Link, useLocation, Navigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useAuth } from "./auth/AuthContext";
import DashboardPage from "./pages/DashboardPage";
import MunicipalitiesPage from "./pages/MunicipalitiesPage";
import ApplicationSystemsPage from "./pages/ApplicationSystemsPage";
import ConnectionsPage from "./pages/ConnectionsPage";
import NewConnectionPage from "./pages/NewConnectionPage";
import ConnectionDetailPage from "./pages/ConnectionDetailPage";
import ApiClientsPage from "./pages/ApiClientsPage";
import UsersPage from "./pages/UsersPage";
import BillingPage from "./pages/BillingPage";
import LoginPage from "./pages/LoginPage";
import { ConnectHubLogo } from "./components/ConnectHubLogo";

export default function App() {
  const [opened, { toggle }] = useDisclosure();
  const loc = useLocation();
  const auth = useAuth();
  const { t, i18n } = useTranslation();

  if (!auth.isAuthenticated) return <LoginPage />;

  // Role-scoped nav. MunicipalityAdmin-only users see the three tenant-scoped
  // pages; SystemAdmin sees everything.
  const fullNav = [
    { to: "/", label: t("nav.dashboard"), icon: IconPlug, adminOnly: true },
    { to: "/municipalities", label: t("nav.municipalities"), icon: IconBuilding, adminOnly: true },
    { to: "/application-systems", label: t("nav.applicationSystems"), icon: IconApps, adminOnly: true },
    { to: "/connections", label: t("nav.connections"), icon: IconPlug, adminOnly: false },
    { to: "/api-clients", label: t("nav.apiClients"), icon: IconKey, adminOnly: false },
    { to: "/users", label: t("nav.users"), icon: IconUsers, adminOnly: false },
    { to: "/billing", label: t("nav.billing"), icon: IconReportMoney, adminOnly: false }
  ];
  const nav = fullNav.filter((n) => auth.isSystemAdmin || !n.adminOnly);

  const currentLang = (i18n.language.split("-")[0] === "en" ? "en" : "da");
  const adminOnly = (element: JSX.Element) =>
    auth.isSystemAdmin ? element : <Navigate to="/connections" replace />;
  const landing = auth.isSystemAdmin ? <DashboardPage /> : <Navigate to="/connections" replace />;

  return (
    <AppShell
      header={{ height: 56 }}
      navbar={{ width: 240, breakpoint: "sm", collapsed: { mobile: !opened } }}
      padding="md"
    >
      <AppShell.Header>
        <Group h="100%" px="md" justify="space-between">
          <Group gap="xs">
            <Burger opened={opened} onClick={toggle} hiddenFrom="sm" size="sm" />
            <ConnectHubLogo size={28} color="var(--mantine-color-blue-6)" />
            <Title order={3}>{t("app.title")}</Title>
          </Group>
          <Group>
            <SegmentedControl
              size="xs"
              value={currentLang}
              onChange={(v) => i18n.changeLanguage(v)}
              data={[{ value: "da", label: "DA" }, { value: "en", label: "EN" }]}
            />
            <div style={{ textAlign: "right" }}>
              <Text size="sm">{auth.user?.name}</Text>
              {auth.user?.municipalityName && (
                <Text size="xs" c="dimmed">{auth.user.municipalityName}</Text>
              )}
            </div>
            <Button variant="subtle" leftSection={<IconLogout size={16} />} onClick={auth.logout}>
              {t("app.signOut")}
            </Button>
          </Group>
        </Group>
      </AppShell.Header>
      <AppShell.Navbar p="md">
        {nav.map((n) => (
          <NavLink
            key={n.to}
            component={Link}
            to={n.to}
            label={n.label}
            leftSection={<n.icon size={16} />}
            active={loc.pathname === n.to || (n.to !== "/" && loc.pathname.startsWith(n.to))}
          />
        ))}
      </AppShell.Navbar>
      <AppShell.Main>
        <Routes>
          <Route path="/" element={landing} />
          <Route path="/municipalities" element={adminOnly(<MunicipalitiesPage />)} />
          <Route path="/application-systems" element={adminOnly(<ApplicationSystemsPage />)} />
          <Route path="/connections" element={<ConnectionsPage />} />
          <Route path="/connections/new" element={<NewConnectionPage />} />
          <Route path="/connections/:id" element={<ConnectionDetailPage />} />
          <Route path="/api-clients" element={<ApiClientsPage />} />
          <Route path="/users" element={<UsersPage />} />
          <Route path="/billing" element={<BillingPage />} />
          <Route path="*" element={<Navigate to={auth.isSystemAdmin ? "/" : "/connections"} replace />} />
        </Routes>
      </AppShell.Main>
    </AppShell>
  );
}
