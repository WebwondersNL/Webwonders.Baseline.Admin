// vite.admin.config.js
import { defineConfig } from "vite";
import { sharedBuildConfig } from "../../vite.shared";

export default defineConfig({
    publicDir: "src/admin/Public",
    build: {
        ...sharedBuildConfig,
        lib: {
            entry: "src/admin/manifest.ts",
            formats: ["es"],
            fileName: "webwonders-admin",
        },
        outDir: "../wwwroot/App_Plugins/Webwonders-Admin",
    },
    base: "/App_Plugins/Webwonders-Admin/",
});
