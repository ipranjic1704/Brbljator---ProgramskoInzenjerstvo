import { spawn, execFileSync } from "node:child_process";
import { existsSync, rmSync } from "node:fs";
import { createServer } from "node:net";
import { tmpdir } from "node:os";
import { join } from "node:path";

// Putanja do projekta aplikacije (ASP.NET Core), relativno na ovu datoteku
const PROJEKT = join(import.meta.dirname, "..", "..", "..", "Brbljator", "Brbljator.csproj");

async function slobodanPort() {
    return new Promise((resolve, reject) => {
        const server = createServer();
        server.unref();
        server.on("error", reject);
        server.listen(0, "127.0.0.1", () => {
            const { port } = server.address();
            server.close(() => resolve(port));
        });
    });
}

async function cekajDaBudeSpreman(adresa, rokMs = 180000) {
    const kraj = Date.now() + rokMs;
    while (Date.now() < kraj) {
        try {
            // Bilo koji odgovor (čak i 401) znači da poslužitelj radi
            await fetch(`${adresa}/api/jezici`);
            return;
        } catch {
            await new Promise(r => setTimeout(r, 500));
        }
    }
    throw new Error(`Backend nije postao dostupan na ${adresa}`);
}

// Diže pravu aplikaciju na slobodnom portu s privremenom bazom. Vraća adresu i funkciju za gašenje.
export async function pokreniBackend() {
    const port = await slobodanPort();
    const adresa = `http://127.0.0.1:${port}`;
    const baza = join(tmpdir(), `brbljator-frontend-${port}-${Date.now()}.db`);

    const proces = spawn("dotnet", [
        "run", "--project", PROJEKT, "--no-launch-profile", "--urls", adresa
    ], {
        env: { ...process.env, ASPNETCORE_ENVIRONMENT: "Development", ConnectionStrings__Brbljator: `Data Source=${baza};Pooling=False` },
        stdio: "ignore",
        windowsHide: true
    });

    try {
        await cekajDaBudeSpreman(adresa);
    } catch (e) {
        proces.kill();
        throw e;
    }

    return {
        adresa,
        async zaustavi() {
            // dotnet run pokreće aplikaciju kao dijete procesa, pa se gasi cijelo stablo
            if (process.platform === "win32") execFileSync("taskkill", ["/pid", String(proces.pid), "/T", "/F"], { stdio: "ignore" });
            else proces.kill("SIGTERM");
            await new Promise(r => setTimeout(r, 1000));
            if (existsSync(baza)) rmSync(baza, { force: true });
        }
    };
}
