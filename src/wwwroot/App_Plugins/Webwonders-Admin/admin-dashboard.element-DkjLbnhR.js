import { nothing as h, html as r, repeat as m, css as _, state as p, customElement as v } from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement as b } from "@umbraco-cms/backoffice/lit-element";
import { UmbTextStyles as f } from "@umbraco-cms/backoffice/style";
import { r as y, p as x } from "./page-list-JV0UstYL.js";
import { l as w } from "./admin-tree.data-source-Cg7z5jZr.js";
var k = Object.defineProperty, A = Object.getOwnPropertyDescriptor, u = (e) => {
  throw TypeError(e);
}, n = (e, t, a, o) => {
  for (var i = o > 1 ? void 0 : o ? A(t, a) : t, d = e.length - 1, l; d >= 0; d--)
    (l = e[d]) && (i = (o ? l(t, a, i) : l(i)) || i);
  return o && i && k(t, a, i), i;
}, E = (e, t, a) => t.has(e) || u("Cannot " + a), S = (e, t, a) => t.has(e) ? u("Cannot add the same private member more than once") : t instanceof WeakSet ? t.add(e) : t.set(e, a), $ = (e, t, a) => (E(e, t, "access private method"), a), c, g;
let s = class extends b {
  constructor() {
    super(...arguments), S(this, c), this._packages = [], this._loading = !0;
  }
  connectedCallback() {
    super.connectedCallback(), $(this, c, g).call(this);
  }
  render() {
    return r`
            <uui-box headline="Admin">
                <p>
                    Settings for the packages on this site. Each package registers its own settings pages; pick a page
                    here or in the tree to change it. These settings are stored separately from the content.
                </p>
            </uui-box>
            ${this._loading ? r`<div id="loader"><uui-loader></uui-loader></div>` : h}
            ${this._error ? r`<uui-box headline="Something went wrong"><p>${this._error}</p></uui-box>` : h}
            ${!this._loading && !this._error && this._packages.length === 0 ? r`<uui-box headline="No settings registered">
                      <p>
                          No package has registered settings yet. Register a class tagged with
                          <code>[AdminSettings]</code> through <code>builder.AddAdminSettings&lt;T&gt;()</code>.
                      </p>
                  </uui-box>` : h}
            ${m(
      this._packages,
      (e) => e.key,
      (e) => r`
                    <uui-box>
                        <div slot="headline" class="headline">
                            <umb-icon name=${e.icon || "icon-folder"}></umb-icon>
                            <span>${e.name}</span>
                        </div>
                        ${y(e.pages)}
                    </uui-box>
                `
    )}
        `;
  }
};
c = /* @__PURE__ */ new WeakSet();
g = async function() {
  this._loading = !0;
  const { data: e, error: t } = await w(this);
  if (this._loading = !1, t || !e) {
    this._error = t?.message ?? "The registered settings could not be loaded.";
    return;
  }
  this._error = void 0, this._packages = e;
};
s.styles = [
  f,
  x,
  _`
            :host {
                display: block;
                padding: var(--uui-size-layout-1);
            }
            uui-box {
                margin-bottom: var(--uui-size-layout-1);
            }
            uui-box p:last-child {
                margin-bottom: 0;
            }
            .headline {
                display: flex;
                align-items: center;
                gap: var(--uui-size-space-3);
            }
            #loader {
                display: flex;
                justify-content: center;
                padding: var(--uui-size-layout-2);
            }
        `
];
n([
  p()
], s.prototype, "_packages", 2);
n([
  p()
], s.prototype, "_loading", 2);
n([
  p()
], s.prototype, "_error", 2);
s = n([
  v("ww-admin-dashboard")
], s);
const z = s;
export {
  s as WwAdminDashboardElement,
  z as default
};
//# sourceMappingURL=admin-dashboard.element-DkjLbnhR.js.map
