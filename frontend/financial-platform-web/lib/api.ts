/**
 * Minimal dependency-free API client for the Financial Platform backend.
 *
 * Every endpoint returns the `ApiResponse<T>` envelope:
 *   { success, message?, data?, error? }
 * where `error` is `{ statusCode, message, validationErrors? }`.
 */

export const API_BASE_URL =
  process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5150";

export interface ApiValidationError {
  field: string;
  message: string;
}

export interface ApiErrorPayload {
  statusCode: number;
  message: string;
  validationErrors?: ApiValidationError[] | null;
}

export interface ApiResponseEnvelope<T> {
  success: boolean;
  message?: string | null;
  data?: T;
  error?: ApiErrorPayload | null;
}

/** Thrown when a request fails (network error, non-success envelope, or HTTP error). */
export class ApiRequestError extends Error {
  readonly statusCode: number;
  readonly validationErrors: ApiValidationError[];

  constructor(
    message: string,
    options: {
      statusCode?: number;
      validationErrors?: ApiValidationError[];
      cause?: unknown;
    } = {},
  ) {
    super(message, { cause: options.cause });
    this.name = "ApiRequestError";
    this.statusCode = options.statusCode ?? 0;
    this.validationErrors = options.validationErrors ?? [];
  }
}

const NETWORK_ERROR_MESSAGE = "Unable to reach the server. Please try again.";

export interface AuthRefreshHooks {
  refresh: () => Promise<string | null>;
}

let authRefreshHooks: AuthRefreshHooks | null = null;

export function configureAuthRefresh(hooks: AuthRefreshHooks): void {
  authRefreshHooks = hooks;
}

function isAuthEndpoint(path: string): boolean {
  return (
    path.startsWith("/api/auth/login") ||
    path.startsWith("/api/auth/register") ||
    path.startsWith("/api/auth/refresh") ||
    path.startsWith("/api/auth/logout")
  );
}

async function request<T>(
  method: "GET" | "POST",
  path: string,
  options: { body?: unknown; token?: string | null; _retried?: boolean } = {},
): Promise<T> {
  const headers: Record<string, string> = {};
  if (method === "POST") {
    headers["Content-Type"] = "application/json";
  }
  if (options.token) {
    headers["Authorization"] = `Bearer ${options.token}`;
  }

  let response: Response;
  try {
    response = await fetch(`${API_BASE_URL}${path}`, {
      method,
      headers,
      body: method === "POST" ? JSON.stringify(options.body ?? {}) : undefined,
    });
  } catch (cause) {
    throw new ApiRequestError(NETWORK_ERROR_MESSAGE, { cause });
  }

  if (
    response.status === 401 &&
    options.token &&
    !options._retried &&
    !isAuthEndpoint(path) &&
    authRefreshHooks
  ) {
    const freshToken = await authRefreshHooks.refresh();
    if (freshToken) {
      return request<T>(method, path, {
        ...options,
        token: freshToken,
        _retried: true,
      });
    }
  }

  let envelope: ApiResponseEnvelope<T> | null = null;
  try {
    envelope = (await response.json()) as ApiResponseEnvelope<T>;
  } catch {
    // Non-JSON body handled below.
  }

  if (!response.ok || !envelope || !envelope.success) {
    const error = envelope?.error;
    const message =
      error?.message ??
      envelope?.message ??
      (response.status === 401
        ? "Your session has expired. Please sign in again."
        : NETWORK_ERROR_MESSAGE);
    throw new ApiRequestError(message, {
      statusCode: error?.statusCode ?? response.status,
      validationErrors: error?.validationErrors ?? [],
    });
  }

  if (envelope.data === undefined || envelope.data === null) {
    throw new ApiRequestError("The server returned an unexpected response.", {
      statusCode: response.status,
    });
  }

  return envelope.data;
}

export function getJson<T>(path: string, token?: string | null): Promise<T> {
  return request<T>("GET", path, { token });
}

export function postJson<T>(
  path: string,
  body?: unknown,
  token?: string | null,
): Promise<T> {
  return request<T>("POST", path, { body, token });
}
