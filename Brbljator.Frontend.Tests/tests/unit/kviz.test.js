// @vitest-environment jsdom
// UNIT TESTOVI: RezultatKviza (UI komponenta) i KvizStranica (sva četiri tipa kviza).
// ApiKlijent je lažni objekt, pa testovi određuju točno što poslužitelj „vraća“.
import { describe, it, expect, vi, beforeEach } from "vitest";
import { KvizStranica, RezultatKviza } from "../../../Brbljator/wwwroot/js/kviz.js";
import { dom } from "../pomocnici/lazni.js";

const HTML = `
  <form id="forma">
    <select id="tip"><option>FlipCard</option><option>Abcd</option><option>Upisivanje</option><option>Povezivanje</option></select>
    <select id="odabir"><option>Nasumicno</option><option>PoGreskama</option></select>
    <select id="jezik"></select>
    <input id="broj" value="2">
  </form>
  <div id="kviz"></div>
  <p id="poruka"></p>`;

const ok = (podaci) => ({ ok: true, status: 200, podaci });
const greska = (status, podaci = {}) => ({ ok: false, status, podaci });

function lazniApi(...odgovori) {
    const zahtjev = vi.fn();
    for (const o of odgovori) zahtjev.mockResolvedValueOnce(o);
    return { zahtjev, preusmjeri: vi.fn() };
}

const kvizFlip = {
    id: 10, tip: "FlipCard",
    pitanja: [{ frazaId: 1, tekst: "dog" }, { frazaId: 2, tekst: "cat" }]
};

describe("RezultatKviza", () => {
    it("prikazuje rezultat, tablicu pitanja i novi kviz", () => {
        const podrucje = dom(`<div id="p"></div>`)("p");
        const novi = document.createElement("button");

        new RezultatKviza(podrucje).prikazi({
            brojTocnih: 1, brojPitanja: 2, postotak: 50,
            pitanja: [
                { tekst: "dog", znacenje: "pas", odgovor: "pas", tocno: true },
                { tekst: "cat", znacenje: "mačka", odgovor: null, tocno: false }
            ]
        }, novi);

        expect(podrucje.querySelector("p.pitanje").textContent).toBe("Rezultat: 1 / 2 (50 %)");
        const redovi = podrucje.querySelectorAll("tbody tr");
        expect(redovi).toHaveLength(2);
        expect(redovi[0].cells[3].textContent).toBe("✓");
        expect(redovi[0].cells[3].className).toBe("tocno");
        expect(redovi[1].cells[2].textContent).toBe("ne znam");   // FlipCard bez odgovora
        expect(redovi[1].cells[3].className).toBe("greska");
        expect(podrucje.contains(novi)).toBe(true);
    });

    it("FlipCard s točnom samoprocjenom bez odgovora piše „znam“", () => {
        const podrucje = dom(`<div id="p"></div>`)("p");
        new RezultatKviza(podrucje).prikazi({
            brojTocnih: 1, brojPitanja: 1, postotak: 100, pitanja: [{ tekst: "a", znacenje: "b", odgovor: null, tocno: true }]
        }, document.createElement("button"));

        expect(podrucje.querySelector("tbody tr").cells[2].textContent).toBe("znam");
    });
});

