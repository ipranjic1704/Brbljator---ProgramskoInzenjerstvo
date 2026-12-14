import { defineConfig } from "vitest/config";

export default defineConfig({
    test: {
        include: ["tests/**/*.test.js"],
        // Svaka testna datoteka bira okruženje sama (// @vitest-environment jsdom)
        environment: "node",
        testTimeout: 60000,   // integracijski testovi čekaju pokretanje backenda
        hookTimeout: 180000,
        // Ne pokreću se paralelno: svaki integracijski test diže vlastiti backend na slobodnom portu
        fileParallelism: false
    },
    coverage: {
        provider: "v8",
        include: ["../Brbljator/wwwroot/js/**/*.js"],
        reporter: ["text", "html", "cobertura"],
        reportsDirectory: "coverage",
        thresholds: {
            lines: 80,
            functions: 80,
            // Privremeno 75: Dinini i Tonyjevi frontend testovi nisu u ovom PR-u. Vratiti na 80 nakon njihovog merge-a.
            branches: 75,
            statements: 80
        }
    }
});
