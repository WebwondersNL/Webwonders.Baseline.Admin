import { css, html, repeat } from "@umbraco-cms/backoffice/external/lit";
import type { AdminTreePage } from "../api";
import { settingsPagePath } from "../paths";

/** A list of settings pages as reference nodes that link into the settings workspace. */
export function renderPageList(pages: Array<AdminTreePage>) {
    if (pages.length === 0) return html`<p class="ww-empty">No settings pages.</p>`;
    return html`
        <uui-ref-list>
            ${repeat(
                pages,
                (page) => page.alias,
                (page) => html`
                    <uui-ref-node
                        name=${page.name}
                        detail=${page.description || page.alias}
                        href=${settingsPagePath(encodeURIComponent(page.alias))}
                        title=${page.alias}>
                        <umb-icon slot="icon" name=${page.icon || "icon-settings"}></umb-icon>
                    </uui-ref-node>
                `,
            )}
        </uui-ref-list>
    `;
}


export const pageListStyles = css`
    .ww-empty {
        margin: 0;
        color: var(--uui-color-text-alt);
    }
`;
