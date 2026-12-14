// @vitest-environment jsdom
// UNIT TESTOVI: TablicaFraza (UI komponenta) i FrazeStranica. ApiKlijent je lažni objekt.
import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import { TablicaFraza, FrazeStranica } from "../../../Brbljator/wwwroot/js/fraze.js";
import { dom } from "../pomocnici/lazni.js";

const HTML = `
  <form id="forma">
    <select id="jezik"></select>
    <input id="tekst"><input id="znacenje"><input id="situacija">
    <button id="spremi" type="submit">Dodaj frazu</button>
    <button id="odustani" type="button" hidden>Odustani</button>
    <p id="poruka"></p>
  </form>
  <select id="filterJezik"></select>
  <select id="sortiranje"><option value=""></option><option value="jezik">jezik</option></select>
  <input id="pretraga">
  <table id="tablica"></table>
  <p id="prazno"></p>`;

const ok = (podaci) => ({ ok: true, status: 200, podaci });
const greska = (status, podaci = {}) => ({ ok: false, status, podaci });

function lazniApi(...odgovori) {
    const zahtjev = vi.fn();
    for (const o of odgovori) zahtjev.mockResolvedValueOnce(o);
    return { zahtjev, preusmjeri: vi.fn() };
}

// Sastavlja objekt DOM elemenata za FrazeStranica iz trenutnog dokumenta
function elementi($) {
    return {
        jezik: $("jezik"), tekst: $("tekst"), znacenje: $("znacenje"), situacija: $("situacija"),
        spremi: $("spremi"), odustani: $("odustani"), poruka: $("poruka"), tablica: $("tablica"),
        prazno: $("prazno"), filterJezik: $("filterJezik"), sortiranje: $("sortiranje"),
        pretraga: $("pretraga"), forma: $("forma")
    };
}

describe("TablicaFraza", () => {
    let $;
    beforeEach(() => { $ = dom(HTML); });

    it("ispunjava redove i poziva akcije gumba Uredi i Obriši", () => {
        const naUredi = vi.fn();
        const naObrisi = vi.fn();
        const f = { id: 4, tekst: "dog", znacenje: "pas", jezik: "Engleski", situacija: null, jezikId: 1 };

        new TablicaFraza($("tablica"), $("prazno"), { naUredi, naObrisi }).ispuni([f]);

        const red = $("tablica").rows[0];
        expect([...red.cells].slice(0, 4).map(c => c.textContent)).toEqual(["dog", "pas", "Engleski", ""]);
        const [uredi, obrisi] = red.cells[4].querySelectorAll("button");
        uredi.click();
        obrisi.click();
        expect(naUredi).toHaveBeenCalledWith(f);
        expect(naObrisi).toHaveBeenCalledWith(f);
    });

    it("prazan popis prikazuje poruku „prazno“", () => {
        new TablicaFraza($("tablica"), $("prazno"), { naUredi: vi.fn(), naObrisi: vi.fn() }).ispuni([]);

        expect($("prazno").hidden).toBe(false);
        expect($("tablica").rows).toHaveLength(0);
    });

    it("popunjen popis skriva poruku „prazno“", () => {
        new TablicaFraza($("tablica"), $("prazno"), { naUredi: vi.fn(), naObrisi: vi.fn() })
            .ispuni([{ id: 1, tekst: "a", znacenje: "b", jezik: "x", situacija: "s" }]);

        expect($("prazno").hidden).toBe(true);
        expect($("tablica").rows[0].cells[3].textContent).toBe("s");
    });
});

