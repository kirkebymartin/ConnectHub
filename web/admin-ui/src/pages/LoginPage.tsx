import { Alert, Button, Card, PasswordInput, Stack, TextInput, Title, Text, SegmentedControl, Group } from "@mantine/core";
import { useForm } from "@mantine/form";
import { useTranslation, Trans } from "react-i18next";
import { useAuth } from "../auth/AuthContext";
import { ConnectHubLogo } from "../components/ConnectHubLogo";

export default function LoginPage() {
  const auth = useAuth();
  const { t, i18n } = useTranslation();
  const form = useForm({
    initialValues: { username: "admin@connecthub.local", password: "" }
  });

  const currentLang = (i18n.language.split("-")[0] === "en" ? "en" : "da");

  return (
    <Stack align="center" mt={80}>
      <Group gap="xs">
        <ConnectHubLogo size={36} color="var(--mantine-color-blue-6)" />
        <Title order={2}>{t("login.title")}</Title>
        <SegmentedControl
          size="xs"
          value={currentLang}
          onChange={(v) => i18n.changeLanguage(v)}
          data={[{ value: "da", label: "DA" }, { value: "en", label: "EN" }]}
        />
      </Group>
      <Card withBorder w={360}>
        <form onSubmit={form.onSubmit(async (v) => {
          try { await auth.login(v.username, v.password); } catch { /* shown below */ }
        })}>
          <Stack>
            <TextInput label={t("common.email")} required autoComplete="username" {...form.getInputProps("username")} />
            <PasswordInput label={t("common.password")} required autoComplete="current-password" {...form.getInputProps("password")} />
            {auth.error && <Alert color="red">{auth.error}</Alert>}
            <Button type="submit" loading={auth.isLoading}>{t("login.submit")}</Button>
            <Text c="dimmed" size="xs" ta="center">
              <Trans i18nKey="login.seededHint" components={{ c: <code /> }} />
            </Text>
          </Stack>
        </form>
      </Card>
    </Stack>
  );
}
