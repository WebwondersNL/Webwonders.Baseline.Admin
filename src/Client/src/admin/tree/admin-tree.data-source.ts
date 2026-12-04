import { UmbControllerBase } from "@umbraco-cms/backoffice/class-api";
import type { UmbControllerHost } from "@umbraco-cms/backoffice/controller-api";
import type {
    UmbTreeAncestorsOfRequestArgs,
    UmbTreeChildrenOfRequestArgs,
    UmbTreeDataSource,
    UmbTreeRootItemsRequestArgs,
} from "@umbraco-cms/backoffice/tree";
import { adminApi, toPackageUnique, type AdminApiResult, type AdminTreePackage, type ContextHost } from "../api";
import {
    WW_ADMIN_PACKAGE_ENTITY_TYPE,
    WW_ADMIN_ROOT_ENTITY_TYPE,
    WW_ADMIN_SETTINGS_ENTITY_TYPE,
} from "../constants";
import type { WwAdminTreeItemModel } from "./types";

/*
 * GET /tree returns the whole (small) tree in one call. Expanding the tree asks for the root
 * and then for the children of every package, so the response is shared for a few seconds.
 */
const CACHE_MS = 5000;
let cached: { at: number; promise: Promise<AdminApiResult<Array<AdminTreePackage>>> } | undefined;

export function clearAdminTreeCache() {
    cached = undefined;
}

export function loadAdminTree(host: ContextHost): Promise<AdminApiResult<Array<AdminTreePackage>>> {
    if (!cached || Date.now() - cached.at > CACHE_MS) {
        const promise = adminApi.getTree(host).then((result) => {
            if (result.error) clearAdminTreeCache();
            return result;
        });
        cached = { at: Date.now(), promise };
    }
    return cached.promise;
}

function mapPackage(pkg: AdminTreePackage): WwAdminTreeItemModel {
    return {
        entityType: WW_ADMIN_PACKAGE_ENTITY_TYPE,
        unique: toPackageUnique(pkg.key),
        parent: { entityType: WW_ADMIN_ROOT_ENTITY_TYPE, unique: null },
        name: pkg.name,
        icon: pkg.icon || "icon-folder",
        hasChildren: pkg.pages.length > 0,
        isFolder: true,
    };
}

function mapPages(pkg: AdminTreePackage): Array<WwAdminTreeItemModel> {
    const parentUnique = toPackageUnique(pkg.key);
    return pkg.pages.map((page) => ({
        entityType: WW_ADMIN_SETTINGS_ENTITY_TYPE,
        unique: page.alias,
        parent: { entityType: WW_ADMIN_PACKAGE_ENTITY_TYPE, unique: parentUnique },
        name: page.name,
        icon: page.icon || "icon-settings",
        description: page.description,
        hasChildren: false,
        isFolder: false,
    }));
}

function paged<T>(items: Array<T>, args: UmbTreeRootItemsRequestArgs | UmbTreeChildrenOfRequestArgs) {
    const paging = args.paging as { skip?: number; take?: number } | undefined;
    const skip = paging?.skip ?? args.skip ?? 0;
    const take = paging?.take ?? args.take;
    const slice = take !== undefined ? items.slice(skip, skip + take) : items.slice(skip);
    return { items: slice, total: items.length };
}

export class WwAdminTreeDataSource extends UmbControllerBase implements UmbTreeDataSource<WwAdminTreeItemModel> {
    constructor(host: UmbControllerHost) {
        super(host);
    }

    async getRootItems(args: UmbTreeRootItemsRequestArgs) {
        const { data, error } = await loadAdminTree(this);
        if (error || !data) return { error };
        // The tree only contains folders and pages; with `foldersOnly` the packages still qualify.
        return { data: paged(data.map(mapPackage), args) };
    }

    async getChildrenOf(args: UmbTreeChildrenOfRequestArgs) {
        if (args.parent.unique === null) {
            return this.getRootItems(args);
        }
        if (args.foldersOnly) {
            return { data: { items: [], total: 0 } };
        }
        const { data, error } = await loadAdminTree(this);
        if (error || !data) return { error };
        const pkg = data.find((p) => toPackageUnique(p.key) === args.parent.unique);
        return { data: paged(pkg ? mapPages(pkg) : [], args) };
    }

    async getAncestorsOf(args: UmbTreeAncestorsOfRequestArgs) {
        const { data, error } = await loadAdminTree(this);
        if (error || !data) return { error };
        const { entityType, unique } = args.treeItem;

        for (const pkg of data) {
            const pkgItem = mapPackage(pkg);
            if (entityType === WW_ADMIN_PACKAGE_ENTITY_TYPE && pkgItem.unique === unique) {
                return { data: [pkgItem] };
            }
            if (entityType === WW_ADMIN_SETTINGS_ENTITY_TYPE) {
                const page = mapPages(pkg).find((p) => p.unique === unique);
                if (page) return { data: [pkgItem, page] };
            }
        }
        return { data: [] };
    }
}
