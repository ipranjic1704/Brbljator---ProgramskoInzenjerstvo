// @vitest-environment jsdom
// INTEGRACIJSKI TESTOVI: stvarni ApiKlijent i stranice, stvarni HTTP prema pravom backendu
// (Program.cs, kolačići, kontroleri, baza). Ništa nije zamijenjeno lažnim objektima.
import { describe, it, expect, vi, beforeAll, afterAll } from "vitest";
import { ApiKlijent } from "../../../Brbljator/wwwroot/js/api.js";
import { PrijavaStranica } from "../../../Brbljator/wwwroot/js/prijava.js";
import { PocetnaStranica } from "../../../Brbljator/wwwroot/js/pocetna.js";
import { RegistracijaStranica } from "../../../Brbljator/wwwroot/js/registracija.js";
import { ProfilStranica } from "../../../Brbljator/wwwroot/js/profil.js";
import { pokreniBackend } from "../pomocnici/backend.js";
import { fetchSKolacicima } from "../pomocnici/kolacici.js";
import { dom } from "../pomocnici/lazni.js";

let backend;
beforeAll(async () => { backend = await pokreniBackend(); }, 240000);
afterAll(async () => { await backend?.zaustavi(); });

// Novi ApiKlijent sa stvarnim fetchom i kolačićima; preusmjeravanja se bilježe umjesto da mijenjaju stranicu
function klijent() {
    const preusmjeri = vi.fn();
    return { api: new ApiKlijent(fetchSKolacicima(backend.adresa), preusmjeri), preusmjeri };
}

function jedinstvenoIme() {
    return "k" + Math.random().toString(36).slice(2, 12);
}

describe("PrijavaStranica (integracija)", () => {
    it("ispravna lozinka admina vodi na administraciju", async () => {
        const { api, preusmjeri } = klijent();
        const $ = dom(`<form id="forma"><input id="ime" value="admin"><input id="lozinka" value="admin123"><p id="poruka"></p></form>`);

        const r = await new PrijavaStranica(api, { forma: $("forma"), ime: $("ime"), lozinka: $("lozinka"), poruka: $("poruka") }).posalji();

        expect(r).toBe("uspjeh");
        expect(preusmjeri).toHaveBeenCalledWith("admin.html");
    });

    it("kriva lozinka prikazuje poruku servera (401 ne preusmjerava)", async () => {
        const { api, preusmjeri } = klijent();
        const $ = dom(`<form id="forma"><input id="ime" value="admin"><input id="lozinka" value="kriva123"><p id="poruka"></p></form>`);

        const r = await new PrijavaStranica(api, { forma: $("forma"), ime: $("ime"), lozinka: $("lozinka"), poruka: $("poruka") }).posalji();

        expect(r).toBe("neuspjeh");
        expect($("poruka").textContent).toBe("Pogrešno korisničko ime ili lozinka.");
        expect(preusmjeri).not.toHaveBeenCalled();
    });
});

