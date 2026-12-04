import { UmbContextBase } from "@umbraco-cms/backoffice/class-api";
import type { UmbControllerHost } from "@umbraco-cms/backoffice/controller-api";
import { UmbEntityContext } from "@umbraco-cms/backoffice/entity";
import { UmbBooleanState, UmbObjectState, UmbStringState } from "@umbraco-cms/backoffice/observable-api";
import {
    UMB_WORKSPACE_CONTEXT,
    UmbWorkspaceRouteManager,
    type UmbRoutableWorkspaceContext,
} from "@umbraco-cms/backoffice/workspace";
import { toPackageUnique, type AdminTreePackage } from "../../api";
import { WW_ADMIN_PACKAGE_ENTITY_TYPE, WW_ADMIN_PACKAGE_WORKSPACE_ALIAS } from "../../constants";
import { loadAdminTree } from "../../tree/admin-tree.data-source";
import { WwAdminPackageWorkspaceEditorElement } from "./package-workspace-editor.element";

/** Read-only workspace for a package folder: an overview of the package's settings pages. */
export class WwAdminPackageWorkspaceContext extends UmbContextBase implements UmbRoutableWorkspaceContext {
    readonly workspaceAlias = WW_ADMIN_PACKAGE_WORKSPACE_ALIAS;
    readonly routes = new UmbWorkspaceRouteManager(this);

    #entityContext = new UmbEntityContext(this);

    #unique = new UmbStringState<string | undefined>(undefined);
    readonly unique = this.#unique.asObservable();

    #package = new UmbObjectState<AdminTreePackage | undefined>(undefined);
    readonly package = this.#package.asObservable();

    #loading = new UmbBooleanState(false);
    readonly loading = this.#loading.asObservable();

    #error = new UmbStringState<string | undefined>(undefined);
    readonly error = this.#error.asObservable();

    constructor(host: UmbControllerHost) {
        super(host, UMB_WORKSPACE_CONTEXT);
        this.#entityContext.setEntityType(WW_ADMIN_PACKAGE_ENTITY_TYPE);
        this.routes.setRoutes([
            {
                path: "edit/:unique",
                component: WwAdminPackageWorkspaceEditorElement,
                setup: (_component, info) => {
                    this.load(decodeURIComponent(info.match.params.unique));
                },
            },
        ]);
    }

    async load(unique: string) {
        this.#unique.setValue(unique);
        this.#entityContext.setUnique(unique);
        this.#package.setValue(undefined);
        this.#error.setValue(undefined);
        this.#loading.setValue(true);

        const { data, error } = await loadAdminTree(this);
        this.#loading.setValue(false);
        if (error || !data) {
            this.#error.setValue(error?.message ?? "The packages could not be loaded.");
            return;
        }
        const pkg = data.find((p) => toPackageUnique(p.key) === unique);
        if (!pkg) {
            this.#error.setValue("This package is not registered (any more).");
            return;
        }
        this.#package.setValue(pkg);
    }

    getUnique() {
        return this.#unique.getValue();
    }

    getEntityType() {
        return WW_ADMIN_PACKAGE_ENTITY_TYPE;
    }

    override destroy() {
        this.#unique.destroy();
        this.#package.destroy();
        this.#loading.destroy();
        this.#error.destroy();
        super.destroy();
    }
}

export { WwAdminPackageWorkspaceContext as api };
