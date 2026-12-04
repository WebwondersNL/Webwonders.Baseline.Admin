import { css, customElement, html, nothing, state } from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement } from "@umbraco-cms/backoffice/lit-element";
import { UmbTextStyles } from "@umbraco-cms/backoffice/style";
import type { AdminTreePackage } from "../../api";
import { pageListStyles, renderPageList } from "../../components/page-list";
import { WW_ADMIN_PACKAGE_WORKSPACE_CONTEXT } from "./package-workspace.context-token";

/** Overview of one package: the list of its settings pages. */
@customElement("ww-admin-package-workspace-editor")
export class WwAdminPackageWorkspaceEditorElement extends UmbLitElement {
    @state() private _package?: AdminTreePackage;
    @state() private _loading = false;
    @state() private _error?: string;

    constructor() {
        super();
        this.consumeContext(WW_ADMIN_PACKAGE_WORKSPACE_CONTEXT, (context) => {
            if (!context) return;
            this.observe(context.package, (pkg) => (this._package = pkg), "_package");
            this.observe(context.loading, (loading) => (this._loading = loading), "_loading");
            this.observe(context.error, (error) => (this._error = error), "_error");
        });
    }

    override render() {
        return html`
            <umb-workspace-editor .headline=${this._package?.name ?? ""} ?loading=${this._loading} .enforceNoFooter=${true}>
                <div id="content">
                    ${this._error
                        ? html`<uui-box headline="Package not found"><p>${this._error}</p></uui-box>`
                        : nothing}
                    ${this._package
                        ? html`<uui-box headline="Settings pages">${renderPageList(this._package.pages)}</uui-box>`
                        : nothing}
                </div>
            </umb-workspace-editor>
        `;
    }

    static override styles = [
        UmbTextStyles,
        pageListStyles,
        css`
            :host {
                display: block;
                width: 100%;
                height: 100%;
            }
            #content {
                padding: var(--uui-size-layout-1);
            }
        `,
    ];
}

export default WwAdminPackageWorkspaceEditorElement;

declare global {
    interface HTMLElementTagNameMap {
        "ww-admin-package-workspace-editor": WwAdminPackageWorkspaceEditorElement;
    }
}
