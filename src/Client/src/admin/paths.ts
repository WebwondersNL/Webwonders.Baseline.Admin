import { UMB_WORKSPACE_EDIT_PATH_PATTERN } from "@umbraco-cms/backoffice/workspace";
import {
    WW_ADMIN_PACKAGE_ENTITY_TYPE,
    WW_ADMIN_SECTION_PATHNAME,
    WW_ADMIN_SETTINGS_ENTITY_TYPE,
} from "./constants";

/** Absolute backoffice path to the workspace of a settings page. */
export function settingsPagePath(alias: string): string {
    return UMB_WORKSPACE_EDIT_PATH_PATTERN.generateAbsolute({
        sectionName: WW_ADMIN_SECTION_PATHNAME,
        entityType: WW_ADMIN_SETTINGS_ENTITY_TYPE,
        unique: alias,
    });
}

/** Absolute backoffice path to the overview of a package folder. */
export function packagePath(packageUnique: string): string {
    return UMB_WORKSPACE_EDIT_PATH_PATTERN.generateAbsolute({
        sectionName: WW_ADMIN_SECTION_PATHNAME,
        entityType: WW_ADMIN_PACKAGE_ENTITY_TYPE,
        unique: packageUnique,
    });
}
