import { css, customElement, html, nothing, repeat, state } from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement } from "@umbraco-cms/backoffice/lit-element";
import type { UmbPropertyDatasetElement, UmbPropertyValueData } from "@umbraco-cms/backoffice/property";
import type { UmbPropertyEditorConfig } from "@umbraco-cms/backoffice/property-editor";
import { UmbTextStyles } from "@umbraco-cms/backoffice/style";
import type { UmbWorkspaceViewElement } from "@umbraco-cms/backoffice/workspace";
import type { AdminSettingsGroup, AdminSettingsProperty } from "../../api";
import { WW_ADMIN_SETTINGS_WORKSPACE_CONTEXT, wwAdminValueDataPath } from "./settings-workspace.context-token";
import type { WwAdminSettingsWorkspaceContext } from "./settings-workspace.context";

/**
 * Renders the groups of a settings page as boxes, and each property with the standard
 * Umbraco property editor (umb-property) inside one property dataset.
 */
@customElement("ww-admin-settings-workspace-view")
export class WwAdminSettingsWorkspaceViewElement extends UmbLitElement implements UmbWorkspaceViewElement {
    @state() private _groups: Array<AdminSettingsGroup> = [];
    @state() private _values: Array<UmbPropertyValueData> = [];
    @state() private _loading = false;
    @state() private _loadError?: string;
    @state() private _generalErrors: Array<string> = [];

    #context?: WwAdminSettingsWorkspaceContext;

    constructor() {
        super();
        this.consumeContext(WW_ADMIN_SETTINGS_WORKSPACE_CONTEXT, (context) => {
            this.#context = context;
            if (!context) return;
            this.observe(context.groups, (groups) => (this._groups = groups), "_groups");
            this.observe(
                context.values,
                (values) => (this._values = Object.entries(values).map(([alias, value]) => ({ alias, value }))),
                "_values",
            );
            this.observe(context.loading, (loading) => (this._loading = loading), "_loading");
            this.observe(context.loadError, (error) => (this._loadError = error), "_loadError");
            this.observe(context.generalErrors, (errors) => (this._generalErrors = errors), "_generalErrors");
        });
    }

    #onChange(event: Event) {
        const dataset = event.target as UmbPropertyDatasetElement;
        const values: Record<string, unknown> = {};
        for (const entry of dataset.value) values[entry.alias] = entry.value;
        this.#context?.setValues(values);
    }

    override render() {
        if (this._loadError) {
            return html`<uui-box headline="Settings could not be loaded">
                <p>${this._loadError}</p>
            </uui-box>`;
        }
        if (this._loading && this._groups.length === 0) {
            return html`<div id="loader"><uui-loader></uui-loader></div>`;
        }

        return html`
            ${this._generalErrors.length
                ? html`<uui-box id="general-errors" headline="Not saved">
                      <ul>
                          ${this._generalErrors.map((e) => html`<li>${e}</li>`)}
                      </ul>
                  </uui-box>`
                : nothing}
            <umb-property-dataset .value=${this._values} @change=${this.#onChange}>
                ${repeat(
                    this._groups,
                    (group) => group.name,
                    (group) => this.#renderGroup(group),
                )}
            </umb-property-dataset>
            ${this._groups.length === 0 && !this._loading
                ? html`<uui-box><p>This settings page has no properties.</p></uui-box>`
                : nothing}
        `;
    }

    #renderGroup(group: AdminSettingsGroup) {
        return html`
            <uui-box headline=${group.name}>
                ${repeat(
                    group.properties,
                    (property) => property.alias,
                    (property) => this.#renderProperty(property),
                )}
            </uui-box>
        `;
    }

    #renderProperty(property: AdminSettingsProperty) {
        const config: UmbPropertyEditorConfig = (property.config ?? []).map((c) => ({
            alias: c.alias,
            value: c.value,
        }));
        return html`
            <umb-property
                alias=${property.alias}
                label=${property.label}
                description=${property.description ?? ""}
                property-editor-ui-alias=${property.editorUiAlias}
                .config=${config}
                .validation=${{
                    mandatory: property.mandatory === true,
                    mandatoryMessage: null,
                    regEx: property.validationRegex ?? null,
                    regExMessage: property.validationMessage ?? null,
                }}
                .dataPath=${wwAdminValueDataPath(property.alias)}></umb-property>
        `;
    }

    static override styles = [
        UmbTextStyles,
        css`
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
        `,
    ];
}

export default WwAdminSettingsWorkspaceViewElement;

declare global {
    interface HTMLElementTagNameMap {
        "ww-admin-settings-workspace-view": WwAdminSettingsWorkspaceViewElement;
    }
}
