import type { UmbControllerHost } from "@umbraco-cms/backoffice/controller-api";
import { UmbEntityContext } from "@umbraco-cms/backoffice/entity";
import { UMB_SECTION_SIDEBAR_MENU_SECTION_CONTEXT } from "@umbraco-cms/backoffice/menu";
import { UMB_NOTIFICATION_CONTEXT } from "@umbraco-cms/backoffice/notification";
import { UmbBooleanState, UmbObjectState, UmbStringState } from "@umbraco-cms/backoffice/observable-api";
import { linkEntityExpansionEntries } from "@umbraco-cms/backoffice/utils";
import { UmbValidationContext } from "@umbraco-cms/backoffice/validation";
import {
    UmbSubmittableWorkspaceContextBase,
    type UmbSubmittableWorkspaceContext,
} from "@umbraco-cms/backoffice/workspace";
import { adminApi, toPackageUnique, type AdminFieldErrors, type AdminSettingsModel } from "../../api";
import {
    WW_ADMIN_MENU_ITEM_ALIAS,
    WW_ADMIN_PACKAGE_ENTITY_TYPE,
    WW_ADMIN_ROOT_ENTITY_TYPE,
    WW_ADMIN_SETTINGS_ENTITY_TYPE,
    WW_ADMIN_SETTINGS_WORKSPACE_ALIAS,
} from "../../constants";
import { clearAdminTreeCache, loadAdminTree } from "../../tree/admin-tree.data-source";
import { WwAdminSettingsWorkspaceEditorElement } from "./settings-workspace-editor.element";
import { wwAdminValueDataPath } from "./settings-workspace.context-token";

