import { UmbContextToken } from "@umbraco-cms/backoffice/context-api";
import { UmbDataPathPropertyValueQuery } from "@umbraco-cms/backoffice/validation";
import type { UmbWorkspaceContext } from "@umbraco-cms/backoffice/workspace";
import { WW_ADMIN_SETTINGS_ENTITY_TYPE } from "../../constants";
import type { WwAdminSettingsWorkspaceContext } from "./settings-workspace.context";

export const WW_ADMIN_SETTINGS_WORKSPACE_CONTEXT = new UmbContextToken<
    UmbWorkspaceContext,
    WwAdminSettingsWorkspaceContext
>(
    "UmbWorkspaceContext",
    undefined,
    (context): context is WwAdminSettingsWorkspaceContext =>
        context.getEntityType?.() === WW_ADMIN_SETTINGS_ENTITY_TYPE,
);

/** The validation data path of a property value; umb-property binds server messages on this path. */
export function wwAdminValueDataPath(alias: string): string {
    return `$.values[${UmbDataPathPropertyValueQuery({ alias })}].value`;
}
