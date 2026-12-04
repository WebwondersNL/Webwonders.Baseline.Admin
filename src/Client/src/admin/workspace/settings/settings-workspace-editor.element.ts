import { css, customElement, html, nothing, state } from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement } from "@umbraco-cms/backoffice/lit-element";
import { UmbTextStyles } from "@umbraco-cms/backoffice/style";
import { WW_ADMIN_SETTINGS_WORKSPACE_CONTEXT } from "./settings-workspace.context-token";

/** Workspace editor for a settings page: header with page name, package and description; views come from the registry. */
@customElement("ww-admin-settings-workspace-editor")
export class WwAdminSettingsWorkspaceEditorElement extends UmbLitElement {
    @state() private _name?: string;
    @state() private _package?: string | null;
    @state() private _description?: string | null;
    @state() private _loading = false;

    constructor() {
        super();
        this.consumeContext(WW_ADMIN_SETTINGS_WORKSPACE_CONTEXT, (context) => {
            if (!context) return;
            this.observe(context.name, (name) => (this._name = name), "_name");
            this.observe(context.packageName, (pkg) => (this._package = pkg), "_package");
            this.observe(context.description, (description) => (this._description = description), "_description");
            this.observe(context.loading, (loading) => (this._loading = loading), "_loading");
        });
    }

    override render() {
        return html`
            <umb-workspace-editor ?loading=${this._loading}>
                <div id="header" slot="header">
                    <h3 id="name">${this._name ?? ""}</h3>
                    ${this._package || this._description
                        ? html`<div id="meta">
                              ${this._package ? html`<span id="package">${this._package}</span>` : nothing}
                              ${this._package && this._description ? html`<span aria-hidden="true">&middot;</span>` : nothing}
                              ${this._description ? html`<span>${this._description}</span>` : nothing}
                          </div>`
                        : nothing}
                </div>
            </umb-workspace-editor>
        `;
    }

    static override styles = [
        UmbTextStyles,
        css`
            :host {
                display: block;
                width: 100%;
                height: 100%;
            }
            #header {
                display: flex;
                flex-direction: column;
                justify-content: center;
                min-width: 0;
                padding: 0 var(--uui-size-space-2);
            }
            #name {
                margin: 0;
                white-space: nowrap;
                overflow: hidden;
                text-overflow: ellipsis;
            }
            #meta {
                display: flex;
                gap: var(--uui-size-space-2);
                color: var(--uui-color-text-alt);
                font-size: var(--uui-type-small-size);
                white-space: nowrap;
                overflow: hidden;
                text-overflow: ellipsis;
            }
            #package {
                font-weight: 600;
            }
        `,
    ];
}

export default WwAdminSettingsWorkspaceEditorElement;

declare global {
    interface HTMLElementTagNameMap {
        "ww-admin-settings-workspace-editor": WwAdminSettingsWorkspaceEditorElement;
    }
}
