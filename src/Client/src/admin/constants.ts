/** Aliases and entity types shared by all parts of the Admin section (see docs/ARCHITECTURE.md). */

export const WW_ADMIN_SECTION_ALIAS = "Webwonders.Admin";
export const WW_ADMIN_SECTION_PATHNAME = "admin";

export const WW_ADMIN_MENU_ALIAS = "Webwonders.Admin.Menu";
export const WW_ADMIN_SIDEBAR_APP_ALIAS = "Webwonders.Admin.SectionSidebarApp";
export const WW_ADMIN_MENU_ITEM_ALIAS = "Webwonders.Admin.MenuItem";

export const WW_ADMIN_TREE_ALIAS = "Webwonders.Admin.Tree";
export const WW_ADMIN_TREE_REPOSITORY_ALIAS = "Webwonders.Admin.Tree.Repository";
export const WW_ADMIN_TREE_ITEM_ALIAS = "Webwonders.Admin.TreeItem";

/** Entity type of the (hidden) tree root. Client-side only. */
export const WW_ADMIN_ROOT_ENTITY_TYPE = "webwonders-admin-root";
/** Entity type of a package folder node. Client-side only. */
export const WW_ADMIN_PACKAGE_ENTITY_TYPE = "webwonders-admin-package";
/** Entity type of a settings page node (unique = settings alias). Part of the contract. */
export const WW_ADMIN_SETTINGS_ENTITY_TYPE = "webwonders-admin-settings";

export const WW_ADMIN_SETTINGS_WORKSPACE_ALIAS = "Webwonders.Admin.Workspace.Settings";
export const WW_ADMIN_SETTINGS_WORKSPACE_VIEW_ALIAS = "Webwonders.Admin.WorkspaceView.Settings";
export const WW_ADMIN_SETTINGS_WORKSPACE_ACTION_SAVE_ALIAS = "Webwonders.Admin.WorkspaceAction.Settings.Save";

export const WW_ADMIN_PACKAGE_WORKSPACE_ALIAS = "Webwonders.Admin.Workspace.Package";

export const WW_ADMIN_DASHBOARD_ALIAS = "Webwonders.Admin.Dashboard";

/** Base path of the package's Management API (relative to the backoffice server url). */
export const WW_ADMIN_API_BASE = "/umbraco/webwonders-admin/api/v1";
