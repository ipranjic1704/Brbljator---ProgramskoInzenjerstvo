// @vitest-environment jsdom
// UNIT TESTOVI klasa stranica: PrijavaStranica, PocetnaStranica, RegistracijaStranica, ProfilStranica.
// ApiKlijent je zamijenjen lažnim objektom (mock); DOM je stvaran (jsdom).
import { describe, it, expect, vi, beforeEach } from "vitest";
import { PrijavaStranica } from "../../../Brbljator/wwwroot/js/prijava.js";
import { PocetnaStranica } from "../../../Brbljator/wwwroot/js/pocetna.js";
import { RegistracijaStranica } from "../../../Brbljator/wwwroot/js/registracija.js";
import { ProfilStranica } from "../../../Brbljator/wwwroot/js/profil.js";
import { dom } from "../pomocnici/lazni.js";

// Lažni ApiKlijent: zahtjev vraća zadani odgovor, preusmjeri je spy
function lazniApi(odgovor = { ok: true, status: 200, podaci: {} }) {
    return {
        zahtjev: vi.fn().mockResolvedValue(odgovor),
        preusmjeri: vi.fn()
    };
}

const DOM_PRIJAVA = `
  <form id="forma"><input id="ime" value="ana"><input id="lozinka" value="tajna123">
  <p id="poruka"></p></form>`;

describe("PrijavaStranica", () => {
    let $;
    beforeEach(() => { $ = dom(DOM_PRIJAVA); });

    it("uspješna prijava običnog korisnika vodi na početnu", async () => {
        const api = lazniApi({ ok: true, status: 200, podaci: { isAdmin: false } });
        const r = await new PrijavaStranica(api, { forma: $("forma"), ime: $("ime"), lozinka: $("lozinka"), poruka: $("poruka") }).posalji();

        expect(r).toBe("uspjeh");
        expect(api.zahtjev).toHaveBeenCalledWith("/api/auth/login", expect.objectContaining({
            metoda: "POST", tijelo: { korisnickoIme: "ana", lozinka: "tajna123" }, preusmjeriNa401: false
        }));
        expect(api.preusmjeri).toHaveBeenCalledWith("pocetna.html");
    });

    it("admin se preusmjerava na administraciju", async () => {
        const api = lazniApi({ ok: true, status: 200, podaci: { isAdmin: true } });
        await new PrijavaStranica(api, { forma: $("forma"), ime: $("ime"), lozinka: $("lozinka"), poruka: $("poruka") }).posalji();

        expect(api.preusmjeri).toHaveBeenCalledWith("admin.html");
    });

    it("neuspjeh prikazuje poruku servera i prazni lozinku", async () => {
        const api = lazniApi({ ok: false, status: 401, podaci: { poruka: "Pogrešno" } });
        const r = await new PrijavaStranica(api, { forma: $("forma"), ime: $("ime"), lozinka: $("lozinka"), poruka: $("poruka") }).posalji();

        expect(r).toBe("neuspjeh");
        expect($("poruka").textContent).toBe("Pogrešno");
        expect($("lozinka").value).toBe("");
        expect(api.preusmjeri).not.toHaveBeenCalled();
    });

    it("neuspjeh bez poruke servera ima zadani tekst", async () => {
        const api = lazniApi({ ok: false, status: 500, podaci: {} });
        await new PrijavaStranica(api, { forma: $("forma"), ime: $("ime"), lozinka: $("lozinka"), poruka: $("poruka") }).posalji();

        expect($("poruka").textContent).toBe("Prijava nije uspjela.");
    });

    it("submit forme pokreće prijavu i sprječava osvježavanje", async () => {
        const api = lazniApi({ ok: true, status: 200, podaci: { isAdmin: false } });
        new PrijavaStranica(api, { forma: $("forma"), ime: $("ime"), lozinka: $("lozinka"), poruka: $("poruka") }).povezi();

        $("forma").dispatchEvent(new Event("submit", { cancelable: true }));
        await vi.waitFor(() => expect(api.zahtjev).toHaveBeenCalled());
    });
});