describe("FrazeStranica", () => {
    let $;
    beforeEach(() => { $ = dom(HTML); });
    afterEach(() => { vi.useRealTimers(); });

    const stranica = (api, potvrdi = () => true) => new FrazeStranica(api, elementi($), potvrdi);

    it("pokreni učitava jezike u oba izbornika i fraze", async () => {
        const api = lazniApi(
            ok([{ id: 1, naziv: "Engleski" }, { id: 2, naziv: "Njemački" }]),
            ok([{ id: 9, tekst: "dog", znacenje: "pas", jezik: "Engleski", jezikId: 1, situacija: null }]));

        await stranica(api).pokreni();

        expect($("jezik").options).toHaveLength(2);
        expect($("filterJezik").options).toHaveLength(2);
        expect($("tablica").rows).toHaveLength(1);
        expect(api.zahtjev).toHaveBeenNthCalledWith(1, "/api/jezici");
    });

    it("neuspjelo učitavanje jezika ne dodaje opcije", async () => {
        await stranica(lazniApi(greska(500))).ucitajJezike();

        expect($("jezik").options).toHaveLength(0);
    });

    it("ucitajFraze šalje samo popunjene filtere", async () => {
        const api = lazniApi(ok([]));
        $("filterJezik").add(new Option("Engleski", "1"));
        $("filterJezik").value = "1";
        $("pretraga").value = "  dog  ";
        $("sortiranje").add(new Option("jezik", "jezik"));
        $("sortiranje").value = "jezik";

        await stranica(api).ucitajFraze();

        expect(api.zahtjev).toHaveBeenCalledWith("/api/fraze?jezikId=1&pretraga=dog&sortiranje=jezik");
    });

    it("ucitajFraze bez filtera šalje prazan upit", async () => {
        const api = lazniApi(ok([]));

        await stranica(api).ucitajFraze();

        expect(api.zahtjev).toHaveBeenCalledWith("/api/fraze?");
    });

    it("neuspjelo učitavanje fraza ne dira tablicu", async () => {
        await stranica(lazniApi(greska(500))).ucitajFraze();

        expect($("tablica").rows).toHaveLength(0);
    });

    it("uređivanje puni formu i prikazuje odustani", () => {
        $("jezik").add(new Option("Njemački", "2"));   // izbornik jezika mora imati opciju 2
        const s = stranica(lazniApi());

        s.zapocniUredivanje({ id: 5, jezikId: 2, tekst: "cat", znacenje: "mačka", situacija: null });

        expect($("tekst").value).toBe("cat");
        expect($("znacenje").value).toBe("mačka");
        expect($("situacija").value).toBe("");
        expect($("jezik").value).toBe("2");
        expect($("spremi").textContent).toBe("Spremi izmjene");
        expect($("odustani").hidden).toBe(false);
    });

    it("završetak uređivanja vraća formu u način dodavanja", () => {
        const s = stranica(lazniApi());
        s.zapocniUredivanje({ id: 5, jezikId: 1, tekst: "a", znacenje: "b", situacija: "c" });

        s.zavrsiUredivanje();

        expect(s.uredujeSe).toBeNull();
        expect($("tekst").value).toBe("");
        expect($("spremi").textContent).toBe("Dodaj frazu");
        expect($("odustani").hidden).toBe(true);
    });

    it("brisanje traži potvrdu i ništa ne šalje bez nje", async () => {
        const api = lazniApi();

        await stranica(api, () => false).obrisi({ id: 1, tekst: "dog" });

        expect(api.zahtjev).not.toHaveBeenCalled();
    });

    it("brisanje s potvrdom šalje DELETE i osvježava popis", async () => {
        const api = lazniApi(ok({}), ok([]));

        await stranica(api, () => true).obrisi({ id: 1, tekst: "dog" });

        expect(api.zahtjev).toHaveBeenNthCalledWith(1, "/api/fraze/1", { metoda: "DELETE" });
        expect(api.zahtjev).toHaveBeenNthCalledWith(2, "/api/fraze?");
    });

    it("brisanje fraze koja se upravo uređuje čisti formu", async () => {
        const api = lazniApi(ok({}), ok([]));
        const s = stranica(api);
        s.zapocniUredivanje({ id: 1, jezikId: 1, tekst: "dog", znacenje: "pas", situacija: null });

        await s.obrisi({ id: 1, tekst: "dog" });

        expect(s.uredujeSe).toBeNull();
    });

    it("brisanje pri 401 ne osvježava popis", async () => {
        const api = lazniApi(greska(401));

        await stranica(api, () => true).obrisi({ id: 1, tekst: "dog" });

        expect(api.zahtjev).toHaveBeenCalledTimes(1);
    });

    it("dodavanje šalje POST s jezikID kao brojem", async () => {
        const api = lazniApi(ok({}), ok([]));
        $("jezik").add(new Option("Engleski", "1"));
        $("jezik").value = "1";
        $("tekst").value = "dog";
        $("znacenje").value = "pas";

        const r = await stranica(api).posalji();

        expect(r).toBe("uspjeh");
        expect(api.zahtjev).toHaveBeenNthCalledWith(1, "/api/fraze", expect.objectContaining({
            metoda: "POST", tijelo: { jezikID: 1, tekst: "dog", znacenje: "pas", situacija: "" }
        }));
        expect($("tekst").value).toBe("");
    });

    it("uređivanje šalje PUT na ID fraze", async () => {
        const api = lazniApi(ok({}), ok([]));
        const s = stranica(api);
        s.zapocniUredivanje({ id: 8, jezikId: 1, tekst: "dog", znacenje: "pas", situacija: null });

        await s.posalji();

        expect(api.zahtjev).toHaveBeenNthCalledWith(1, "/api/fraze/8", expect.objectContaining({ metoda: "PUT" }));
    });

    it("greška servera prikazuje poruku i ostavlja unos", async () => {
        const api = lazniApi(greska(400, { poruka: "Već imate ovu frazu s istim značenjem." }));
        $("tekst").value = "dog";

        const r = await stranica(api).posalji();

        expect(r).toBe("neuspjeh");
        expect($("poruka").textContent).toBe("Već imate ovu frazu s istim značenjem.");
        expect($("tekst").value).toBe("dog");
    });

    it("greška bez poruke ima zadani tekst", async () => {
        await stranica(lazniApi(greska(500))).posalji();

        expect($("poruka").textContent).toBe("Spremanje nije uspjelo.");
    });

    it("401 pri spremanju vraća nijePrijavljen", async () => {
        const r = await stranica(lazniApi(greska(401))).posalji();

        expect(r).toBe("nijePrijavljen");
    });

    it("povezi reagira na submit, odustajanje i promjenu filtera", async () => {
        // Redoslijed: filter (popis), sortiranje (popis), spremanje (PUT), osvježavanje (popis)
        const api = lazniApi(ok([]), ok([]), ok({}), ok([]));
        const s = stranica(api).povezi();
        s.zapocniUredivanje({ id: 3, jezikId: 1, tekst: "a", znacenje: "b", situacija: null });

        $("odustani").click();
        expect(s.uredujeSe).toBeNull();

        $("filterJezik").dispatchEvent(new Event("change"));
        $("sortiranje").dispatchEvent(new Event("change"));
        await vi.waitFor(() => expect(api.zahtjev).toHaveBeenCalledTimes(2));

        $("forma").dispatchEvent(new Event("submit", { cancelable: true }));
        await vi.waitFor(() => expect(api.zahtjev).toHaveBeenCalledTimes(4));
    });

    it("pretraga se osvježava tek nakon 300 ms bez tipkanja", async () => {
        vi.useFakeTimers();
        const api = lazniApi(ok([]));
        stranica(api).povezi();

        $("pretraga").dispatchEvent(new Event("input"));
        $("pretraga").dispatchEvent(new Event("input"));   // ponovljeni unos resetira odgodu
        expect(api.zahtjev).not.toHaveBeenCalled();

        vi.advanceTimersByTime(300);
        await vi.waitFor(() => expect(api.zahtjev).toHaveBeenCalledTimes(1));
    });
});
