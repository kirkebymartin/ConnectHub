import { Card, Group, SegmentedControl, SimpleGrid, Stack, Text, Title } from "@mantine/core";
import { BarChart } from "@mantine/charts";
import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import { api, Connection, Municipality } from "../api/client";

type ConnectionStats = {
  connectionId: string; connectionName: string;
  total: number; success: number; failed: number;
};

type MunicipalityStats = {
  municipalityId: string; municipalityName: string;
  totalTransfers: number;
  topConnections: ConnectionStats[];
};

type TopConnectionsStats = {
  windowDays: number;
  groups: MunicipalityStats[];
};

export default function DashboardPage() {
  const { t } = useTranslation();
  const [days, setDays] = useState("30");

  const municipalities = useQuery({
    queryKey: ["municipalities"],
    queryFn: async () => (await api.get<Municipality[]>("/api/municipalities")).data
  });
  const connections = useQuery({
    queryKey: ["connections"],
    queryFn: async () => (await api.get<Connection[]>("/api/connections")).data
  });
  const stats = useQuery({
    queryKey: ["stats-top-connections", days],
    queryFn: async () =>
      (await api.get<TopConnectionsStats>(`/api/stats/top-connections?days=${days}`)).data,
    refetchInterval: 60_000
  });

  return (
    <Stack gap="xl">
      <Title order={2}>{t("dashboard.title")}</Title>

      <SimpleGrid cols={{ base: 1, sm: 3 }}>
        <Card withBorder>
          <Text c="dimmed" size="sm">{t("dashboard.municipalities")}</Text>
          <Title order={2}>{municipalities.data?.length ?? "…"}</Title>
        </Card>
        <Card withBorder>
          <Text c="dimmed" size="sm">{t("dashboard.connections")}</Text>
          <Title order={2}>{connections.data?.length ?? "…"}</Title>
        </Card>
        <Card withBorder>
          <Text c="dimmed" size="sm">{t("dashboard.activeConnections")}</Text>
          <Title order={2}>{connections.data?.filter((c) => c.status === 1).length ?? "…"}</Title>
        </Card>
      </SimpleGrid>

      <Group justify="space-between" align="flex-end">
        <div>
          <Title order={3}>{t("dashboard.trafficTitle")}</Title>
          <Text c="dimmed" size="sm">{t("dashboard.trafficWindow", { days })}</Text>
        </div>
        <SegmentedControl
          value={days}
          onChange={setDays}
          data={[
            { value: "7", label: t("dashboard.window7") },
            { value: "30", label: t("dashboard.window30") },
            { value: "90", label: t("dashboard.window90") }
          ]}
        />
      </Group>

      {stats.data && stats.data.groups.length === 0 && (
        <Card withBorder>
          <Text c="dimmed">{t("dashboard.noTraffic")}</Text>
        </Card>
      )}

      <SimpleGrid cols={{ base: 1, lg: 2 }} spacing="lg">
        {stats.data?.groups.map((g) => (
          <Card key={g.municipalityId} withBorder>
            <Group justify="space-between" mb="sm">
              <Title order={4}>{g.municipalityName}</Title>
              <Text c="dimmed" size="sm">
                {t("dashboard.totalTransfers", { count: g.totalTransfers })}
              </Text>
            </Group>
            <BarChart
              h={Math.max(220, g.topConnections.length * 32 + 40)}
              orientation="vertical"
              yAxisProps={{ width: 140 }}
              data={g.topConnections.map((c) => ({
                name: c.connectionName,
                [t("dashboard.seriesSuccess")]: c.success,
                [t("dashboard.seriesFailed")]: c.failed
              }))}
              dataKey="name"
              type="stacked"
              withLegend
              series={[
                { name: t("dashboard.seriesSuccess"), color: "green.6" },
                { name: t("dashboard.seriesFailed"), color: "red.6" }
              ]}
            />
          </Card>
        ))}
      </SimpleGrid>
    </Stack>
  );
}