export class WwAdminSettingsWorkspaceContext
    extends UmbSubmittableWorkspaceContextBase<AdminSettingsModel>
    implements UmbSubmittableWorkspaceContext
{
    #entityContext = new UmbEntityContext(this);
    #validation = new UmbValidationContext(this);

    #unique = new UmbStringState<string | undefined>(undefined);
    readonly unique = this.#unique.asObservable();

    #data = new UmbObjectState<AdminSettingsModel | undefined>(undefined);
    readonly data = this.#data.asObservable();
    readonly name = this.#data.asObservablePart((d) => d?.name);
    readonly packageName = this.#data.asObservablePart((d) => d?.package);
    readonly description = this.#data.asObservablePart((d) => d?.description);
    readonly groups = this.#data.asObservablePart((d) => d?.groups ?? []);
    readonly values = this.#data.asObservablePart((d) => d?.values ?? {});

    #loading = new UmbBooleanState(false);
    readonly loading = this.#loading.asObservable();

    #loadError = new UmbStringState<string | undefined>(undefined);
    readonly loadError = this.#loadError.asObservable();

    /** Server errors that could not be placed next to a property (unknown alias or the "" key). */
    #generalErrors = new UmbObjectState<Array<string>>([]);
    readonly generalErrors = this.#generalErrors.asObservable();

    #sidebarMenu?: typeof UMB_SECTION_SIDEBAR_MENU_SECTION_CONTEXT.TYPE;

    constructor(host: UmbControllerHost) {
        super(host, WW_ADMIN_SETTINGS_WORKSPACE_ALIAS);
        this.addValidationContext(this.#validation);
        this.consumeContext(UMB_SECTION_SIDEBAR_MENU_SECTION_CONTEXT, (context) => {
            this.#sidebarMenu = context;
            const alias = this.#unique.getValue();
            if (alias) this.#expandTreeTo(alias);
        });
        this.#entityContext.setEntityType(WW_ADMIN_SETTINGS_ENTITY_TYPE);

        this.routes.setRoutes([
            {
                path: "edit/:unique",
                component: WwAdminSettingsWorkspaceEditorElement,
                setup: (_component, info) => {
                    const unique = decodeURIComponent(info.match.params.unique);
                    this.load(unique);
                },
            },
        ]);
    }

    protected override resetState() {
        super.resetState();
        this.#data.setValue(undefined);
        this.#loadError.setValue(undefined);
        this.#generalErrors.setValue([]);
    }

    async load(alias: string) {
        this.resetState();
        this.#unique.setValue(alias);
        this.#entityContext.setUnique(alias);
        this.#loading.setValue(true);

        const { data, error } = await adminApi.getSettings(this, alias);
        this.#loading.setValue(false);

        if (error || !data) {
            this.#loadError.setValue(
                error?.status === 404
                    ? `No settings page with the alias "${alias}" is registered.`
                    : error?.message ?? "The settings could not be loaded.",
            );
            return;
        }
        this.#data.setValue(this.#normalize(data));
        this.#expandTreeTo(alias);
    }

    /**
     * Opens the package folder of this page in the sidebar tree, so the page is visible when it is
     * opened by URL (deep link or reload), like the core menu structure contexts do.
     */
    async #expandTreeTo(alias: string) {
        if (!this.#sidebarMenu) return;
        const { data } = await loadAdminTree(this);
        const pkg = data?.find((p) => p.pages.some((page) => page.alias === alias));
        if (!pkg || this.#unique.getValue() !== alias) return;
        const entries = linkEntityExpansionEntries([
            { entityType: WW_ADMIN_ROOT_ENTITY_TYPE, unique: null },
            { entityType: WW_ADMIN_PACKAGE_ENTITY_TYPE, unique: toPackageUnique(pkg.key) },
            { entityType: WW_ADMIN_SETTINGS_ENTITY_TYPE, unique: alias },
        ])
            .filter((entry) => entry.unique !== alias)
            .map((entry) => ({ ...entry, menuItemAlias: WW_ADMIN_MENU_ITEM_ALIAS }));
        this.#sidebarMenu.expansion.expandItems(entries);
    }

    /** Make sure every property has a key in `values`, so the dataset is complete. */
    #normalize(data: AdminSettingsModel): AdminSettingsModel {
        const values: Record<string, unknown> = { ...(data.values ?? {}) };
        for (const group of data.groups ?? []) {
            for (const property of group.properties) {
                if (!(property.alias in values)) values[property.alias] = undefined;
            }
        }
        return { ...data, groups: data.groups ?? [], values };
    }

    setValues(values: Record<string, unknown>) {
        const current = this.#data.getValue();
        if (!current) return;
        this.#data.update({ values: { ...current.values, ...values } });
    }

    getUnique() {
        return this.#unique.getValue();
    }

    getEntityType() {
        return WW_ADMIN_SETTINGS_ENTITY_TYPE;
    }

    getData() {
        return this.#data.getValue();
    }

    getName() {
        return this.#data.getValue()?.name;
    }

    /**
     * `umb-property` only checks `mandatory` in the browser (Umbraco does not run `regEx` client-side),
     * so the regex check is done here, before validation. Its errors are added as "server" messages
     * on the property's data path: they show next to the property and are cleared as soon as its value
     * changes. Old server messages are removed first, so a stale error never blocks a retry (the server
     * validates again anyway).
     */
    override async requestSubmit() {
        this.#validation.messages.removeMessagesByType("server");
        this.#generalErrors.setValue([]);
        this.#applyRegexErrors();
        return super.requestSubmit();
    }

    #applyRegexErrors() {
        const data = this.#data.getValue();
        if (!data) return;
        for (const property of data.groups.flatMap((g) => g.properties)) {
            if (!property.validationRegex) continue;
            let regex: RegExp;
            try {
                regex = new RegExp(property.validationRegex);
            } catch {
                continue; // a .NET-only pattern: leave it to the server
            }
            const value = data.values[property.alias];
            const toCheck = (Array.isArray(value) ? value : [value]).filter(
                (v): v is string => typeof v === "string" && v.length > 0,
            );
            if (toCheck.some((v) => !regex.test(v))) {
                this.#validation.messages.addMessages("server", wwAdminValueDataPath(property.alias), [
                    property.validationMessage ?? `${property.label} is not valid`,
                ]);
            }
        }
    }

    protected async submit() {
        const current = this.#data.getValue();
        const alias = this.#unique.getValue();
        if (!current || !alias) throw new Error("Nothing to save.");

        const notifications = await this.getContext(UMB_NOTIFICATION_CONTEXT);
        this.#generalErrors.setValue([]);
        this.#validation.messages.removeMessagesByType("server");

        const { data, error } = await adminApi.saveSettings(this, alias, current.values);

        if (error || !data) {
            if (error?.status === 400 && error.errors) {
                this.#applyServerErrors(error.errors);
                notifications?.peek("danger", {
                    data: {
                        headline: `${current.name} was not saved`,
                        message: "Please correct the highlighted fields.",
                    },
                });
            } else {
                notifications?.peek("danger", {
                    data: {
                        headline: `${current.name} was not saved`,
                        message: error?.message ?? "An unknown error occurred.",
                    },
                });
            }
            throw error ?? new Error("Save failed");
        }

        this.#data.setValue(this.#normalize(data));
        clearAdminTreeCache();
        notifications?.peek("positive", {
            data: { headline: "Saved", message: `${data.name} has been saved.` },
        });
    }

    protected override async invalidSubmit(reason?: unknown) {
        const notifications = await this.getContext(UMB_NOTIFICATION_CONTEXT);
        notifications?.peek("warning", {
            data: {
                headline: "Not saved",
                message: "Some fields are not valid. Please correct them and save again.",
            },
        });
        return super.invalidSubmit(reason);
    }

    #applyServerErrors(errors: AdminFieldErrors) {
        const knownAliases = new Set(
            (this.#data.getValue()?.groups ?? []).flatMap((g) => g.properties.map((p) => p.alias)),
        );
        const general: Array<string> = [];

        for (const [key, messages] of Object.entries(errors)) {
            const alias = this.#matchAlias(key, knownAliases);
            if (alias) {
                this.#validation.messages.addMessages("server", wwAdminValueDataPath(alias), messages);
            } else {
                general.push(...messages);
            }
        }
        this.#generalErrors.setValue(general);
    }

    /** Server keys are camelCase aliases; be lenient about casing and a "values." prefix. */
    #matchAlias(key: string, known: Set<string>): string | undefined {
        const candidate = key.replace(/^\$?\.?values\./i, "");
        if (known.has(candidate)) return candidate;
        const lower = candidate.toLowerCase();
        for (const alias of known) {
            if (alias.toLowerCase() === lower) return alias;
        }
        return undefined;
    }

    override destroy() {
        this.#unique.destroy();
        this.#data.destroy();
        this.#loading.destroy();
        this.#loadError.destroy();
        this.#generalErrors.destroy();
        super.destroy();
    }
}

export { WwAdminSettingsWorkspaceContext as api };
