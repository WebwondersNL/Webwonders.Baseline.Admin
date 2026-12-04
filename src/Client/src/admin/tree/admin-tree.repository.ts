import type { UmbControllerHost } from "@umbraco-cms/backoffice/controller-api";
import { UmbTreeRepositoryBase } from "@umbraco-cms/backoffice/tree";
import { WW_ADMIN_ROOT_ENTITY_TYPE } from "../constants";
import { WwAdminTreeDataSource } from "./admin-tree.data-source";
import type { WwAdminTreeItemModel, WwAdminTreeRootModel } from "./types";

export class WwAdminTreeRepository extends UmbTreeRepositoryBase<WwAdminTreeItemModel, WwAdminTreeRootModel> {
    constructor(host: UmbControllerHost) {
        super(host, WwAdminTreeDataSource);
    }

    async requestTreeRoot() {
        const { data } = await this._treeSource.getRootItems({ paging: { skip: 0, take: 0 } });
        const root: WwAdminTreeRootModel = {
            unique: null,
            entityType: WW_ADMIN_ROOT_ENTITY_TYPE,
            name: "Admin",
            icon: "icon-settings",
            hasChildren: (data?.total ?? 0) > 0,
            isFolder: true,
        };
        return { data: root };
    }
}

export { WwAdminTreeRepository as api };
