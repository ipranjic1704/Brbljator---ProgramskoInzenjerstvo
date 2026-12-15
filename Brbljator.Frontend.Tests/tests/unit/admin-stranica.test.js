// @vitest-environment jsdom
// UNIT TESTOVI: FormatStatistike, StatistikaStranica, TablicaKorisnika, AdminStranica.
import { describe, it, expect, vi, beforeEach } from "vitest";
import { FormatStatistike, StatistikaStranica } from "../../../Brbljator/wwwroot/js/statistika.js";
import { TablicaKorisnika, AdminStranica } from "../../../Brbljator/wwwroot/js/admin.js";
import { dom } from "../pomocnici/lazni.js";

function lazniApi(...odgovori) {
    const zahtjev = vi.fn();
    for (const o of odgovori) zahtjev.mockResolvedValueOnce(o);
    return { zahtjev, preusmjeri: vi.fn() };
}
const ok = (podaci) => ({ ok: true, status: 200, podaci });
const greska = (status, podaci = {}) => ({ ok: false, status, podaci });

describe("TablicaKorisnika", () => {
    let $;
    beforeEach(() => { $ = dom(`<table id="tablica"></table>`); });

    it("ispunjava red po korisniku s podacima i gumbom", () => {
        const naPromjenu = vi.fn();
        new TablicaKorisnika($("tablica"), naPromjenu).ispuni([
            { id: 1, korisnickoIme: "admin", email: "a@b.hr", isAdmin: true, blokiran: false },
            { id: 2, korisnickoIme: "test", email: "t@b.hr", isAdmin: false, blokiran: true }
        ]);

        const redovi = $("tablica").rows;
        expect(redovi).toHaveLength(2);
        expect(redovi[0].cells[3].textContent).toBe("administrator");
        expect(redovi[0].cells[4].textContent).toBe("aktivan");
        expect(redovi[1].cells[3].textContent).toBe("korisnik");
        expect(redovi[1].cells[4].textContent).toBe("blokiran");
    });

    it("gumb blokira aktivnog (opasno) i odblokira blokiranog", () => {
        const naPromjenu = vi.fn();
        new TablicaKorisnika($("tablica"), naPromjenu).ispuni([
            { id: 1, korisnickoIme: "a", email: "x", isAdmin: false, blokiran: false },
            { id: 2, korisnickoIme: "b", email: "y", isAdmin: false, blokiran: true }
        ]);

        const [aktivan, blokiran] = [...$("tablica").querySelectorAll("button")];
        expect(aktivan.textContent).toBe("Blokiraj");
        expect(aktivan.className).toBe("opasno");
        expect(blokiran.textContent).toBe("Odblokiraj");
        expect(blokiran.className).toBe("");

        aktivan.click();
        blokiran.click();
        expect(naPromjenu).toHaveBeenNthCalledWith(1, 1, true);
        expect(naPromjenu).toHaveBeenNthCalledWith(2, 2, false);
    });

    it("ispuni zamjenjuje prethodni sadržaj", () => {
        const t = new TablicaKorisnika($("tablica"), vi.fn());
        t.ispuni([{ id: 1, korisnickoIme: "a", email: "x", isAdmin: false, blokiran: false }]);
        t.ispuni([]);

        expect($("tablica").rows).toHaveLength(0);
    });

    it("tekst korisnika se ne tumači kao HTML", () => {
        new TablicaKorisnika($("tablica"), vi.fn()).ispuni([
            { id: 1, korisnickoIme: "<img src=x>", email: "x", isAdmin: false, blokiran: false }
        ]);

        expect($("tablica").rows[0].cells[1].textContent).toBe("<img src=x>");
        expect($("tablica").querySelector("img")).toBeNull();
    });
});

describe("AdminStranica", () => {
    const HTML = `<table id="tablica"></table><p id="poruka"></p><button id="odjava">Odjava</button>`;
    let $;
    const stranica = (api) => new AdminStranica(api, {
        tablica: $("tablica"), poruka: $("poruka"), odjava: $("odjava")
    });
    beforeEach(() => { $ = dom(HTML); });

    it("ucitaj ispunjava tablicu korisnicima", async () => {
        const api = lazniApi(ok([{ id: 1, korisnickoIme: "a", email: "x", isAdmin: false, blokiran: false }]));

        await stranica(api).ucitaj();

        expect($("tablica").rows).toHaveLength(1);
    });

    it("403 preusmjerava na početnu, a 401 ne radi ništa (ApiKlijent)", async () => {
        const a = lazniApi(greska(403));
        await stranica(a).ucitaj();
        expect(a.preusmjeri).toHaveBeenCalledWith("pocetna.html");

        const b = lazniApi(greska(401));
        await stranica(b).ucitaj();
        expect(b.preusmjeri).not.toHaveBeenCalled();
    });

    it("ucitaj bez uspjeha ne dira tablicu", async () => {
        await stranica(lazniApi(greska(500))).ucitaj();

        expect($("tablica").rows).toHaveLength(0);
    });

    it("blokiranje šalje PUT i ponovno učitava tablicu", async () => {
        // Prvo PUT (204 -> ok), zatim ponovno učitavanje popisa
        const api = lazniApi({ ok: true, status: 204, podaci: {} }, ok([]));

        await stranica(api).promijeniBlokadu(7, true);

        expect(api.zahtjev).toHaveBeenNthCalledWith(1, "/api/admin/korisnici/7/blokiran",
            { metoda: "PUT", tijelo: true });
        expect(api.zahtjev).toHaveBeenNthCalledWith(2, "/api/admin/korisnici");
        expect(api.zahtjev).toHaveBeenCalledTimes(2);
        expect($("poruka").textContent).toBe("");
    });

    it("neuspjela promjena prikazuje poruku servera", async () => {
        const api = lazniApi(greska(400, { poruka: "Ne možete blokirati vlastiti račun." }), ok([]));

        await stranica(api).promijeniBlokadu(1, true);

        expect($("poruka").textContent).toBe("Ne možete blokirati vlastiti račun.");
    });

    it("neuspjela promjena bez poruke ima zadani tekst", async () => {
        const api = lazniApi(greska(500), ok([]));

        await stranica(api).promijeniBlokadu(1, true);

        expect($("poruka").textContent).toBe("Promjena nije uspjela.");
    });

    it("401 pri promjeni ne prikazuje poruku", async () => {
        const api = lazniApi(greska(401), ok([]));

        await stranica(api).promijeniBlokadu(1, true);

        expect($("poruka").textContent).toBe("");
    });

    it("klik na gumb u tablici poziva promjenu blokade", async () => {
        const api = lazniApi(ok([{ id: 3, korisnickoIme: "a", email: "x", isAdmin: false, blokiran: false }]),
            ok([]), ok([]));
        const s = stranica(api);
        await s.ucitaj();

        $("tablica").querySelector("button").click();
        await vi.waitFor(() => expect(api.zahtjev).toHaveBeenCalledWith(
            "/api/admin/korisnici/3/blokiran", { metoda: "PUT", tijelo: true }));
    });

    it("odjava šalje zahtjev i vraća na prijavu", async () => {
        const api = lazniApi(ok({}));
        stranica(api).povezi();

        $("odjava").click();
        await vi.waitFor(() => expect(api.preusmjeri).toHaveBeenCalledWith("index.html"));
    });
});
