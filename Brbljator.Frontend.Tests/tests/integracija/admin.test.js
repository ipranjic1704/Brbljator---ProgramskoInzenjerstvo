// @vitest-environment jsdom
// INTEGRACIJSKI TESTOVI administracije: pravi backend, prava prijava admina i običnog korisnika.
import { describe, it, expect, vi, beforeAll, afterAll } from "vitest";
import { ApiKlijent } from "../../../Brbljator/wwwroot/js/api.js";
import { PrijavaStranica } from "../../../Brbljator/wwwroot/js/prijava.js";
import { AdminStranica } from "../../../Brbljator/wwwroot/js/admin.js";
import { pokreniBackend } from "../pomocnici/backend.js";
import { fetchSKolacicima } from "../pomocnici/kolacici.js";
import { dom } from "../pomocnici/lazni.js";

let backend;
beforeAll(async () => { backend = await pokreniBackend(); }, 240000);
afterAll(async () => { await backend?.zaustavi(); });

const DOM_ADMIN = `<table id="tablica"></table><p id="poruka"></p><button id="odjava">Odjava</button>`;

function klijent() {
    const preusmjeri = vi.fn();
    return { api: new ApiKlijent(fetchSKolacicima(backend.adresa), preusmjeri), preusmjeri };
}

// Elementi za prijavu stvaraju se izvan dokumenta, da se stranica admina ne odspoji
function prijaviSe(api, ime, lozinka) {
    const mk = (tag, svojstva = {}) => Object.assign(document.createElement(tag), svojstva);
    return new PrijavaStranica(api, {
        forma: mk("form"), ime: mk("input", { value: ime }), lozinka: mk("input", { value: lozinka }), poruka: mk("p")
    }).posalji();
}

describe("AdminStranica (integracija)", () => {
    it("admin vidi sve korisnike, a običan korisnik dobiva 403 i preusmjeravanje", async () => {
        const admin = klijent();
        expect(await prijaviSe(admin.api, "admin", "admin123")).toBe("uspjeh");

        const $ = dom(DOM_ADMIN);
        await new AdminStranica(admin.api, { tablica: $("tablica"), poruka: $("poruka"), odjava: $("odjava") }).ucitaj();
        const imena = [...$("tablica").rows].map(r => r.cells[1].textContent);
        expect(imena).toEqual(expect.arrayContaining(["admin", "test"]));

        const obican = klijent();
        await prijaviSe(obican.api, "test", "test123");
        await new AdminStranica(obican.api, { tablica: $("tablica"), poruka: $("poruka"), odjava: $("odjava") }).ucitaj();

        expect(obican.preusmjeri).toHaveBeenCalledWith("pocetna.html");
    });

    it("blokada korisnika onemogućuje njegovu prijavu, a odblokiranje je vraća", async () => {
        const admin = klijent();
        await prijaviSe(admin.api, "admin", "admin123");
        const ime = "b" + Math.random().toString(36).slice(2, 10);
        // Registracija prijavljuje novog korisnika u istom klijentu, pa se radi u zasebnom klijentu
        await klijent().api.zahtjev("/api/auth/registracija", {
            metoda: "POST", tijelo: { korisnickoIme: ime, email: `${ime}@mail.hr`, lozinka: "tajna123" }
        });
        const id = (await admin.api.zahtjev("/api/admin/korisnici")).podaci.find(k => k.korisnickoIme === ime).id;

        const $ = dom(DOM_ADMIN);
        const stranica = new AdminStranica(admin.api, { tablica: $("tablica"), poruka: $("poruka"), odjava: $("odjava") });

        await stranica.promijeniBlokadu(id, true);
        expect(await prijaviSe(klijent().api, ime, "tajna123")).toBe("neuspjeh");

        await stranica.promijeniBlokadu(id, false);
        expect(await prijaviSe(klijent().api, ime, "tajna123")).toBe("uspjeh");
    });

    it("admin ne može blokirati vlastiti račun (poruka s poslužitelja)", async () => {
        const admin = klijent();
        await prijaviSe(admin.api, "admin", "admin123");
        const $ = dom(DOM_ADMIN);
        const stranica = new AdminStranica(admin.api, { tablica: $("tablica"), poruka: $("poruka"), odjava: $("odjava") });
        const mojId = (await admin.api.zahtjev("/api/admin/korisnici")).podaci.find(k => k.korisnickoIme === "admin").id;

        await stranica.promijeniBlokadu(mojId, true);

        expect($("poruka").textContent).toBe("Ne možete blokirati vlastiti račun.");
    });
});