describe("RegistracijaStranica i PocetnaStranica (integracija)", () => {
    it("registracija prijavljuje novog korisnika, a početna prikazuje njegovo ime", async () => {
        const { api, preusmjeri } = klijent();
        const ime = jedinstvenoIme();
        const $ = dom(`
          <form id="forma"><input id="ime" value="${ime}"><input id="email" value="${ime}@mail.hr">
          <input id="lozinka" value="tajna123"><input id="ponovljena" value="tajna123"><p id="poruka"></p></form>`);

        const r = await new RegistracijaStranica(api, {
            forma: $("forma"), ime: $("ime"), email: $("email"), lozinka: $("lozinka"),
            ponovljena: $("ponovljena"), poruka: $("poruka")
        }).posalji();
        expect(r).toBe("uspjeh");
        expect(preusmjeri).toHaveBeenCalledWith("pocetna.html");

        const $p = dom(`<span id="korisnik"></span><button id="odjava"></button>`);
        await new PocetnaStranica(api, { korisnik: $p("korisnik"), odjava: $p("odjava") }).pokreni();
        expect($p("korisnik").textContent).toBe(ime);
    });

    it("zauzeto korisničko ime vraća poruku s poslužitelja", async () => {
        const { api } = klijent();
        const $ = dom(`
          <form id="forma"><input id="ime" value="admin"><input id="email" value="novi@mail.hr">
          <input id="lozinka" value="tajna123"><input id="ponovljena" value="tajna123"><p id="poruka"></p></form>`);

        await new RegistracijaStranica(api, {
            forma: $("forma"), ime: $("ime"), email: $("email"), lozinka: $("lozinka"),
            ponovljena: $("ponovljena"), poruka: $("poruka")
        }).posalji();

        expect($("poruka").textContent).toBe("Korisničko ime je zauzeto.");
    });

    it("odjava briše kolačić: sljedeći zahtjev za /ja vraća na prijavu", async () => {
        const { api, preusmjeri } = klijent();
        const ime = jedinstvenoIme();
        await api.zahtjev("/api/auth/registracija", {
            metoda: "POST", tijelo: { korisnickoIme: ime, email: `${ime}@mail.hr`, lozinka: "tajna123" }
        });
        const $ = dom(`<span id="korisnik"></span><button id="odjava"></button>`);
        const pocetna = new PocetnaStranica(api, { korisnik: $("korisnik"), odjava: $("odjava") }).povezi();

        await pocetna.odjavi();
        await pocetna.pokreni();

        expect(preusmjeri).toHaveBeenCalledWith("index.html");
    });
});

describe("ProfilStranica (integracija)", () => {
    it("učitava profil prijavljenog korisnika i sprema promjenu imena", async () => {
        const { api } = klijent();
        const ime = jedinstvenoIme();
        await api.zahtjev("/api/auth/registracija", {
            metoda: "POST", tijelo: { korisnickoIme: ime, email: `${ime}@mail.hr`, lozinka: "tajna123" }
        });
        const $ = dom(`
          <form id="forma"><input id="ime"><input id="email"><input id="trenutna" value="tajna123">
          <input id="nova" value=""><input id="ponovljena" value=""><p id="poruka"></p></form>`);
        const stranica = new ProfilStranica(api, {
            forma: $("forma"), ime: $("ime"), email: $("email"), trenutna: $("trenutna"),
            nova: $("nova"), ponovljena: $("ponovljena"), poruka: $("poruka")
        });

        await stranica.pokreni();
        expect($("ime").value).toBe(ime);
        expect($("email").value).toBe(`${ime}@mail.hr`);

        $("ime").value = ime + "x";
        const r = await stranica.spremi();

        expect(r).toBe("uspjeh");
        expect($("poruka").textContent).toBe("Promjene su spremljene.");
        expect($("poruka").className).toBe("tocno");
    });

    it("kriva trenutna lozinka ne mijenja račun i prikazuje poruku", async () => {
        const { api } = klijent();
        const ime = jedinstvenoIme();
        await api.zahtjev("/api/auth/registracija", {
            metoda: "POST", tijelo: { korisnickoIme: ime, email: `${ime}@mail.hr`, lozinka: "tajna123" }
        });
        const $ = dom(`
          <form id="forma"><input id="ime" value="${ime}x"><input id="email" value="${ime}@mail.hr">
          <input id="trenutna" value="kriva123"><input id="nova" value=""><input id="ponovljena" value="">
          <p id="poruka"></p></form>`);

        const r = await new ProfilStranica(api, {
            forma: $("forma"), ime: $("ime"), email: $("email"), trenutna: $("trenutna"),
            nova: $("nova"), ponovljena: $("ponovljena"), poruka: $("poruka")
        }).spremi();

        expect(r).toBe("neuspjeh");
        expect($("poruka").textContent).toBe("Trenutna lozinka nije točna.");
    });
});
