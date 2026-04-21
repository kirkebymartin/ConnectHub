import { useEffect } from "react";
import { useAuth } from "react-oidc-context";
import { useNavigate } from "react-router-dom";
import { Text } from "@mantine/core";

export default function OauthCallbackPage() {
  const auth = useAuth();
  const nav = useNavigate();

  useEffect(() => {
    if (auth.isAuthenticated) nav("/", { replace: true });
  }, [auth.isAuthenticated, nav]);

  return <Text p="xl">Completing sign in…</Text>;
}
