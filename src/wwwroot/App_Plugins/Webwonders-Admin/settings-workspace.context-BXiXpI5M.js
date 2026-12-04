import { UmbEntityContext as _ } from "@umbraco-cms/backoffice/entity";
import { UMB_SECTION_SIDEBAR_MENU_SECTION_CONTEXT as b } from "@umbraco-cms/backoffice/menu";
import { UMB_NOTIFICATION_CONTEXT as c } from "@umbraco-cms/backoffice/notification";
import { UmbStringState as m, UmbObjectState as g, UmbBooleanState as y } from "@umbraco-cms/backoffice/observable-api";
import { linkEntityExpansionEntries as w } from "@umbraco-cms/backoffice/utils";
import { UmbValidationContext as E } from "@umbraco-cms/backoffice/validation";
import { UmbSubmittableWorkspaceContextBase as T } from "@umbraco-cms/backoffice/workspace";
import { a as v, l as S, t as A, c as N } from "./admin-tree.data-source-Cg7z5jZr.js";
import { a as O, b as u, W as k, c as C, d as V } from "./manifest-BK0kipJx.js";
import { nothing as p, html as h, css as x, state as d, customElement as I } from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement as W } from "@umbraco-cms/backoffice/lit-element";
import { UmbTextStyles as M } from "@umbraco-cms/backoffice/style";
import { W as P, w as f } from "./settings-workspace.context-token-CDDYYC8L.js";
var U = Object.defineProperty, q = Object.getOwnPropertyDescriptor, l = (o, e, t, s) => {
  for (var i = s > 1 ? void 0 : s ? q(e, t) : e, a = o.length - 1, r; a >= 0; a--)
    (r = o[a]) && (i = (s ? r(e, t, i) : r(i)) || i);
  return s && i && U(e, t, i), i;
};
let n = class extends W {
  constructor() {
    super(), this._loading = !1, this.consumeContext(P, (o) => {
      o && (this.observe(o.name, (e) => this._name = e, "_name"), this.observe(o.packageName, (e) => this._package = e, "_package"), this.observe(o.description, (e) => this._description = e, "_description"), this.observe(o.loading, (e) => this._loading = e, "_loading"));
    });
  }
  render() {
    return h`
            <umb-workspace-editor ?loading=${this._loading}>
                <div id="header" slot="header">
                    <h3 id="name">${this._name ?? ""}</h3>
                    ${this._package || this._description ? h`<div id="meta">
                              ${this._package ? h`<span id="package">${this._package}</span>` : p}
                              ${this._package && this._description ? h`<span aria-hidden="true">&middot;</span>` : p}
                              ${this._description ? h`<span>${this._description}</span>` : p}
                          </div>` : p}
                </div>
            </umb-workspace-editor>
        `;
  }
};
n.styles = [
  M,
  x`
            :host {
                display: block;
                width: 100%;
                height: 100%;
            }
            #header {
                display: flex;
                flex-direction: column;
                justify-content: center;
                min-width: 0;
                padding: 0 var(--uui-size-space-2);
            }
            #name {
                margin: 0;
                white-space: nowrap;
                overflow: hidden;
                text-overflow: ellipsis;
            }
            #meta {
                display: flex;
                gap: var(--uui-size-space-2);
                color: var(--uui-color-text-alt);
                font-size: var(--uui-type-small-size);
                white-space: nowrap;
                overflow: hidden;
                text-overflow: ellipsis;
            }
            #package {
                font-weight: 600;
            }
        `
];
l([
  d()
], n.prototype, "_name", 2);
l([
  d()
], n.prototype, "_package", 2);
l([
  d()
], n.prototype, "_description", 2);
l([
  d()
], n.prototype, "_loading", 2);
n = l([
  I("ww-admin-settings-workspace-editor")
], n);
class J extends T {
  constructor(e) {
    super(e, O), this.#o = new _(this), this.#i = new E(this), this.#t = new m(void 0), this.unique = this.#t.asObservable(), this.#e = new g(void 0), this.data = this.#e.asObservable(), this.name = this.#e.asObservablePart((t) => t?.name), this.packageName = this.#e.asObservablePart((t) => t?.package), this.description = this.#e.asObservablePart((t) => t?.description), this.groups = this.#e.asObservablePart((t) => t?.groups ?? []), this.values = this.#e.asObservablePart((t) => t?.values ?? {}), this.#a = new y(!1), this.loading = this.#a.asObservable(), this.#r = new m(void 0), this.loadError = this.#r.asObservable(), this.#s = new g([]), this.generalErrors = this.#s.asObservable(), this.addValidationContext(this.#i), this.consumeContext(b, (t) => {
      this.#n = t;
      const s = this.#t.getValue();
      s && this.#h(s);
    }), this.#o.setEntityType(u), this.routes.setRoutes([
      {
        path: "edit/:unique",
        component: n,
        setup: (t, s) => {
          const i = decodeURIComponent(s.match.params.unique);
          this.load(i);
        }
      }
    ]);
  }
  #o;
  #i;
  #t;
  #e;
  #a;
  #r;
  #s;
  #n;
  resetState() {
    super.resetState(), this.#e.setValue(void 0), this.#r.setValue(void 0), this.#s.setValue([]);
  }
  async load(e) {
    this.resetState(), this.#t.setValue(e), this.#o.setUnique(e), this.#a.setValue(!0);
    const { data: t, error: s } = await v.getSettings(this, e);
    if (this.#a.setValue(!1), s || !t) {
      this.#r.setValue(
        s?.status === 404 ? `No settings page with the alias "${e}" is registered.` : s?.message ?? "The settings could not be loaded."
      );
      return;
    }
    this.#e.setValue(this.#l(t)), this.#h(e);
  }
  /**
   * Opens the package folder of this page in the sidebar tree, so the page is visible when it is
   * opened by URL (deep link or reload), like the core menu structure contexts do.
   */
  async #h(e) {
    if (!this.#n) return;
    const { data: t } = await S(this), s = t?.find((a) => a.pages.some((r) => r.alias === e));
    if (!s || this.#t.getValue() !== e) return;
    const i = w([
      { entityType: k, unique: null },
      { entityType: C, unique: A(s.key) },
      { entityType: u, unique: e }
    ]).filter((a) => a.unique !== e).map((a) => ({ ...a, menuItemAlias: V }));
    this.#n.expansion.expandItems(i);
  }
  /** Make sure every property has a key in `values`, so the dataset is complete. */
  #l(e) {
    const t = { ...e.values ?? {} };
    for (const s of e.groups ?? [])
      for (const i of s.properties)
        i.alias in t || (t[i.alias] = void 0);
    return { ...e, groups: e.groups ?? [], values: t };
  }
  setValues(e) {
    const t = this.#e.getValue();
    t && this.#e.update({ values: { ...t.values, ...e } });
  }
  getUnique() {
    return this.#t.getValue();
  }
  getEntityType() {
    return u;
  }
  getData() {
    return this.#e.getValue();
  }
  getName() {
    return this.#e.getValue()?.name;
  }
  /**
   * `umb-property` only checks `mandatory` in the browser (Umbraco does not run `regEx` client-side),
   * so the regex check is done here, before validation. Its errors are added as "server" messages
   * on the property's data path: they show next to the property and are cleared as soon as its value
   * changes. Old server messages are removed first, so a stale error never blocks a retry (the server
   * validates again anyway).
   */
  async requestSubmit() {
    return this.#i.messages.removeMessagesByType("server"), this.#s.setValue([]), this.#p(), super.requestSubmit();
  }
  #p() {
    const e = this.#e.getValue();
    if (e)
      for (const t of e.groups.flatMap((s) => s.properties)) {
        if (!t.validationRegex) continue;
        let s;
        try {
          s = new RegExp(t.validationRegex);
        } catch {
          continue;
        }
        const i = e.values[t.alias];
        (Array.isArray(i) ? i : [i]).filter(
          (r) => typeof r == "string" && r.length > 0
        ).some((r) => !s.test(r)) && this.#i.messages.addMessages("server", f(t.alias), [
          t.validationMessage ?? `${t.label} is not valid`
        ]);
      }
  }
  async submit() {
    const e = this.#e.getValue(), t = this.#t.getValue();
    if (!e || !t) throw new Error("Nothing to save.");
    const s = await this.getContext(c);
    this.#s.setValue([]), this.#i.messages.removeMessagesByType("server");
    const { data: i, error: a } = await v.saveSettings(this, t, e.values);
    if (a || !i)
      throw a?.status === 400 && a.errors ? (this.#d(a.errors), s?.peek("danger", {
        data: {
          headline: `${e.name} was not saved`,
          message: "Please correct the highlighted fields."
        }
      })) : s?.peek("danger", {
        data: {
          headline: `${e.name} was not saved`,
          message: a?.message ?? "An unknown error occurred."
        }
      }), a ?? new Error("Save failed");
    this.#e.setValue(this.#l(i)), N(), s?.peek("positive", {
      data: { headline: "Saved", message: `${i.name} has been saved.` }
    });
  }
  async invalidSubmit(e) {
    return (await this.getContext(c))?.peek("warning", {
      data: {
        headline: "Not saved",
        message: "Some fields are not valid. Please correct them and save again."
      }
    }), super.invalidSubmit(e);
  }
  #d(e) {
    const t = new Set(
      (this.#e.getValue()?.groups ?? []).flatMap((i) => i.properties.map((a) => a.alias))
    ), s = [];
    for (const [i, a] of Object.entries(e)) {
      const r = this.#u(i, t);
      r ? this.#i.messages.addMessages("server", f(r), a) : s.push(...a);
    }
    this.#s.setValue(s);
  }
  /** Server keys are camelCase aliases; be lenient about casing and a "values." prefix. */
  #u(e, t) {
    const s = e.replace(/^\$?\.?values\./i, "");
    if (t.has(s)) return s;
    const i = s.toLowerCase();
    for (const a of t)
      if (a.toLowerCase() === i) return a;
  }
  destroy() {
    this.#t.destroy(), this.#e.destroy(), this.#a.destroy(), this.#r.destroy(), this.#s.destroy(), super.destroy();
  }
}
export {
  J as WwAdminSettingsWorkspaceContext,
  J as api
};
//# sourceMappingURL=settings-workspace.context-BXiXpI5M.js.map
