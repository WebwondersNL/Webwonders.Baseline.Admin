import type { UmbTreeItemModel, UmbTreeRootModel } from "@umbraco-cms/backoffice/tree";
import type {
    WW_ADMIN_PACKAGE_ENTITY_TYPE,
    WW_ADMIN_ROOT_ENTITY_TYPE,
    WW_ADMIN_SETTINGS_ENTITY_TYPE,
} from "../constants";

export interface WwAdminTreeItemModel extends UmbTreeItemModel {
    entityType: typeof WW_ADMIN_PACKAGE_ENTITY_TYPE | typeof WW_ADMIN_SETTINGS_ENTITY_TYPE;
    description?: string | null;
}

export interface WwAdminTreeRootModel extends UmbTreeRootModel {
    entityType: typeof WW_ADMIN_ROOT_ENTITY_TYPE;
}
