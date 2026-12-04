import { html as i, repeat as n, css as o } from "@umbraco-cms/backoffice/external/lit";
import { UMB_WORKSPACE_EDIT_PATH_PATTERN as r } from "@umbraco-cms/backoffice/workspace";
import { b as s, f as a } from "./manifest-BK0kipJx.js";
function u(e) {
  return r.generateAbsolute({
    sectionName: a,
    entityType: s,
    unique: e
  });
}
function f(e) {
  return e.length === 0 ? i`<p class="ww-empty">No settings pages.</p>` : i`
        <uui-ref-list>
            ${n(
    e,
    (t) => t.alias,
    (t) => i`
                    <uui-ref-node
                        name=${t.name}
                        detail=${t.description || t.alias}
                        href=${u(encodeURIComponent(t.alias))}
                        title=${t.alias}>
                        <umb-icon slot="icon" name=${t.icon || "icon-settings"}></umb-icon>
                    </uui-ref-node>
                `
  )}
        </uui-ref-list>
    `;
}
const T = o`
    .ww-empty {
        margin: 0;
        color: var(--uui-color-text-alt);
    }
`;
export {
  T as p,
  f as r
};
//# sourceMappingURL=page-list-JV0UstYL.js.map
