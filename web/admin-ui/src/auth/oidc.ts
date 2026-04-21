import { WebStorageStateStore } from "oidc-client-ts";

const authority = import.meta.env.VITE_AUTH_AUTHORITY ?? "http://localhost:5000";

export const oidcConfig = {
  authority,
  client_id: "connecthub-admin-spa",
  redirect_uri: `${window.location.origin}/oauth/callback`,
  post_logout_redirect_uri: `${window.location.origin}/`,
  response_type: "code",
  scope: "openid profile email api offline_access",
  userStore: new WebStorageStateStore({ store: window.localStorage })
};
