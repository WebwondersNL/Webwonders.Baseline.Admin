import { UmbContextToken } from "@umbraco-cms/backoffice/context-api";
import type { UmbWorkspaceContext } from "@umbraco-cms/backoffice/workspace";
import { WW_ADMIN_PACKAGE_ENTITY_TYPE } from "../../constants";
import type { WwAdminPackageWorkspaceContext } from "./package-workspace.context";

export const WW_ADMIN_PACKAGE_WORKSPACE_CONTEXT = new UmbContextToken<UmbWorkspaceContext, WwAdminPackageWorkspaceContext>(
    "UmbWorkspaceContext",
    undefined,
    (context): context is WwAdminPackageWorkspaceContext => context.getEntityType?.() === WW_ADMIN_PACKAGE_ENTITY_TYPE,
);
