// @vitest-environment jsdom
// UNIT TESTOVI: FormatStatistike i StatistikaStranica. ApiKlijent je lažni objekt.
import { describe, it, expect, vi, beforeEach } from "vitest";
import { FormatStatistike, StatistikaStranica } from "../../../Brbljator/wwwroot/js/statistika.js";
import { dom } from "../pomocnici/lazni.js";

function lazniApi(...odgovori) {
    const zahtjev = vi.fn();
    for (const o of odgovori) zahtjev.mockResolvedValueOnce(o);
    return { zahtjev, preusmjeri: vi.fn() };
}
const ok = (podaci) => ({ ok: true, status: 200, podaci });
const greska = (status, podaci = {}) => ({ ok: false, status, podaci });

describe("FormatStatistike", () => {
    it("postotak zaokružuje i dodaje znak, a bez pitanja je crtica", () => {
        expect(FormatStatistike.postotak(2, 3)).toBe("67 %");
        expect(FormatStatistike.postotak(0, 0)).toBe("–");
    });

    it("zbroj sumira polje svih redaka", () => {
        expect(FormatStatistike.zbroj([{ x: 2 }, { x: 5 }], "x")).toBe(7);
        expect(FormatStatistike.zbroj([], "x")).toBe(0);
    });

    it("dana koristi jedninu samo za 1", () => {
        expect(FormatStatistike.dana(1)).toBe("dan");
        expect(FormatStatistike.dana(2)).toBe("dana");
    });

    it("opis niza: aktivan, prekinut i bez niza", () => {
        expect(FormatStatistike.opisNiza({ trenutni: 3, najdulji: 5 }))
            .toBe("Učite 3 dana zaredom (najdulji niz: 5 dana).");
        expect(FormatStatistike.opisNiza({ trenutni: 0, najdulji: 1 }))
            .toBe("Niz učenja je prekinut. Najdulji niz: 1 dan.");
        expect(FormatStatistike.opisNiza({ trenutni: 0, najdulji: 0 })).toBe("");
    });

    it("datum tretira vrijeme bez oznake Z kao UTC", () => {
        const s = FormatStatistike.datum("2026-12-01T10:00:00");
        const bezZ = FormatStatistike.datum("2026-12-01T10:00:00Z");

        expect(s).toBe(bezZ);
        expect(s).toMatch(/\d/);
    });
});

describe("StatistikaStranica", () => {
    const HTML = `
      <p id="niz"></p><p id="poruka"></p><p id="ukupno"></p>
      <table id="tablica" hidden><tbody></tbody></table>`;
    let $;
    const stranica = (api) => new StatistikaStranica(api, {
        niz: $("niz"), poruka: $("poruka"), ukupno: $("ukupno"), tablica: $("tablica"),
        tijelo: document.querySelector("#tablica tbody")
    });
    beforeEach(() => { $ = dom(HTML); });

    it("prikazuje niz, ukupni sažetak i redak po jeziku", async () => {
        const api = lazniApi(
            ok({ trenutni: 2, najdulji: 2 }),
            ok([{ jezik: "Engleski", brojKvizova: 2, brojPitanja: 10, brojTocnih: 7, zadnjiKviz: "2026-12-01T10:00:00" }]));

        await stranica(api).pokreni();

        expect($("niz").textContent).toContain("Učite 2 dana");
        expect($("ukupno").textContent).toBe("Ukupno kvizova: 2, točnih odgovora: 7 / 10 (70 %)");
        expect(document.querySelectorAll("#tablica tbody tr")).toHaveLength(1);
        expect($("tablica").hidden).toBe(false);
    });

    it("bez kvizova poruka je prazna, a tablica ostaje skrivena", async () => {
        const api = lazniApi(ok({ trenutni: 0, najdulji: 0 }), ok([]));

        await stranica(api).pokreni();

        expect($("ukupno").textContent).toBe("Još niste završili nijedan kviz.");
        expect($("tablica").hidden).toBe(true);
    });

    it("niz se ne prikazuje ako dohvat ne uspije", async () => {
        const api = lazniApi(greska(500), ok([]));

        await stranica(api).pokreni();

        expect($("niz").textContent).toBe("");
    });

    it("greška statistike prikazuje poruku", async () => {
        const api = lazniApi(ok({ trenutni: 0, najdulji: 0 }), greska(500));

        await stranica(api).pokreni();

        expect($("poruka").textContent).toBe("Statistiku nije moguće učitati.");
    });

    it("401 na statistici ne mijenja stranicu (ApiKlijent preusmjerava)", async () => {
        const api = lazniApi(ok({ trenutni: 0, najdulji: 0 }), greska(401));

        await stranica(api).pokreni();

        expect($("poruka").textContent).toBe("");
        expect($("ukupno").textContent).toBe("");
    });
});
