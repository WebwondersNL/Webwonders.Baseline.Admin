import { UmbContextBase as c } from "@umbraco-cms/backoffice/class-api";
import { UmbEntityContext as g } from "@umbraco-cms/backoffice/entity";
import { UmbStringState as l, UmbObjectState as _, UmbBooleanState as b } from "@umbraco-cms/backoffice/observable-api";
import { UMB_WORKSPACE_CONTEXT as f, UmbWorkspaceRouteManager as y } from "@umbraco-cms/backoffice/workspace";
import { l as k, t as v } from "./admin-tree.data-source-Cg7z5jZr.js";
import { c as d, e as w } from "./manifest-BK0kipJx.js";
import { nothing as m, html as h, css as A, state as u, customElement as E } from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement as C } from "@umbraco-cms/backoffice/lit-element";
import { UmbTextStyles as P } from "@umbraco-cms/backoffice/style";
import { r as T, p as U } from "./page-list-JV0UstYL.js";
import { UmbContextToken as W } from "@umbraco-cms/backoffice/context-api";
const O = new W(
  "UmbWorkspaceContext",
  void 0,
  (t) => t.getEntityType?.() === d
);
var x = Object.defineProperty, S = Object.getOwnPropertyDescriptor, n = (t, e, i, o) => {
  for (var s = o > 1 ? void 0 : o ? S(e, i) : e, a = t.length - 1, p; a >= 0; a--)
    (p = t[a]) && (s = (o ? p(e, i, s) : p(s)) || s);
  return o && s && x(e, i, s), s;
};
let r = class extends C {
  constructor() {
    super(), this._loading = !1, this.consumeContext(O, (t) => {
      t && (this.observe(t.package, (e) => this._package = e, "_package"), this.observe(t.loading, (e) => this._loading = e, "_loading"), this.observe(t.error, (e) => this._error = e, "_error"));
    });
  }
  render() {
    return h`
            <umb-workspace-editor .headline=${this._package?.name ?? ""} ?loading=${this._loading} .enforceNoFooter=${!0}>
                <div id="content">
                    ${this._error ? h`<uui-box headline="Package not found"><p>${this._error}</p></uui-box>` : m}
                    ${this._package ? h`<uui-box headline="Settings pages">${T(this._package.pages)}</uui-box>` : m}
                </div>
            </umb-workspace-editor>
        `;
  }
};
r.styles = [
  P,
  U,
  A`
            :host {
                display: block;
                width: 100%;
                height: 100%;
            }
            #content {
                padding: var(--uui-size-layout-1);
            }
        `
];
n([
  u()
], r.prototype, "_package", 2);
n([
  u()
], r.prototype, "_loading", 2);
n([
  u()
], r.prototype, "_error", 2);
r = n([
  E("ww-admin-package-workspace-editor")
], r);
class B extends c {
  constructor(e) {
    super(e, f), this.workspaceAlias = w, this.routes = new y(this), this.#i = new g(this), this.#t = new l(void 0), this.unique = this.#t.asObservable(), this.#s = new _(void 0), this.package = this.#s.asObservable(), this.#o = new b(!1), this.loading = this.#o.asObservable(), this.#e = new l(void 0), this.error = this.#e.asObservable(), this.#i.setEntityType(d), this.routes.setRoutes([
      {
        path: "edit/:unique",
        component: r,
        setup: (i, o) => {
          this.load(decodeURIComponent(o.match.params.unique));
        }
      }
    ]);
  }
  #i;
  #t;
  #s;
  #o;
  #e;
  async load(e) {
    this.#t.setValue(e), this.#i.setUnique(e), this.#s.setValue(void 0), this.#e.setValue(void 0), this.#o.setValue(!0);
    const { data: i, error: o } = await k(this);
    if (this.#o.setValue(!1), o || !i) {
      this.#e.setValue(o?.message ?? "The packages could not be loaded.");
      return;
    }
    const s = i.find((a) => v(a.key) === e);
    if (!s) {
      this.#e.setValue("This package is not registered (any more).");
      return;
    }
    this.#s.setValue(s);
  }
  getUnique() {
    return this.#t.getValue();
  }
  getEntityType() {
    return d;
  }
  destroy() {
    this.#t.destroy(), this.#s.destroy(), this.#o.destroy(), this.#e.destroy(), super.destroy();
  }
}
export {
  B as WwAdminPackageWorkspaceContext,
  B as api
};
//# sourceMappingURL=package-workspace.context-ybp9jruQ.js.map
