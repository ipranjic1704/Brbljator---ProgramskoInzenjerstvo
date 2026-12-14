// @vitest-environment jsdom
// INTEGRACIJSKI TESTOVI: fraze, sva četiri tipa kviza i statistika s pravim backendom i bazom.
// Tok je isti kao kod korisnika: dodaj frazu, filtriraj, uredi, obriši, riješi kvizove, pogledaj statistiku.
import { describe, it, expect, vi, beforeAll, afterAll } from "vitest";
import { ApiKlijent } from "../../../Brbljator/wwwroot/js/api.js";
import { FrazeStranica } from "../../../Brbljator/wwwroot/js/fraze.js";
import { KvizStranica } from "../../../Brbljator/wwwroot/js/kviz.js";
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

describe("KvizStranica i StatistikaStranica (integracija)", () => {
    let $;
    let kviz;

    const novaStranica = () => {
        $ = dom(DOM_KVIZ);
        kviz = new KvizStranica(api, {
            forma: $("forma"), jezik: $("jezik"), podrucje: $("kviz"), poruka: $("poruka"),
            tip: $("tip"), odabir: $("odabir"), broj: $("broj")
        }).povezi();
        return kviz;
    };

    const gumb = (tekst) => [...$("kviz").querySelectorAll("button")].find(b => b.textContent === tekst);

    it("FlipCard: okretanje, „Znam“ i rezultat 100 %", async () => {
        novaStranica();
        await kviz.pokreni();
        $("tip").value = "FlipCard";
        $("broj").value = "1";

        await kviz.pokreniKviz();
        expect($("kviz").textContent).toContain("Pitanje 1 / 1");
        gumb("Okreni karticu").click();
        gumb("Znam").click();

        await vi.waitFor(() => expect($("kviz").textContent).toContain("Rezultat: 1 / 1 (100 %)"));
    });

    it("Abcd: odabir jednog od četiri ponuđena odgovora daje ishod i kraj kviza", async () => {
        novaStranica();
        await kviz.pokreni();
        $("tip").value = "Abcd";
        $("broj").value = "1";

        await kviz.pokreniKviz();
        const opcije = [...$("kviz").querySelectorAll(".izbori button")];
        expect(opcije).toHaveLength(4);
        opcije[0].click();

        await vi.waitFor(() => expect($("kviz").textContent).toMatch(/Točno!|Netočno\./));
        expect(gumb("Završi")).toBeDefined();
    });

    it("Upisivanje: točan prijevod iz poznatih parova", async () => {
        novaStranica();
        await kviz.pokreni();
        $("tip").value = "Upisivanje";
        $("broj").value = "1";

        await kviz.pokreniKviz();
        const pitanje = $("kviz").querySelector("p.pitanje").textContent;
        const polje = $("kviz").querySelector("input");
        polje.value = PRIJEVODI[pitanje];
        $("kviz").querySelector("form").dispatchEvent(new Event("submit", { cancelable: true }));

        await vi.waitFor(() => expect($("kviz").textContent).toContain("Točno!"));
    });

    it("Povezivanje: spajanje svih parova završava kviz", async () => {
        novaStranica();
        await kviz.pokreni();
        $("tip").value = "Povezivanje";
        $("broj").value = "2";

        await kviz.pokreniKviz();
        const [lijevo, desno] = $("kviz").querySelectorAll(".stupci .izbori");
        for (let i = 0; i < 2; i++) {
            const lijeviGumb = [...lijevo.querySelectorAll("button")].find(b => !b.disabled);
            const prijevod = PRIJEVODI[lijeviGumb.textContent];
            lijeviGumb.click();
            [...desno.querySelectorAll("button")].find(b => !b.disabled && b.textContent === prijevod).click();
            // Nakon svakog para ishod se prikazuje, a spojena fraza se onemogućuje
            await vi.waitFor(() => expect(lijeviGumb.disabled).toBe(true));
        }

        expect(gumb("Završi")).toBeDefined();
    });

    it("statistika sadrži sve završene kvizove i niz učenja", async () => {
        gumb("Završi")?.click();
        await vi.waitFor(() => expect($("kviz").textContent).toContain("Rezultat:"));

        const $s = dom(DOM_STATISTIKA);
        await new StatistikaStranica(api, {
            niz: $s("niz"), poruka: $s("poruka"), ukupno: $s("ukupno"), tablica: $s("tablica"),
            tijelo: document.querySelector("#tablica tbody")
        }).pokreni();

        expect($s("ukupno").textContent).toMatch(/^Ukupno kvizova: 4,/);
        expect($s("niz").textContent).toContain("Učite 1 dan zaredom");
        expect($s("tablica").hidden).toBe(false);
    });
});