describe("PocetnaStranica", () => {
    let $;
    beforeEach(() => { $ = dom(`<span id="korisnik"></span><button id="odjava">Odjava</button>`); });

    it("prikazuje ime prijavljenog korisnika", async () => {
        const api = lazniApi({ ok: true, status: 200, podaci: { korisnickoIme: "ana" } });
        await new PocetnaStranica(api, { korisnik: $("korisnik"), odjava: $("odjava") }).pokreni();

        expect($("korisnik").textContent).toBe("ana");
    });

    it("ako nije prijavljen, šalje na prijavu", async () => {
        const api = lazniApi({ ok: false, status: 401, podaci: {} });
        await new PocetnaStranica(api, { korisnik: $("korisnik"), odjava: $("odjava") }).pokreni();

        expect(api.preusmjeri).toHaveBeenCalledWith("index.html");
    });

    it("odjava šalje zahtjev i vraća na prijavu", async () => {
        const api = lazniApi();
        new PocetnaStranica(api, { korisnik: $("korisnik"), odjava: $("odjava") }).povezi();

        $("odjava").click();
        await vi.waitFor(() => expect(api.preusmjeri).toHaveBeenCalledWith("index.html"));
        expect(api.zahtjev).toHaveBeenCalledWith("/api/auth/logout", { metoda: "POST" });
    });
});

describe("RegistracijaStranica", () => {
    const HTML = `
      <form id="forma">
        <input id="ime" value="ana"><input id="email" value="ana@mail.hr">
        <input id="lozinka" value="tajna123"><input id="ponovljena" value="tajna123">
        <p id="poruka"></p>
      </form>`;
    let $;
    const stranica = (api) => new RegistracijaStranica(api, {
        forma: $("forma"), ime: $("ime"), email: $("email"), lozinka: $("lozinka"),
        ponovljena: $("ponovljena"), poruka: $("poruka")
    });
    beforeEach(() => { $ = dom(HTML); });

    it("lozinke koje se ne podudaraju odbijaju se bez slanja na poslužitelj", async () => {
        $("ponovljena").value = "drugaLozinka1";
        const api = lazniApi();

        const r = await stranica(api).posalji();

        expect(r).toBe("lokalnaGreska");
        expect($("poruka").textContent).toBe("Lozinke se ne podudaraju.");
        expect(api.zahtjev).not.toHaveBeenCalled();
    });

    it("provjeriPodudaranje vraća null kad su lozinke iste", () => {
        expect(stranica(lazniApi()).provjeriPodudaranje()).toBeNull();
    });

    it("uspješna registracija šalje podatke i vodi na početnu", async () => {
        const api = lazniApi({ ok: true, status: 201, podaci: {} });

        const r = await stranica(api).posalji();

        expect(r).toBe("uspjeh");
        expect(api.zahtjev).toHaveBeenCalledWith("/api/auth/registracija", expect.objectContaining({
            metoda: "POST", tijelo: { korisnickoIme: "ana", email: "ana@mail.hr", lozinka: "tajna123" }
        }));
        expect(api.preusmjeri).toHaveBeenCalledWith("pocetna.html");
    });

    it("poslužiteljska greška prikazuje njegovu poruku", async () => {
        const api = lazniApi({ ok: false, status: 400, podaci: { poruka: "Korisničko ime je zauzeto." } });

        const r = await stranica(api).posalji();

        expect(r).toBe("neuspjeh");
        expect($("poruka").textContent).toBe("Korisničko ime je zauzeto.");
    });

    it("greška bez poruke ima zadani tekst", async () => {
        await stranica(lazniApi({ ok: false, status: 500, podaci: {} })).posalji();

        expect($("poruka").textContent).toBe("Registracija nije uspjela.");
    });

    it("povezi reagira na submit", async () => {
        const api = lazniApi({ ok: true, status: 201, podaci: {} });
        stranica(api).povezi();

        $("forma").dispatchEvent(new Event("submit", { cancelable: true }));
        await vi.waitFor(() => expect(api.zahtjev).toHaveBeenCalled());
    });
});

