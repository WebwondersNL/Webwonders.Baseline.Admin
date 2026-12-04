import { UmbSubmitWorkspaceAction } from "@umbraco-cms/backoffice/workspace";
import {
    WW_ADMIN_DASHBOARD_ALIAS,
    WW_ADMIN_MENU_ALIAS,
    WW_ADMIN_MENU_ITEM_ALIAS,
    WW_ADMIN_PACKAGE_ENTITY_TYPE,
    WW_ADMIN_PACKAGE_WORKSPACE_ALIAS,
    WW_ADMIN_ROOT_ENTITY_TYPE,
    WW_ADMIN_SECTION_ALIAS,
    WW_ADMIN_SECTION_PATHNAME,
    WW_ADMIN_SETTINGS_ENTITY_TYPE,
    WW_ADMIN_SETTINGS_WORKSPACE_ACTION_SAVE_ALIAS,
    WW_ADMIN_SETTINGS_WORKSPACE_ALIAS,
    WW_ADMIN_SETTINGS_WORKSPACE_VIEW_ALIAS,
    WW_ADMIN_SIDEBAR_APP_ALIAS,
    WW_ADMIN_TREE_ALIAS,
    WW_ADMIN_TREE_ITEM_ALIAS,
    WW_ADMIN_TREE_REPOSITORY_ALIAS,
} from "./constants";

const SECTION_CONDITION = [{ alias: "Umb.Condition.SectionAlias", match: WW_ADMIN_SECTION_ALIAS }];

export const manifests: Array<UmbExtensionManifest> = [
    // Section --------------------------------------------------------------
    {
        type: "section",
        alias: WW_ADMIN_SECTION_ALIAS,
        name: "Webwonders Admin Section",
        weight: 50,
        meta: {
            label: "Admin",
            pathname: WW_ADMIN_SECTION_PATHNAME,
        },
        conditions: [{ alias: "Umb.Condition.SectionUserPermission", match: WW_ADMIN_SECTION_ALIAS }],
    },
    {
        type: "dashboard",
        alias: WW_ADMIN_DASHBOARD_ALIAS,
        name: "Webwonders Admin Dashboard",
        element: () => import("./dashboard/admin-dashboard.element"),
        weight: 100,
        meta: {
            label: "Admin",
            pathname: "overview",
        },
        conditions: SECTION_CONDITION,
    },

    // Sidebar menu with the tree ---------------------------------------------
    {
        type: "menu",
        alias: WW_ADMIN_MENU_ALIAS,
        name: "Webwonders Admin Menu",
    },
    {
        type: "sectionSidebarApp",
        kind: "menu",
        alias: WW_ADMIN_SIDEBAR_APP_ALIAS,
        name: "Webwonders Admin Sidebar Menu",
        weight: 100,
        meta: {
            label: "Admin",
            menu: WW_ADMIN_MENU_ALIAS,
        },
        conditions: SECTION_CONDITION,
    },
    {
        type: "menuItem",
        kind: "tree",
        alias: WW_ADMIN_MENU_ITEM_ALIAS,
        name: "Webwonders Admin Tree Menu Item",
        weight: 100,
        meta: {
            label: "Admin",
            menus: [WW_ADMIN_MENU_ALIAS],
            treeAlias: WW_ADMIN_TREE_ALIAS,
            hideTreeRoot: true,
        },
    },
    {
        type: "repository",
        alias: WW_ADMIN_TREE_REPOSITORY_ALIAS,
        name: "Webwonders Admin Tree Repository",
        api: () => import("./tree/admin-tree.repository"),
    },
    {
        type: "tree",
        kind: "default",
        alias: WW_ADMIN_TREE_ALIAS,
        name: "Webwonders Admin Tree",
        meta: {
            repositoryAlias: WW_ADMIN_TREE_REPOSITORY_ALIAS,
        },
    },
    {
        type: "treeItem",
        kind: "default",
        alias: WW_ADMIN_TREE_ITEM_ALIAS,
        name: "Webwonders Admin Tree Item",
        forEntityTypes: [WW_ADMIN_ROOT_ENTITY_TYPE, WW_ADMIN_PACKAGE_ENTITY_TYPE, WW_ADMIN_SETTINGS_ENTITY_TYPE],
    },

    // Settings page workspace ------------------------------------------------
    {
        type: "workspace",
        kind: "routable",
        alias: WW_ADMIN_SETTINGS_WORKSPACE_ALIAS,
        name: "Webwonders Admin Settings Workspace",
        api: () => import("./workspace/settings/settings-workspace.context"),
        meta: {
            entityType: WW_ADMIN_SETTINGS_ENTITY_TYPE,
        },
    },
    {
        type: "workspaceView",
        alias: WW_ADMIN_SETTINGS_WORKSPACE_VIEW_ALIAS,
        name: "Webwonders Admin Settings Workspace View",
        element: () => import("./workspace/settings/settings-workspace-view.element"),
        weight: 100,
        meta: {
            label: "Settings",
            pathname: "settings",
            icon: "icon-settings",
        },
        conditions: [{ alias: "Umb.Condition.WorkspaceAlias", match: WW_ADMIN_SETTINGS_WORKSPACE_ALIAS }],
    },
    {
        type: "workspaceAction",
        kind: "default",
        alias: WW_ADMIN_SETTINGS_WORKSPACE_ACTION_SAVE_ALIAS,
        name: "Webwonders Admin Save Settings Workspace Action",
        api: UmbSubmitWorkspaceAction,
        weight: 100,
        meta: {
            label: "#buttons_save",
            look: "primary",
            color: "positive",
        },
        conditions: [{ alias: "Umb.Condition.WorkspaceAlias", match: WW_ADMIN_SETTINGS_WORKSPACE_ALIAS }],
    },

    // Package folder workspace (overview of the package's pages) --------------
    {
        type: "workspace",
        kind: "routable",
        alias: WW_ADMIN_PACKAGE_WORKSPACE_ALIAS,
        name: "Webwonders Admin Package Workspace",
        api: () => import("./workspace/package/package-workspace.context"),
        meta: {
            entityType: WW_ADMIN_PACKAGE_ENTITY_TYPE,
        },
    },
];
