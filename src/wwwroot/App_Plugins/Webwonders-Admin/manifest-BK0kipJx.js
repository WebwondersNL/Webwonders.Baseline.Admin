import { UmbSubmitWorkspaceAction as m } from "@umbraco-cms/backoffice/workspace";
const i = "Webwonders.Admin", d = "admin", e = "Webwonders.Admin.Menu", r = "Webwonders.Admin.SectionSidebarApp", W = "Webwonders.Admin.MenuItem", a = "Webwonders.Admin.Tree", t = "Webwonders.Admin.Tree.Repository", _ = "Webwonders.Admin.TreeItem", c = "webwonders-admin-root", s = "webwonders-admin-package", o = "webwonders-admin-settings", n = "Webwonders.Admin.Workspace.Settings", p = "Webwonders.Admin.WorkspaceView.Settings", I = "Webwonders.Admin.WorkspaceAction.Settings.Save", b = "Webwonders.Admin.Workspace.Package", S = "Webwonders.Admin.Dashboard", l = "/umbraco/webwonders-admin/api/v1", A = [{ alias: "Umb.Condition.SectionAlias", match: i }], T = [
  // Section --------------------------------------------------------------
  {
    type: "section",
    alias: i,
    name: "Webwonders Admin Section",
    weight: 50,
    meta: {
      label: "Admin",
      pathname: d
    },
    conditions: [{ alias: "Umb.Condition.SectionUserPermission", match: i }]
  },
  {
    type: "dashboard",
    alias: S,
    name: "Webwonders Admin Dashboard",
    element: () => import("./admin-dashboard.element-DkjLbnhR.js"),
    weight: 100,
    meta: {
      label: "Admin",
      pathname: "overview"
    },
    conditions: A
  },
  // Sidebar menu with the tree ---------------------------------------------
  {
    type: "menu",
    alias: e,
    name: "Webwonders Admin Menu"
  },
  {
    type: "sectionSidebarApp",
    kind: "menu",
    alias: r,
    name: "Webwonders Admin Sidebar Menu",
    weight: 100,
    meta: {
      label: "Admin",
      menu: e
    },
    conditions: A
  },
  {
    type: "menuItem",
    kind: "tree",
    alias: W,
    name: "Webwonders Admin Tree Menu Item",
    weight: 100,
    meta: {
      label: "Admin",
      menus: [e],
      treeAlias: a,
      hideTreeRoot: !0
    }
  },
  {
    type: "repository",
    alias: t,
    name: "Webwonders Admin Tree Repository",
    api: () => import("./admin-tree.repository-Cg7DNntW.js")
  },
  {
    type: "tree",
    kind: "default",
    alias: a,
    name: "Webwonders Admin Tree",
    meta: {
      repositoryAlias: t
    }
  },
  {
    type: "treeItem",
    kind: "default",
    alias: _,
    name: "Webwonders Admin Tree Item",
    forEntityTypes: [c, s, o]
  },
  // Settings page workspace ------------------------------------------------
  {
    type: "workspace",
    kind: "routable",
    alias: n,
    name: "Webwonders Admin Settings Workspace",
    api: () => import("./settings-workspace.context-BXiXpI5M.js"),
    meta: {
      entityType: o
    }
  },
  {
    type: "workspaceView",
    alias: p,
    name: "Webwonders Admin Settings Workspace View",
    element: () => import("./settings-workspace-view.element-BhLj-krc.js"),
    weight: 100,
    meta: {
      label: "Settings",
      pathname: "settings",
      icon: "icon-settings"
    },
    conditions: [{ alias: "Umb.Condition.WorkspaceAlias", match: n }]
  },
  {
    type: "workspaceAction",
    kind: "default",
    alias: I,
    name: "Webwonders Admin Save Settings Workspace Action",
    api: m,
    weight: 100,
    meta: {
      label: "#buttons_save",
      look: "primary",
      color: "positive"
    },
    conditions: [{ alias: "Umb.Condition.WorkspaceAlias", match: n }]
  },
  // Package folder workspace (overview of the package's pages) --------------
  {
    type: "workspace",
    kind: "routable",
    alias: b,
    name: "Webwonders Admin Package Workspace",
    api: () => import("./package-workspace.context-ybp9jruQ.js"),
    meta: {
      entityType: s
    }
  }
];
export {
  c as W,
  n as a,
  o as b,
  s as c,
  W as d,
  b as e,
  d as f,
  l as g,
  T as m
};
//# sourceMappingURL=manifest-BK0kipJx.js.map
