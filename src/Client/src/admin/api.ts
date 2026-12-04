import { UMB_AUTH_CONTEXT } from "@umbraco-cms/backoffice/auth";
import type { UmbClassInterface } from "@umbraco-cms/backoffice/class-api";
import { WW_ADMIN_API_BASE } from "./constants";

/* ----------------------------------------------------------------------------
 * Models: these mirror the JSON shapes in docs/ARCHITECTURE.md.
 * ------------------------------------------------------------------------- */

export interface AdminTreePage {
    alias: string;
    name: string;
    icon?: string | null;
    description?: string | null;
}

export interface AdminTreePackage {
    name: string;
    icon?: string | null;
    key: string;
    pages: Array<AdminTreePage>;
}

export interface AdminConfigEntry {
    alias: string;
    value: unknown;
}

export interface AdminSettingsProperty {
    alias: string;
    label: string;
    description?: string | null;
    editorAlias: string;
    editorUiAlias: string;
    config?: Array<AdminConfigEntry> | null;
    mandatory?: boolean;
    validationRegex?: string | null;
    /** Message for a failing validationRegex (null when there is no regex). */
    validationMessage?: string | null;
}

export interface AdminSettingsGroup {
    name: string;
    properties: Array<AdminSettingsProperty>;
}

export interface AdminSettingsModel {
    alias: string;
    name: string;
    package?: string | null;
    description?: string | null;
    groups: Array<AdminSettingsGroup>;
    values: Record<string, unknown>;
}

/** Field errors, keyed by property alias (the 400 response of PUT /settings/{alias}). */
export type AdminFieldErrors = Record<string, Array<string>>;

export class AdminApiError extends Error {
    constructor(
        message: string,
        public readonly status: number,
        public readonly errors?: AdminFieldErrors,
    ) {
        super(message);
        this.name = "AdminApiError";
    }
}

export interface AdminApiResult<T> {
    data?: T;
    error?: AdminApiError;
}

/* ----------------------------------------------------------------------------
 * Transport
 *
 * The backoffice (Umbraco 17) keeps the access token in an httpOnly cookie.
 * The auth context's OpenAPI configuration gives us the server url, the
 * credentials mode ('include', so the cookie is sent) and the bearer value
 * ('[redacted]', which the server swaps for the cookie token). On a 401 we ask
 * the auth context to refresh the token once and retry.
 * ------------------------------------------------------------------------- */

export type ContextHost = Pick<UmbClassInterface, "getContext">;

async function request<T>(
    host: ContextHost,
    method: "GET" | "PUT",
    path: string,
    body?: unknown,
): Promise<AdminApiResult<T>> {
    const auth = await host.getContext(UMB_AUTH_CONTEXT);
    if (!auth) {
        return { error: new AdminApiError("The backoffice auth context is not available.", 0) };
    }

    const send = async () => {
        const config = auth.getOpenApiConfiguration();
        const token = await config.token();
        const headers: Record<string, string> = { Accept: "application/json" };
        if (token) headers.Authorization = `Bearer ${token}`;
        if (body !== undefined) headers["Content-Type"] = "application/json";

        return fetch(`${config.base ?? ""}${WW_ADMIN_API_BASE}${path}`, {
            method,
            credentials: config.credentials ?? "same-origin",
            headers,
            body: body !== undefined ? JSON.stringify(body) : undefined,
        });
    };

    let response: Response;
    try {
        response = await send();
        if (response.status === 401 && (await auth.validateToken())) {
            response = await send();
        }
    } catch (e) {
        return { error: new AdminApiError(e instanceof Error ? e.message : "Network error", 0) };
    }

    if (!response.ok) {
        let json: { errors?: AdminFieldErrors; title?: string; detail?: string } | undefined;
        try {
            json = await response.json();
        } catch {
            json = undefined;
        }
        const message = json?.detail ?? json?.title ?? (response.statusText || `Request failed (${response.status})`);
        return { error: new AdminApiError(message, response.status, json?.errors ?? undefined) };
    }

    if (response.status === 204) return {};

    try {
        return { data: (await response.json()) as T };
    } catch {
        return { error: new AdminApiError("The server returned an invalid response.", response.status) };
    }
}

/* ----------------------------------------------------------------------------
 * Endpoints
 * ------------------------------------------------------------------------- */

export const adminApi = {
    getTree(host: ContextHost) {
        return request<Array<AdminTreePackage>>(host, "GET", "/tree");
    },
    getSettings(host: ContextHost, alias: string) {
        return request<AdminSettingsModel>(host, "GET", `/settings/${encodeURIComponent(alias)}`);
    },
    saveSettings(host: ContextHost, alias: string, values: Record<string, unknown>) {
        return request<AdminSettingsModel>(host, "PUT", `/settings/${encodeURIComponent(alias)}`, { values });
    },
};

/* ----------------------------------------------------------------------------
 * Helpers
 * ------------------------------------------------------------------------- */

/**
 * Turns a package key (e.g. "pkg:SEO Toolkit") into a value that is safe to use as a
 * tree `unique` and in backoffice URLs (e.g. "pkg-seo-toolkit").
 */
export function toPackageUnique(key: string): string {
    const slug = key
        .toLowerCase()
        .replace(/[^a-z0-9]+/g, "-")
        .replace(/^-+|-+$/g, "");
    return slug || "package";
}