describe("KvizStranica", () => {
    let $;
    beforeEach(() => { $ = dom(HTML); });

    const stranica = (api) => new KvizStranica(api, {
        forma: $("forma"), jezik: $("jezik"), podrucje: $("kviz"), poruka: $("poruka"),
        tip: $("tip"), odabir: $("odabir"), broj: $("broj")
    });

    const pokreniFormu = async (api, tip = "FlipCard") => {
        $("tip").value = tip;
        const s = stranica(api);
        await s.pokreniKviz();
        return s;
    };

    it("pokreni puni izbornik jezika", async () => {
        await stranica(lazniApi(ok([{ id: 1, naziv: "Engleski" }]))).pokreni();

        expect($("jezik").options).toHaveLength(1);
    });

    it("neuspjelo učitavanje jezika ne dodaje opcije", async () => {
        await stranica(lazniApi(greska(500))).pokreni();

        expect($("jezik").options).toHaveLength(0);
    });

    it("posalji vraća null i prikazuje poruku servera", async () => {
        const api = lazniApi(greska(400, { poruka: "Nemate nijednu frazu za odabrani jezik." }));

        const r = await stranica(api).posalji("/api/kvizovi", {});

        expect(r).toBeNull();
        expect($("poruka").textContent).toBe("Nemate nijednu frazu za odabrani jezik.");
    });

    it("posalji bez poruke servera ima zadani tekst", async () => {
        await stranica(lazniApi(greska(500))).posalji("/x", {});

        expect($("poruka").textContent).toBe("Zahtjev nije uspio.");
    });

    it("posalji pri 401 vraća null bez poruke", async () => {
        const r = await stranica(lazniApi(greska(401))).posalji("/x", {});

        expect(r).toBeNull();
        expect($("poruka").textContent).toBe("");
    });

    it("pokreniKviz šalje odabrane vrijednosti forme", async () => {
        const api = lazniApi(greska(400, {}));
        $("jezik").add(new Option("Engleski", "1"));
        $("jezik").value = "1";
        $("broj").value = "3";

        await stranica(api).pokreniKviz();

        expect(api.zahtjev).toHaveBeenCalledWith("/api/kvizovi", {
            metoda: "POST",
            tijelo: { tip: "FlipCard", odabir: "Nasumicno", jezikID: 1, brojPitanja: 3 }
        });
    });

    it("FlipCard: pitanje, okretanje, samoprocjena i sljedeće pitanje", async () => {
        const api = lazniApi(ok(kvizFlip), ok({ tocno: true, zavrsen: false }));
        await pokreniFormu(api);

        expect($("kviz").textContent).toContain("Pitanje 1 / 2");
        expect($("forma").hidden).toBe(true);

        $("kviz").querySelector("button").click();   // Okreni karticu
        expect($("kviz").querySelector("p.pitanje").textContent).toBe("dog");   // tekst fraze ostaje na vrhu
        const znam = [...$("kviz").querySelectorAll("button")].find(b => b.textContent === "Znam");
        znam.click();

        await vi.waitFor(() => expect($("kviz").textContent).toContain("Pitanje 2 / 2"));
        expect(api.zahtjev).toHaveBeenLastCalledWith("/api/kvizovi/10/odgovori", expect.objectContaining({
            metoda: "POST", tijelo: { frazaId: 1, znam: true }
        }));
    });

    it("FlipCard: „Ne znam“ šalje znam = false", async () => {
        const api = lazniApi(ok(kvizFlip), ok({ tocno: false, zavrsen: false }));
        await pokreniFormu(api);
        $("kviz").querySelector("button").click();

        [...$("kviz").querySelectorAll("button")].find(b => b.textContent === "Ne znam").click();

        await vi.waitFor(() => expect(api.zahtjev.mock.calls[1][1].tijelo).toEqual({ frazaId: 1, znam: false }));
    });

    it("FlipCard: neuspjeli odgovor ostaje na istom pitanju", async () => {
        const api = lazniApi(ok(kvizFlip), greska(409, { poruka: "Na ovo pitanje već je odgovoreno." }));
        await pokreniFormu(api);
        $("kviz").querySelector("button").click();

        [...$("kviz").querySelectorAll("button")].find(b => b.textContent === "Znam").click();

        await vi.waitFor(() => expect($("poruka").textContent).toBe("Na ovo pitanje već je odgovoreno."));
        expect($("kviz").textContent).toContain("Pitanje 1 / 2");
    });

    it("FlipCard: zadnji odgovor vodi na rezultat, a „Novi kviz“ vraća formu", async () => {
        const api = lazniApi(
            ok({ ...kvizFlip, pitanja: [kvizFlip.pitanja[0]] }),
            ok({ tocno: true, zavrsen: true }),
            ok({ brojTocnih: 1, brojPitanja: 1, postotak: 100, pitanja: [{ tekst: "dog", znacenje: "pas", tocno: true }] }));
        await pokreniFormu(api);
        $("kviz").querySelector("button").click();

        [...$("kviz").querySelectorAll("button")].find(b => b.textContent === "Znam").click();
        await vi.waitFor(() => expect($("kviz").textContent).toContain("Rezultat: 1 / 1 (100 %)"));

        [...$("kviz").querySelectorAll("button")].find(b => b.textContent === "Novi kviz").click();
        expect($("forma").hidden).toBe(false);
        expect($("kviz").children).toHaveLength(0);
    });

    it("zavrsi: neuspjel dohvat rezultata prikazuje „Kviz je završen.“", async () => {
        const api = lazniApi(ok(kvizFlip), greska(500));
        const s = await pokreniFormu(api);

        await s.zavrsi();

        expect($("kviz").textContent).toContain("Kviz je završen.");
    });

    it("zavrsi pri 401 ne mijenja područje", async () => {
        const api = lazniApi(ok(kvizFlip), greska(401));
        const s = await pokreniFormu(api);
        $("kviz").textContent = "nepromijenjeno";

        await s.zavrsi();

        expect($("kviz").textContent).toBe("nepromijenjeno");
    });

    it("Abcd: odabir opcije šalje odgovor, prikazuje ishod i sljedeće pitanje", async () => {
        const kviz = { id: 3, tip: "Abcd", pitanja: [{ frazaId: 5, tekst: "dog", opcije: ["pas", "mačka"] }] };
        const api = lazniApi(ok(kviz), ok({ tocno: false, tocanOdgovor: "pas", zavrsen: false }));
        await pokreniFormu(api, "Abcd");

        const izbori = $("kviz").querySelectorAll(".izbori button");
        expect([...izbori].map(b => b.textContent)).toEqual(["A) pas", "B) mačka"]);
        izbori[1].click();

        await vi.waitFor(() => expect($("kviz").textContent).toContain("Netočno. Točan odgovor: pas"));
        expect(api.zahtjev).toHaveBeenLastCalledWith("/api/kvizovi/3/odgovori", expect.objectContaining({
            tijelo: { frazaId: 5, odgovor: "mačka" }
        }));
        expect([...$("kviz").querySelectorAll("button")].some(b => b.textContent === "Sljedeće pitanje")).toBe(true);
    });

    it("Abcd: neuspjeh ponovo omogućuje gumbe", async () => {
        const kviz = { id: 3, tip: "Abcd", pitanja: [{ frazaId: 5, tekst: "dog", opcije: ["pas"] }] };
        const api = lazniApi(ok(kviz), greska(409));
        await pokreniFormu(api, "Abcd");

        $("kviz").querySelector(".izbori button").click();

        await vi.waitFor(() => expect($("kviz").querySelector(".izbori button").disabled).toBe(false));
    });

    it("Upisivanje: točan unos daje „Točno!“", async () => {
        const kviz = { id: 4, tip: "Upisivanje", pitanja: [{ frazaId: 6, tekst: "cat" }] };
        const api = lazniApi(ok(kviz), ok({ tocno: true, zavrsen: true }));
        await pokreniFormu(api, "Upisivanje");

        const polje = $("kviz").querySelector("input");
        polje.value = "mačka";
        $("kviz").querySelector("form").dispatchEvent(new Event("submit", { cancelable: true }));

        await vi.waitFor(() => expect($("kviz").textContent).toContain("Točno!"));
        expect(polje.disabled).toBe(true);
        expect([...$("kviz").querySelectorAll("button")].some(b => b.textContent === "Završi")).toBe(true);
    });

    it("Upisivanje: neuspjeh ponovo omogućuje „Provjeri“", async () => {
        const kviz = { id: 4, tip: "Upisivanje", pitanja: [{ frazaId: 6, tekst: "cat" }] };
        const api = lazniApi(ok(kviz), greska(400, { poruka: "Unesite odgovor" }));
        await pokreniFormu(api, "Upisivanje");

        $("kviz").querySelector("form").dispatchEvent(new Event("submit", { cancelable: true }));

        await vi.waitFor(() => expect($("kviz").querySelector("button").disabled).toBe(false));
    });

    it("Povezivanje: bez odabrane fraze traži odabir", async () => {
        const kviz = { id: 7, tip: "Povezivanje", pitanja: [{ frazaId: 1, tekst: "dog" }], ponudjeni: ["pas"] };
        const api = lazniApi(ok(kviz));
        await pokreniFormu(api, "Povezivanje");

        const desno = $("kviz").querySelectorAll(".stupci .izbori")[1].querySelector("button");
        desno.click();

        expect($("poruka").textContent).toBe("Prvo odaberite frazu.");
        expect(api.zahtjev).toHaveBeenCalledTimes(1);   // samo pokretanje kviza, odgovor nije poslan
    });

    it("Povezivanje: spajanje točnog para označuje pogodak i onemogućuje prijevod", async () => {
        const kviz = { id: 7, tip: "Povezivanje", pitanja: [{ frazaId: 1, tekst: "dog" }, { frazaId: 2, tekst: "cat" }],
            ponudjeni: ["pas", "mačka"] };
        const api = lazniApi(ok(kviz), ok({ tocno: true, zavrsen: false, tocanOdgovor: "pas" }));
        await pokreniFormu(api, "Povezivanje");

        const [lijevi, desni] = $("kviz").querySelectorAll(".stupci .izbori");
        lijevi.querySelectorAll("button")[0].click();   // dog
        desni.querySelectorAll("button")[0].click();    // pas

        await vi.waitFor(() => expect(lijevi.querySelector("button").classList.contains("pogodak")).toBe(true));
        expect(lijevi.querySelector("button").disabled).toBe(true);
        expect(desni.querySelectorAll("button")[0].disabled).toBe(true);
        expect($("kviz").textContent).toContain("Točno!");
    });

    it("Povezivanje: pogrešan par označuje grešku i nudi „Završi“ na kraju", async () => {
        const kviz = { id: 7, tip: "Povezivanje", pitanja: [{ frazaId: 1, tekst: "dog" }],
            ponudjeni: ["mačka", "pas"] };
        const api = lazniApi(ok(kviz), ok({ tocno: false, zavrsen: true, tocanOdgovor: "pas" }));
        await pokreniFormu(api, "Povezivanje");

        const [lijevi, desni] = $("kviz").querySelectorAll(".stupci .izbori");
        lijevi.querySelector("button").click();
        desni.querySelectorAll("button")[0].click();   // mačka (netočno)

        await vi.waitFor(() => expect($("kviz").textContent).toContain("Netočno. Točan odgovor: pas"));
        expect(lijevi.querySelector("button").classList.contains("opasno")).toBe(true);
        expect([...$("kviz").querySelectorAll("button")].some(b => b.textContent === "Završi")).toBe(true);
    });

    it("Povezivanje: neuspjeli odgovor ne mijenja stanje", async () => {
        const kviz = { id: 7, tip: "Povezivanje", pitanja: [{ frazaId: 1, tekst: "dog" }], ponudjeni: ["pas"] };
        const api = lazniApi(ok(kviz), greska(500));
        await pokreniFormu(api, "Povezivanje");

        const [lijevi, desni] = $("kviz").querySelectorAll(".stupci .izbori");
        lijevi.querySelector("button").click();
        desni.querySelector("button").click();

        // Pokretanje kviza + jedan odgovor (neuspjeh); lijevi gumb se ne smije onemogućiti
        await vi.waitFor(() => expect(api.zahtjev).toHaveBeenCalledTimes(2));
        expect(lijevi.querySelector("button").disabled).toBe(false);
    });

    it("Povezivanje: „Završi“ iz stanja pokreće završetak kviza", async () => {
        const kviz = { id: 7, tip: "Povezivanje", pitanja: [{ frazaId: 1, tekst: "dog" }], ponudjeni: ["pas"] };
        const api = lazniApi(ok(kviz), ok({ tocno: true, zavrsen: true, tocanOdgovor: "pas" }),
            greska(500));
        const s = await pokreniFormu(api, "Povezivanje");
        const [lijevi, desni] = $("kviz").querySelectorAll(".stupci .izbori");
        lijevi.querySelector("button").click();
        desni.querySelector("button").click();
        await vi.waitFor(() => expect($("kviz").textContent).toContain("Točno!"));

        [...$("kviz").querySelectorAll("button")].find(b => b.textContent === "Završi").click();

        await vi.waitFor(() => expect($("kviz").textContent).toContain("Kviz je završen."));
        expect(s.kviz.id).toBe(7);
    });

    it("pokretanje kviza s neuspjehom ostaje na formi", async () => {
        const api = lazniApi(greska(400, { poruka: "Odaberite tip kviza." }));

        await pokreniFormu(api);

        expect($("forma").hidden).toBe(false);
        expect($("poruka").textContent).toBe("Odaberite tip kviza.");
    });

    it("povezi reagira na submit forme", async () => {
        const api = lazniApi(ok(kvizFlip));
        stranica(api).povezi();

        $("forma").dispatchEvent(new Event("submit", { cancelable: true }));

        await vi.waitFor(() => expect($("kviz").textContent).toContain("Pitanje 1 / 2"));
    });

});