describe("ProfilStranica", () => {
    const HTML = `
      <form id="forma">
        <input id="ime"><input id="email"><input id="trenutna" value="stara123">
        <input id="nova" value=""><input id="ponovljena" value="">
        <p id="poruka"></p>
      </form>`;
    let $;
    const stranica = (api) => new ProfilStranica(api, {
        forma: $("forma"), ime: $("ime"), email: $("email"), trenutna: $("trenutna"),
        nova: $("nova"), ponovljena: $("ponovljena"), poruka: $("poruka")
    });
    beforeEach(() => { $ = dom(HTML); });

    it("pokreni popunjava polja podacima profila", async () => {
        const api = lazniApi({ ok: true, status: 200, podaci: { korisnickoIme: "ana", email: "a@b.hr" } });
        await stranica(api).pokreni();

        expect($("ime").value).toBe("ana");
        expect($("email").value).toBe("a@b.hr");
    });

    it("pokreni prikazuje grešku ako se profil ne može učitati", async () => {
        await stranica(lazniApi({ ok: false, status: 500, podaci: {} })).pokreni();

        expect($("poruka").textContent).toBe("Profil nije moguće učitati.");
        expect($("poruka").className).toBe("greska");
    });

    it("pokreni ne prikazuje grešku pri 401 (ApiKlijent već preusmjerava)", async () => {
        await stranica(lazniApi({ ok: false, status: 401, podaci: {} })).pokreni();

        expect($("poruka").textContent).toBe("");
    });

    it("nove lozinke koje se ne podudaraju odbijaju se lokalno", async () => {
        $("nova").value = "nova12345";
        $("ponovljena").value = "druga12345";
        const api = lazniApi();

        const r = await stranica(api).spremi();

        expect(r).toBe("lokalnaGreska");
        expect($("poruka").textContent).toBe("Nove lozinke se ne podudaraju.");
        expect(api.zahtjev).not.toHaveBeenCalled();
    });

    it("uspješno spremanje čisti lozinka polja i javlja uspjeh", async () => {
        $("ime").value = "ana2"; $("email").value = "a2@b.hr";
        $("nova").value = "nova12345"; $("ponovljena").value = "nova12345";
        const api = lazniApi({ ok: true, status: 204, podaci: {} });

        const r = await stranica(api).spremi();

        expect(r).toBe("uspjeh");
        expect(api.zahtjev).toHaveBeenCalledWith("/api/profil", expect.objectContaining({
            metoda: "PUT",
            tijelo: { korisnickoIme: "ana2", email: "a2@b.hr", trenutnaLozinka: "stara123", novaLozinka: "nova12345" }
        }));
        expect($("nova").value).toBe("");
        expect($("trenutna").value).toBe("");
        expect($("poruka").className).toBe("tocno");
    });

    it("401 pri spremanju vraća nijePrijavljen", async () => {
        const r = await stranica(lazniApi({ ok: false, status: 401, podaci: {} })).spremi();

        expect(r).toBe("nijePrijavljen");
    });

    it("greška servera (npr. kriva lozinka) se prikazuje", async () => {
        const api = lazniApi({ ok: false, status: 400, podaci: { poruka: "Trenutna lozinka nije točna." } });

        const r = await stranica(api).spremi();

        expect(r).toBe("neuspjeh");
        expect($("poruka").textContent).toBe("Trenutna lozinka nije točna.");
        expect($("poruka").className).toBe("greska");
    });

    it("greška bez poruke ima zadani tekst", async () => {
        await stranica(lazniApi({ ok: false, status: 500, podaci: {} })).spremi();

        expect($("poruka").textContent).toBe("Spremanje nije uspjelo.");
    });
});
