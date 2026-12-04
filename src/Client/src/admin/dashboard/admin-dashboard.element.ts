import { css, customElement, html, nothing, repeat, state } from "@umbraco-cms/backoffice/external/lit";
import type { ManifestDashboard, UmbDashboardElement } from "@umbraco-cms/backoffice/dashboard";
import { UmbLitElement } from "@umbraco-cms/backoffice/lit-element";
import { UmbTextStyles } from "@umbraco-cms/backoffice/style";
import type { AdminTreePackage } from "../api";
import { pageListStyles, renderPageList } from "../components/page-list";
import { loadAdminTree } from "../tree/admin-tree.data-source";

/** Dashboard of the Admin section: a short intro and every registered package with its pages. */
@customElement("ww-admin-dashboard")
export class WwAdminDashboardElement extends UmbLitElement implements UmbDashboardElement {
    manifest?: ManifestDashboard;

    @state() private _packages: Array<AdminTreePackage> = [];
    @state() private _loading = true;
    @state() private _error?: string;

    override connectedCallback() {
        super.connectedCallback();
        this.#load();
    }

    async #load() {
        this._loading = true;
        const { data, error } = await loadAdminTree(this);
        this._loading = false;
        if (error || !data) {
            this._error = error?.message ?? "The registered settings could not be loaded.";
            return;
        }
        this._error = undefined;
        this._packages = data;
    }

    override render() {
        return html`
            <uui-box headline="Admin">
                <p>
                    Settings for the packages on this site. Each package registers its own settings pages; pick a page
                    here or in the tree to change it. These settings are stored separately from the content.
                </p>
            </uui-box>
            ${this._loading ? html`<div id="loader"><uui-loader></uui-loader></div>` : nothing}
            ${this._error ? html`<uui-box headline="Something went wrong"><p>${this._error}</p></uui-box>` : nothing}
            ${!this._loading && !this._error && this._packages.length === 0
                ? html`<uui-box headline="No settings registered">
                      <p>
                          No package has registered settings yet. Register a class tagged with
                          <code>[AdminSettings]</code> through <code>builder.AddAdminSettings&lt;T&gt;()</code>.
                      </p>
                  </uui-box>`
                : nothing}
            ${repeat(
                this._packages,
                (pkg) => pkg.key,
                (pkg) => html`
                    <uui-box>
                        <div slot="headline" class="headline">
                            <umb-icon name=${pkg.icon || "icon-folder"}></umb-icon>
                            <span>${pkg.name}</span>
                        </div>
                        ${renderPageList(pkg.pages)}
                    </uui-box>
                `,
            )}
        `;
    }

    static override styles = [
        UmbTextStyles,
        pageListStyles,
        css`
            :host {
                display: block;
                padding: var(--uui-size-layout-1);
            }
            uui-box {
                margin-bottom: var(--uui-size-layout-1);
            }
            uui-box p:last-child {
                margin-bottom: 0;
            }
            .headline {
                display: flex;
                align-items: center;
                gap: var(--uui-size-space-3);
            }
            #loader {
                display: flex;
                justify-content: center;
                padding: var(--uui-size-layout-2);
            }
        `,
    ];
}

export default WwAdminDashboardElement;

declare global {
    interface HTMLElementTagNameMap {
        "ww-admin-dashboard": WwAdminDashboardElement;
    }
}
