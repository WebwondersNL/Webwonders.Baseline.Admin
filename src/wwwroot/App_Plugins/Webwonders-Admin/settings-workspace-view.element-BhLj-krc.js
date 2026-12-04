import { html as i, nothing as v, repeat as f, css as y, state as u, customElement as $ } from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement as x } from "@umbraco-cms/backoffice/lit-element";
import { UmbTextStyles as W } from "@umbraco-cms/backoffice/style";
import { W as S, w as A } from "./settings-workspace.context-token-CDDYYC8L.js";
var C = Object.defineProperty, P = Object.getOwnPropertyDescriptor, m = (e) => {
  throw TypeError(e);
}, n = (e, a, r, t) => {
  for (var o = t > 1 ? void 0 : t ? P(a, r) : a, p = e.length - 1, h; p >= 0; p--)
    (h = e[p]) && (o = (t ? h(a, r, o) : h(o)) || o);
  return t && o && C(a, r, o), o;
}, g = (e, a, r) => a.has(e) || m("Cannot " + r), O = (e, a, r) => (g(e, a, "read from private field"), a.get(e)), c = (e, a, r) => a.has(e) ? m("Cannot add the same private member more than once") : a instanceof WeakSet ? a.add(e) : a.set(e, r), T = (e, a, r, t) => (g(e, a, "write to private field"), a.set(e, r), r), _ = (e, a, r) => (g(e, a, "access private method"), r), d, l, E, b, w;
let s = class extends x {
  constructor() {
    super(), c(this, l), this._groups = [], this._values = [], this._loading = !1, this._generalErrors = [], c(this, d), this.consumeContext(S, (e) => {
      T(this, d, e), e && (this.observe(e.groups, (a) => this._groups = a, "_groups"), this.observe(
        e.values,
        (a) => this._values = Object.entries(a).map(([r, t]) => ({ alias: r, value: t })),
        "_values"
      ), this.observe(e.loading, (a) => this._loading = a, "_loading"), this.observe(e.loadError, (a) => this._loadError = a, "_loadError"), this.observe(e.generalErrors, (a) => this._generalErrors = a, "_generalErrors"));
    });
  }
  render() {
    return this._loadError ? i`<uui-box headline="Settings could not be loaded">
                <p>${this._loadError}</p>
            </uui-box>` : this._loading && this._groups.length === 0 ? i`<div id="loader"><uui-loader></uui-loader></div>` : i`
            ${this._generalErrors.length ? i`<uui-box id="general-errors" headline="Not saved">
                      <ul>
                          ${this._generalErrors.map((e) => i`<li>${e}</li>`)}
                      </ul>
                  </uui-box>` : v}
            <umb-property-dataset .value=${this._values} @change=${_(this, l, E)}>
                ${f(
      this._groups,
      (e) => e.name,
      (e) => _(this, l, b).call(this, e)
    )}
            </umb-property-dataset>
            ${this._groups.length === 0 && !this._loading ? i`<uui-box><p>This settings page has no properties.</p></uui-box>` : v}
        `;
  }
};
d = /* @__PURE__ */ new WeakMap();
l = /* @__PURE__ */ new WeakSet();
E = function(e) {
  const a = e.target, r = {};
  for (const t of a.value) r[t.alias] = t.value;
  O(this, d)?.setValues(r);
};
b = function(e) {
  return i`
            <uui-box headline=${e.name}>
                ${f(
    e.properties,
    (a) => a.alias,
    (a) => _(this, l, w).call(this, a)
  )}
            </uui-box>
        `;
};
w = function(e) {
  const a = (e.config ?? []).map((r) => ({
    alias: r.alias,
    value: r.value
  }));
  return i`
            <umb-property
                alias=${e.alias}
                label=${e.label}
                description=${e.description ?? ""}
                property-editor-ui-alias=${e.editorUiAlias}
                .config=${a}
                .validation=${{
    mandatory: e.mandatory === !0,
    mandatoryMessage: null,
    regEx: e.validationRegex ?? null,
    regExMessage: e.validationMessage ?? null
  }}
                .dataPath=${A(e.alias)}></umb-property>
        `;
};
s.styles = [
  W,
  y`
            :host {
                display: block;
                padding: var(--uui-size-layout-1);
            }
            uui-box {
                margin-bottom: var(--uui-size-layout-1);
            }
            #loader {
                display: flex;
                justify-content: center;
                padding: var(--uui-size-layout-2);
            }
            #general-errors {
                --uui-box-default-padding: var(--uui-size-space-4) var(--uui-size-space-5);
                color: var(--uui-color-danger-standalone);
            }
            #general-errors ul {
                margin: 0;
                padding-left: var(--uui-size-space-5);
            }
        `
];
n([
  u()
], s.prototype, "_groups", 2);
n([
  u()
], s.prototype, "_values", 2);
n([
  u()
], s.prototype, "_loading", 2);
n([
  u()
], s.prototype, "_loadError", 2);
n([
  u()
], s.prototype, "_generalErrors", 2);
s = n([
  $("ww-admin-settings-workspace-view")
], s);
const D = s;
export {
  s as WwAdminSettingsWorkspaceViewElement,
  D as default
};
//# sourceMappingURL=settings-workspace-view.element-BhLj-krc.js.map
