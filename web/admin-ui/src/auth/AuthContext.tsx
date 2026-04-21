import { createContext, useContext, useEffect, useMemo, useState, ReactNode } from "react";
import axios from "axios";

type AuthUser = {
  id?: string;
  name: string;
  email?: string;
  displayName?: string;
  municipalityId?: string;
  municipalityName?: string;
  roles: string[];
};

type AuthState = {
  accessToken: string | null;
  user: AuthUser | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  error: string | null;
  isSystemAdmin: boolean;
  isMunicipalityAdmin: boolean;
  login: (username: string, password: string) => Promise<void>;
  logout: () => void;
};

const AuthContext = createContext<AuthState | null>(null);

const STORAGE_KEY = "connecthub.session";

type Session = { accessToken: string; expiresAt: number; user: AuthUser };

function loadSession(): Session | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    const s = JSON.parse(raw) as Session;
    if (s.expiresAt < Date.now()) {
      localStorage.removeItem(STORAGE_KEY);
      return null;
    }
    // Older sessions may not have the roles field — normalise.
    s.user.roles ??= [];
    return s;
  } catch {
    return null;
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(loadSession());
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (session) localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    else localStorage.removeItem(STORAGE_KEY);
  }, [session]);

  const login = async (username: string, password: string) => {
    setIsLoading(true);
    setError(null);
    try {
      const body = new URLSearchParams({
        grant_type: "password",
        client_id: "connecthub-admin-spa",
        username,
        password,
        scope: "openid profile email api offline_access"
      });
      const base = import.meta.env.VITE_AUTH_AUTHORITY ?? "";
      const tokenRes = await axios.post(`${base}/connect/token`, body, {
        headers: { "Content-Type": "application/x-www-form-urlencoded" }
      });

      const accessToken = tokenRes.data.access_token as string;
      const expiresAt = Date.now() + (tokenRes.data.expires_in ?? 3600) * 1000;

      // Fetch the user's profile + roles so the SPA can gate nav / routes.
      const meRes = await axios.get(`${base}/api/me`, {
        headers: { Authorization: `Bearer ${accessToken}` }
      });
      const me = meRes.data;

      setSession({
        accessToken,
        expiresAt,
        user: {
          id: me.id,
          name: me.displayName ?? me.userName ?? username,
          email: me.email,
          displayName: me.displayName,
          municipalityId: me.municipalityId ?? undefined,
          municipalityName: me.municipalityName ?? undefined,
          roles: me.roles ?? []
        }
      });
    } catch (e: any) {
      setError(e?.response?.data?.error_description ?? e?.response?.data?.error ?? "Login failed");
      throw e;
    } finally {
      setIsLoading(false);
    }
  };

  const logout = () => setSession(null);

  const roles = session?.user?.roles ?? [];
  const isSystemAdmin = roles.includes("SystemAdmin");
  const isMunicipalityAdmin = roles.includes("MunicipalityAdmin") && !isSystemAdmin;

  const value = useMemo<AuthState>(() => ({
    accessToken: session?.accessToken ?? null,
    user: session?.user ?? null,
    isAuthenticated: !!session,
    isLoading,
    error,
    isSystemAdmin,
    isMunicipalityAdmin,
    login,
    logout
  }), [session, isLoading, error, isSystemAdmin, isMunicipalityAdmin]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth must be used inside AuthProvider");
  return ctx;
}

export function getStoredAccessToken(): string | null {
  return loadSession()?.accessToken ?? null;
}
