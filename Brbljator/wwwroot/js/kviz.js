import { Ui } from "./ui.js";

// UI komponenta: tablica rezultata na kraju kviza (SCRUM-25)
export class RezultatKviza {
    constructor(podrucje) {
        this.podrucje = podrucje;
    }

    // novi = gumb „Novi kviz“ koji se dodaje ispod rezultata
    prikazi(r, novi) {
        const tablica = Ui.element("table");
        const zaglavlje = tablica.createTHead().insertRow();
        for (const naslov of ["Fraza", "Točan prijevod", "Vaš odgovor", ""])
            zaglavlje.append(Ui.element("th", naslov));

        const tijelo = tablica.createTBody();
        for (const p of r.pitanja) {
            const red = tijelo.insertRow();
            // Kod FlipCarda nema upisanog odgovora, samo samoprocjena
            const odgovor = p.odgovor ?? (p.tocno ? "znam" : "ne znam");
            for (const vrijednost of [p.tekst, p.znacenje, odgovor, p.tocno ? "✓" : "✗"])
                red.insertCell().textContent = vrijednost;
            red.lastChild.className = p.tocno ? "tocno" : "greska";
        }

        this.podrucje.replaceChildren(
            Ui.element("p", `Rezultat: ${r.brojTocnih} / ${r.brojPitanja} (${r.postotak} %)`, "pitanje"),
            tablica,
            novi);
    }
}

// Stranica kviza (kviz.html). Podržava četiri tipa: FlipCard, Abcd, Upisivanje i Povezivanje.
export class KvizStranica {
    constructor(api, dom) {
        this.api = api;
        this.dom = dom;          // { forma, jezik, podrucje, poruka, tip, odabir, broj }
        this.kviz = null;        // odgovor servera: { id, tip, pitanja, ponudjeni }
        this.indeks = 0;         // trenutno pitanje
        this.rezultat = new RezultatKviza(dom.podrucje);
        this.tipovi = {
            FlipCard: (p) => this.flipCard(p),
            Abcd: (p) => this.abcd(p),
            Upisivanje: (p) => this.upisivanje(p)
        };
    }

    povezi() {
        this.dom.forma.addEventListener("submit", (e) => {
            e.preventDefault();
            this.pokreniKviz();
        });
        return this;
    }

    async pokreni() {
        const { ok, podaci } = await this.api.zahtjev("/api/jezici");
        if (!ok) return;
        for (const j of podaci)
            this.dom.jezik.add(new Option(j.naziv, j.id));
    }

    // Šalje POST; vraća podatke ili null ako nešto nije uspjelo (poruka je tada prikazana)
    async posalji(url, tijelo) {
        this.dom.poruka.textContent = "";
        const { ok, status, podaci } = await this.api.zahtjev(url, { metoda: "POST", tijelo });
        if (status === 401) return null;   // ApiKlijent je već preusmjerio

        if (!ok) {
            this.dom.poruka.textContent = podaci.poruka ?? "Zahtjev nije uspio.";
            return null;
        }
        return podaci;
    }

    odgovori(frazaId, tijelo) {
        return this.posalji(`/api/kvizovi/${this.kviz.id}/odgovori`, { frazaId, ...tijelo });
    }

    // Vraća element s porukom o ishodu pojedinog odgovora
    ishod(rezultat) {
        return Ui.element("p",
            rezultat.tocno ? "Točno!" : `Netočno. Točan odgovor: ${rezultat.tocanOdgovor}`,
            rezultat.tocno ? "tocno" : "greska");
    }

    dalje(rezultat) {
        const g = Ui.gumb(rezultat.zavrsen ? "Završi" : "Sljedeće pitanje", () => {
            if (rezultat.zavrsen) {
                this.zavrsi();
                return;
            }
            this.indeks++;
            this.prikaziPitanje();
        });
        this.dom.podrucje.append(g);
        g.focus();
    }

    async pokreniKviz() {
        const d = this.dom;
        const podaci = await this.posalji("/api/kvizovi", {
            tip: d.tip.value,
            odabir: d.odabir.value,
            jezikID: Number(d.jezik.value),
            brojPitanja: Number(d.broj.value)
        });
        if (!podaci) return;

        this.kviz = podaci;
        this.indeks = 0;
        d.forma.hidden = true;
        if (this.kviz.tip === "Povezivanje") this.povezivanje();
        else this.prikaziPitanje();
    }

    // SCRUM-25: rezultat na kraju kviza
    async zavrsi() {
        const novi = Ui.gumb("Novi kviz", () => {
            this.dom.podrucje.replaceChildren();
            this.dom.forma.hidden = false;
        });
        novi.style.marginTop = "16px";

        const { ok, status, podaci } = await this.api.zahtjev(`/api/kvizovi/${this.kviz.id}/rezultat`);
        if (status === 401) return;
        if (!ok) {
            this.dom.podrucje.replaceChildren(Ui.element("p", "Kviz je završen."), novi);
            return;
        }
        this.rezultat.prikazi(podaci, novi);
    }

