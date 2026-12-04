import { UmbContextToken as e } from "@umbraco-cms/backoffice/context-api";
import { UmbDataPathPropertyValueQuery as o } from "@umbraco-cms/backoffice/validation";
import { b as a } from "./manifest-BK0kipJx.js";
const n = new e(
  "UmbWorkspaceContext",
  void 0,
  (t) => t.getEntityType?.() === a
);
function _(t) {
  return `$.values[${o({ alias: t })}].value`;
}
export {
  n as W,
  _ as w
};
//# sourceMappingURL=settings-workspace.context-token-CDDYYC8L.js.map
