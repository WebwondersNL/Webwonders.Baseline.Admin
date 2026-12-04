import { UmbControllerBase as w } from "@umbraco-cms/backoffice/class-api";
import { UMB_AUTH_CONTEXT as _ } from "@umbraco-cms/backoffice/auth";
import { g as k, c as m, b as A, W as E } from "./manifest-BK0kipJx.js";
class l extends Error {
  constructor(e, n, r) {
    super(e), this.status = n, this.errors = r, this.name = "AdminApiError";
  }
}
async function p(t, e, n, r) {
  const s = await t.getContext(_);
  if (!s)
    return { error: new l("The backoffice auth context is not available.", 0) };
  const o = async () => {
    const a = s.getOpenApiConfiguration(), c = await a.token(), u = { Accept: "application/json" };
    return c && (u.Authorization = `Bearer ${c}`), r !== void 0 && (u["Content-Type"] = "application/json"), fetch(`${a.base ?? ""}${k}${n}`, {
      method: e,
      credentials: a.credentials ?? "same-origin",
      headers: u,
      body: r !== void 0 ? JSON.stringify(r) : void 0
    });
  };
  let i;
  try {
    i = await o(), i.status === 401 && await s.validateToken() && (i = await o());
  } catch (a) {
    return { error: new l(a instanceof Error ? a.message : "Network error", 0) };
  }
  if (!i.ok) {
    let a;
    try {
      a = await i.json();
    } catch {
      a = void 0;
    }
    const c = a?.detail ?? a?.title ?? (i.statusText || `Request failed (${i.status})`);
    return { error: new l(c, i.status, a?.errors ?? void 0) };
  }
  if (i.status === 204) return {};
  try {
    return { data: await i.json() };
  } catch {
    return { error: new l("The server returned an invalid response.", i.status) };
  }
}
const C = {
  getTree(t) {
    return p(t, "GET", "/tree");
  },
  getSettings(t, e) {
    return p(t, "GET", `/settings/${encodeURIComponent(e)}`);
  },
  saveSettings(t, e, n) {
    return p(t, "PUT", `/settings/${encodeURIComponent(e)}`, { values: n });
  }
};
function T(t) {
  return t.toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-+|-+$/g, "") || "package";
}
const I = 5e3;
let d;
function q() {
  d = void 0;
}
function f(t) {
  if (!d || Date.now() - d.at > I) {
    const e = C.getTree(t).then((n) => (n.error && q(), n));
    d = { at: Date.now(), promise: e };
  }
  return d.promise;
}
function g(t) {
  return {
    entityType: m,
    unique: T(t.key),
    parent: { entityType: E, unique: null },
    name: t.name,
    icon: t.icon || "icon-folder",
    hasChildren: t.pages.length > 0,
    isFolder: !0
  };
}
function h(t) {
  const e = T(t.key);
  return t.pages.map((n) => ({
    entityType: A,
    unique: n.alias,
    parent: { entityType: m, unique: e },
    name: n.name,
    icon: n.icon || "icon-settings",
    description: n.description,
    hasChildren: !1,
    isFolder: !1
  }));
}
function y(t, e) {
  const n = e.paging, r = n?.skip ?? e.skip ?? 0, s = n?.take ?? e.take;
  return { items: s !== void 0 ? t.slice(r, r + s) : t.slice(r), total: t.length };
}
class P extends w {
  constructor(e) {
    super(e);
  }
  async getRootItems(e) {
    const { data: n, error: r } = await f(this);
    return r || !n ? { error: r } : { data: y(n.map(g), e) };
  }
  async getChildrenOf(e) {
    if (e.parent.unique === null)
      return this.getRootItems(e);
    if (e.foldersOnly)
      return { data: { items: [], total: 0 } };
    const { data: n, error: r } = await f(this);
    if (r || !n) return { error: r };
    const s = n.find((o) => T(o.key) === e.parent.unique);
    return { data: y(s ? h(s) : [], e) };
  }
  async getAncestorsOf(e) {
    const { data: n, error: r } = await f(this);
    if (r || !n) return { error: r };
    const { entityType: s, unique: o } = e.treeItem;
    for (const i of n) {
      const a = g(i);
      if (s === m && a.unique === o)
        return { data: [a] };
      if (s === A) {
        const c = h(i).find((u) => u.unique === o);
        if (c) return { data: [a, c] };
      }
    }
    return { data: [] };
  }
}
export {
  P as W,
  C as a,
  q as c,
  f as l,
  T as t
};
//# sourceMappingURL=admin-tree.data-source-Cg7z5jZr.js.map
