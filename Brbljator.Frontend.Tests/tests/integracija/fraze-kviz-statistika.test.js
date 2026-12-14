// @vitest-environment jsdom
// INTEGRACIJSKI TESTOVI: fraze, sva četiri tipa kviza i statistika s pravim backendom i bazom.
// Tok je isti kao kod korisnika: dodaj frazu, filtriraj, uredi, obriši, riješi kvizove, pogledaj statistiku.
import { describe, it, expect, vi, beforeAll, afterAll } from "vitest";
import { ApiKlijent } from "../../../Brbljator/wwwroot/js/api.js";
import { FrazeStranica } from "../../../Brbljator/wwwroot/js/fraze.js";
import { StatistikaStranica } from "../../../Brbljator/wwwroot/js/statistika.js";
import { pokreniBackend } from "../pomocnici/backend.js";
import { fetchSKolacicima } from "../pomocnici/kolacici.js";
import { dom } from "../pomocnici/lazni.js";

// Točni prijevodi koje testovi znaju unaprijed (za odgovore koji moraju biti točni)
const PRIJEVODI = { dog: "pas", bird: "ptica", cat: "mačka", pig: "svinja", fish: "riba" };

let backend;
let api;

beforeAll(async () => {
    backend = await pokreniBackend();
    api = new ApiKlijent(fetchSKolacicima(backend.adresa), vi.fn());
    // Novi korisnik koji sam sebi dodaje frazu i rješava kvizove
    const ime = "f" + Math.random().toString(36).slice(2, 10);
    await api.zahtjev("/api/auth/registracija", {
        metoda: "POST", tijelo: { korisnickoIme: ime, email: `${ime}@mail.hr`, lozinka: "tajna123" }
    });
}, 240000);

afterAll(async () => { await backend?.zaustavi(); });

const DOM_FRAZE = `
  <form id="forma">
    <select id="jezik"></select>
    <input id="tekst"><input id="znacenje"><input id="situacija">
    <button id="spremi" type="submit">Dodaj frazu</button>
    <button id="odustani" type="button" hidden>Odustani</button>
    <p id="poruka"></p>
  </form>
  <select id="filterJezik"><option value="">Svi</option></select>
  <select id="sortiranje"><option value="">Datumu</option><option value="jezik">Jeziku</option></select>
  <input id="pretraga">
  <table id="tablica"></table>
  <p id="prazno" hidden></p>`;

const DOM_KVIZ = `
  <form id="forma">
    <select id="tip"><option>FlipCard</option><option>Abcd</option><option>Upisivanje</option><option>Povezivanje</option></select>
    <select id="odabir"><option>Nasumicno</option><option>PoGreskama</option></select>
    <select id="jezik"></select>
    <input id="broj" value="1">
  </form>
  <div id="kviz"></div>
  <p id="poruka"></p>`;

const DOM_STATISTIKA = `
  <p id="niz"></p><p id="poruka"></p><p id="ukupno"></p>
  <table id="tablica" hidden><tbody></tbody></table>`;

describe("FrazeStranica (integracija)", () => {
    let $;
    let stranica;

    it("pokreni učitava pet početnih jezika i prazan popis", async () => {
        $ = dom(DOM_FRAZE);
        stranica = new FrazeStranica(api, {
            jezik: $("jezik"), tekst: $("tekst"), znacenje: $("znacenje"), situacija: $("situacija"),
            spremi: $("spremi"), odustani: $("odustani"), poruka: $("poruka"), tablica: $("tablica"),
            prazno: $("prazno"), filterJezik: $("filterJezik"), sortiranje: $("sortiranje"),
            pretraga: $("pretraga"), forma: $("forma")
        }).povezi();

        await stranica.pokreni();

        expect($("jezik").options).toHaveLength(5);
        expect($("tablica").rows).toHaveLength(0);
        expect($("prazno").hidden).toBe(false);
    });

    it("dodavanje pet fraza vidljivo je na popisu", async () => {
        for (const [tekst, znacenje] of Object.entries(PRIJEVODI)) {
            $("jezik").value = "1";
            $("tekst").value = tekst;
            $("znacenje").value = znacenje;
            const r = await stranica.posalji();
            expect(r).toBe("uspjeh");
        }

        expect($("tablica").rows).toHaveLength(5);
        expect($("prazno").hidden).toBe(true);
    });

    it("duplikat s istim značenjem odbija se porukom s poslužitelja", async () => {
        $("jezik").value = "1";
        $("tekst").value = "DOG";
        $("znacenje").value = "Pas";

        const r = await stranica.posalji();

        expect(r).toBe("neuspjeh");
        expect($("poruka").textContent).toBe("Već imate ovu frazu s istim značenjem.");
    });

    it("pretraga filtrira popis", async () => {
        $("pretraga").value = "bi";
        await stranica.ucitajFraze();

        expect($("tablica").rows).toHaveLength(1);
        expect($("tablica").rows[0].cells[0].textContent).toBe("bird");
    });

    it("uređivanje mijenja značenje na poslužitelju", async () => {
        $("pretraga").value = "";
        await stranica.ucitajFraze();
        const dog = [...$("tablica").rows].find(r => r.cells[0].textContent === "dog");
        const [uredi] = dog.cells[4].querySelectorAll("button");

        uredi.click();
        expect($("tekst").value).toBe("dog");
        $("znacenje").value = "pseto";
        await stranica.posalji();

        const popis = await api.zahtjev("/api/fraze");
        expect(popis.podaci.find(f => f.tekst === "dog").znacenje).toBe("pseto");
        // Vraćeno na „pas“ da kvizovi kasnije imaju točan odgovor
        PRIJEVODI.dog = "pseto";
    });

    it("brisanje (uz potvrdu) uklanja frazu s popisa", async () => {
        stranica = new FrazeStranica(api, {
            jezik: $("jezik"), tekst: $("tekst"), znacenje: $("znacenje"), situacija: $("situacija"),
            spremi: $("spremi"), odustani: $("odustani"), poruka: $("poruka"), tablica: $("tablica"),
            prazno: $("prazno"), filterJezik: $("filterJezik"), sortiranje: $("sortiranje"),
            pretraga: $("pretraga"), forma: $("forma")
        }, () => true);
        await stranica.ucitajFraze();
        const fish = [...$("tablica").rows].find(r => r.cells[0].textContent === "fish");

        fish.cells[4].querySelectorAll("button")[1].click();   // Obriši

        await vi.waitFor(() => expect($("tablica").rows).toHaveLength(4));
        delete PRIJEVODI.fish;
    });
});
