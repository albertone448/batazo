type CsrfTokenResponse = {
  token: string;
};

let cachedToken: string | null = null;
let pendingRequest: Promise<string> | null = null;

async function fetchCsrfToken(): Promise<string> {
  const response = await fetch('/api/auth/csrf', {
    method: 'GET',
    credentials: 'same-origin',
  });

  if (!response.ok) {
    throw new Error(`Failed to fetch CSRF token: HTTP ${response.status}`);
  }

  const data = (await response.json()) as CsrfTokenResponse;
  cachedToken = data.token;
  return data.token;
}

export async function getCsrfToken(): Promise<string> {
  if (cachedToken) {
    return cachedToken;
  }

  if (!pendingRequest) {
    pendingRequest = fetchCsrfToken().finally(() => {
      pendingRequest = null;
    });
  }

  return pendingRequest;
}

// ASP.NET Core binds antiforgery tokens to the current user identity, so any
// sign-in, sign-up or sign-out invalidates the cached token.
export function clearCsrfToken(): void {
  cachedToken = null;
}
