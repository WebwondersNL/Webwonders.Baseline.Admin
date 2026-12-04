import { UmbTreeRepositoryBase as t } from "@umbraco-cms/backoffice/tree";
import { W as o } from "./manifest-BK0kipJx.js";
import { W as r } from "./admin-tree.data-source-Cg7z5jZr.js";
class p extends t {
  constructor(e) {
    super(e, r);
  }
  async requestTreeRoot() {
    const { data: e } = await this._treeSource.getRootItems({ paging: { skip: 0, take: 0 } });
    return { data: {
      unique: null,
      entityType: o,
      name: "Admin",
      icon: "icon-settings",
      hasChildren: (e?.total ?? 0) > 0,
      isFolder: !0
    } };
  }
}
export {
  p as WwAdminTreeRepository,
  p as api
};
//# sourceMappingURL=admin-tree.repository-Cg7DNntW.js.map