    prikaziPitanje() {
        const p = this.kviz.pitanja[this.indeks];
        this.dom.podrucje.replaceChildren(
            Ui.element("p", `Pitanje ${this.indeks + 1} / ${this.kviz.pitanja.length}`),
            Ui.element("p", p.tekst, "pitanje"));

        this.tipovi[this.kviz.tip](p);
    }

    // Kartica: korisnik sam procjenjuje zna li frazu
    flipCard(p) {
        const okreni = Ui.gumb("Okreni karticu", () => {
            const ocjene = Ui.element("div", null, "izbori");
            const ocijeni = async (znam) => {
                const rezultat = await this.odgovori(p.frazaId, { znam });
                if (!rezultat) return;
                if (rezultat.zavrsen) {
                    this.zavrsi();
                    return;
                }
                this.indeks++;
                this.prikaziPitanje();
            };
            ocjene.append(
                Ui.gumb("Znam", () => ocijeni(true)),
                Ui.gumb("Ne znam", () => ocijeni(false), "sporedni"));
            okreni.replaceWith(Ui.element("p", p.znacenje, "pitanje"), ocjene);
        });
        this.dom.podrucje.append(okreni);
    }

    // Višestruki izbor: točan prijevod i netočni, izmiješano
    abcd(p) {
        const izbori = Ui.element("div", null, "izbori");
        const gumbovi = () => izbori.querySelectorAll("button");
        p.opcije.forEach((opcija, i) => {
            izbori.append(Ui.gumb(`${"ABCD"[i]}) ${opcija}`, async () => {
                gumbovi().forEach(b => b.disabled = true);
                const rezultat = await this.odgovori(p.frazaId, { odgovor: opcija });
                if (!rezultat) {
                    gumbovi().forEach(b => b.disabled = false);
                    return;
                }
                this.dom.podrucje.append(this.ishod(rezultat));
                this.dalje(rezultat);
            }));
        });
        this.dom.podrucje.append(izbori);
    }

    // Korisnik upisuje prijevod
    upisivanje(p) {
        const unos = Ui.element("form");
        const polje = Ui.element("input");
        polje.required = true;
        polje.maxLength = 300;
        polje.placeholder = "Upišite prijevod";
        const provjeri = Ui.element("button", "Provjeri");
        unos.append(polje, provjeri);

        unos.addEventListener("submit", async (e) => {
            e.preventDefault();
            provjeri.disabled = true;
            const rezultat = await this.odgovori(p.frazaId, { odgovor: polje.value });
            if (!rezultat) {
                provjeri.disabled = false;
                return;
            }
            polje.disabled = true;
            this.dom.podrucje.append(this.ishod(rezultat));
            this.dalje(rezultat);
        });

        this.dom.podrucje.append(unos);
        polje.focus();
    }

    // Povezivanje: klik na frazu, zatim klik na prijevod
    povezivanje() {
        let odabrana = null;   // { pitanje, gumb }
        let ceka = false;      // sprječava dvostruko slanje

        const lijevo = Ui.element("div", null, "izbori");
        const desno = Ui.element("div", null, "izbori");
        const stanje = Ui.element("div");

        for (const p of this.kviz.pitanja) {
            const g = Ui.gumb(p.tekst, () => {
                lijevo.querySelectorAll("button").forEach(b => b.classList.remove("odabran"));
                g.classList.add("odabran");
                odabrana = { pitanje: p, gumb: g };
            });
            lijevo.append(g);
        }

        for (const prijevod of this.kviz.ponudjeni) {
            const g = Ui.gumb(prijevod, async () => {
                if (ceka) return;
                if (!odabrana) {
                    this.dom.poruka.textContent = "Prvo odaberite frazu.";
                    return;
                }

                ceka = true;
                const { pitanje, gumb: lijeviGumb } = odabrana;
                const rezultat = await this.odgovori(pitanje.frazaId, { odgovor: prijevod });
                ceka = false;
                if (!rezultat) return;

                odabrana = null;
                lijeviGumb.disabled = true;
                lijeviGumb.classList.remove("odabran");
                lijeviGumb.classList.add(rezultat.tocno ? "pogodak" : "opasno");

                // Iskorišteni (točan) prijevod više se ne može odabrati
                const iskoristen = [...desno.children]
                    .find(b => !b.disabled && b.textContent === (rezultat.tocno ? prijevod : rezultat.tocanOdgovor));
                if (iskoristen) iskoristen.disabled = true;

                stanje.replaceChildren(this.ishod(rezultat));
                if (rezultat.zavrsen) stanje.append(Ui.gumb("Završi", () => this.zavrsi()));
            });
            desno.append(g);
        }

        const stupci = Ui.element("div", null, "stupci");
        stupci.append(lijevo, desno);
        this.dom.podrucje.replaceChildren(Ui.element("p", "Odaberite frazu, zatim njezin prijevod."), stupci, stanje);
    }
}
