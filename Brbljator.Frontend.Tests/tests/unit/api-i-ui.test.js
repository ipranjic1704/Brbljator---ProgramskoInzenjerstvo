// @vitest-environment jsdom
// UNIT TESTOVI: ApiKlijent i Ui. Fetch i preusmjeravanje su lažni (vi.fn), bez mreže.
import { describe, it, expect, vi } from "vitest";
import { ApiKlijent } from "../../../Brbljator/wwwroot/js/api.js";
import { Ui } from "../../../Brbljator/wwwroot/js/ui.js";
import { odgovor, redom } from "../pomocnici/lazni.js";

describe("ApiKlijent", () => {
    it("GET bez tijela ne šalje zaglavlja ni body", async () => {
        const fetch = redom(odgovor(200, [1]));
        await new ApiKlijent(fetch, vi.fn()).zahtjev("/api/jezici");

        expect(fetch).toHaveBeenCalledWith("/api/jezici", { method: "GET" });
    });

    it("POST s tijelom šalje JSON i zaglavlje Content-Type", async () => {
        const fetch = redom(odgovor(200, {}));
        await new ApiKlijent(fetch, vi.fn()).zahtjev("/x", { metoda: "POST", tijelo: { a: 1 } });

        expect(fetch).toHaveBeenCalledWith("/x", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: '{"a":1}'
        });
    });

    it("tijelo false se također šalje (blokada korisnika)", async () => {
        const fetch = redom(odgovor(204));
        await new ApiKlijent(fetch, vi.fn()).zahtjev("/x", { metoda: "PUT", tijelo: false });

        expect(fetch.mock.calls[0][1].body).toBe("false");
    });

    it("401 preusmjerava na prijavu i vraća status 401", async () => {
        const preusmjeri = vi.fn();
        const r = await new ApiKlijent(redom(odgovor(401, { poruka: "x" })), preusmjeri).zahtjev("/api/fraze");

        expect(preusmjeri).toHaveBeenCalledWith("index.html");
        expect(r).toEqual({ ok: false, status: 401, podaci: {} });
    });

    it("401 se ne preusmjerava ako je preusmjeriNa401 = false (pogrešna lozinka)", async () => {
        const preusmjeri = vi.fn();
        const r = await new ApiKlijent(redom(odgovor(401, { poruka: "Krivo" })), preusmjeri)
            .zahtjev("/api/auth/login", { metoda: "POST", tijelo: {}, preusmjeriNa401: false });

        expect(preusmjeri).not.toHaveBeenCalled();
        expect(r).toEqual({ ok: false, status: 401, podaci: { poruka: "Krivo" } });
    });

    it("uspješan odgovor vraća ok, status i podatke", async () => {
        const r = await new ApiKlijent(redom(odgovor(200, { id: 3 })), vi.fn()).zahtjev("/api/profil");

        expect(r).toEqual({ ok: true, status: 200, podaci: { id: 3 } });
    });

    it("odgovor bez JSON tijela (npr. 204) daje prazan objekt", async () => {
        const r = await new ApiKlijent(redom(odgovor(204)), vi.fn()).zahtjev("/api/auth/logout", { metoda: "POST" });

        expect(r).toEqual({ ok: true, status: 204, podaci: {} });
    });

    it("greška (500) ima ok = false, ali se ne preusmjerava", async () => {
        const preusmjeri = vi.fn();
        const r = await new ApiKlijent(redom(odgovor(500, { poruka: "Greška" })), preusmjeri).zahtjev("/x");

        expect(r.ok).toBe(false);
        expect(preusmjeri).not.toHaveBeenCalled();
    });

    it("zadano preusmjeravanje (location.href) ne baca grešku pri 401", async () => {
        // jsdom samo prijavi da navigacija nije implementirana, pa test provjerava da se tok ne prekine
        const klijent = new ApiKlijent(redom(odgovor(401)));

        const r = await klijent.zahtjev("/api/fraze");

        expect(r.status).toBe(401);
    });
});

describe("Ui", () => {
    it("element stvara element s tekstom (textContent) i klasom", () => {
        const e = Ui.element("p", "<b>x</b>", "pitanje");

        expect(e.tagName).toBe("P");
        expect(e.textContent).toBe("<b>x</b>");   // nije HTML, nego tekst
        expect(e.className).toBe("pitanje");
    });

    it("element bez teksta i klase nema ni jedno ni drugo", () => {
        const e = Ui.element("div");

        expect(e.textContent).toBe("");
        expect(e.className).toBe("");
    });

    it("gumb je tipa button i reagira na klik", () => {
        const akcija = vi.fn();
        const g = Ui.gumb("Ok", akcija, "opasno");

        g.click();

        expect(g.type).toBe("button");
        expect(g.className).toBe("opasno");
        expect(akcija).toHaveBeenCalledOnce();
    });
});
