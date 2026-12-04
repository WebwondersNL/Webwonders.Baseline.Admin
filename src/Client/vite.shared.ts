// vite.shared.ts
import type { UserConfig } from "vite";

export const sharedBuildConfig: UserConfig["build"] = {
    sourcemap: false,
    emptyOutDir: true,
    rollupOptions: {
        external: [/^@umbraco/],
    },
};
