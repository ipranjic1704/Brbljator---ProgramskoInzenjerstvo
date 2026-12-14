import { Ui } from "./ui.js";

// UI komponenta: tablica fraza s gumbovima Uredi i Obriši (SCRUM-19)
export class TablicaFraza {
    constructor(tablica, prazno, { naUredi, naObrisi }) {
        this.tablica = tablica;
        this.prazno = prazno;
        this.naUredi = naUredi;
        this.naObrisi = naObrisi;
    }

    ispuni(fraze) {
        this.tablica.replaceChildren();
        this.prazno.hidden = fraze.length > 0;

        for (const f of fraze) {
            const red = this.tablica.insertRow();
            for (const vrijednost of [f.tekst, f.znacenje, f.jezik, f.situacija ?? ""])
                red.insertCell().textContent = vrijednost;   // textContent – zaštita od ubacivanja HTML-a

            red.insertCell().append(
                Ui.gumb("Uredi", () => this.naUredi(f), "sporedni"),
                " ",
                Ui.gumb("Obriši", () => this.naObrisi(f), "opasno"));
        }
    }
}

// Stranica s frazama (fraze.html): dodavanje, uređivanje, brisanje, filtriranje i sortiranje
export class FrazeStranica {
    // potvrdi je funkcija koja vraća true/false (u pregledniku confirm), zamjenjiva u testovima
    constructor(api, dom, potvrdi = (tekst) => globalThis.confirm(tekst)) {
        this.api = api;
        this.dom = dom;
        this.potvrdi = potvrdi;
        this.uredujeSe = null;   // ID fraze koja se uređuje, null = dodavanje nove
        this.odgoda = null;
        this.tablica = new TablicaFraza(dom.tablica, dom.prazno, {
            naUredi: (f) => this.zapocniUredivanje(f),
            naObrisi: (f) => this.obrisi(f)
        });
    }

    povezi() {
        const d = this.dom;
        d.forma.addEventListener("submit", (e) => {
            e.preventDefault();
            this.posalji();
        });
        d.odustani.addEventListener("click", () => this.zavrsiUredivanje());
        d.filterJezik.addEventListener("change", () => this.ucitajFraze());
        d.sortiranje.addEventListener("change", () => this.ucitajFraze());

        // Pretraga kreće kad korisnik prestane tipkati
        d.pretraga.addEventListener("input", () => {
            clearTimeout(this.odgoda);
            this.odgoda = setTimeout(() => this.ucitajFraze(), 300);
        });
        return this;
    }

    async pokreni() {
        await this.ucitajJezike();
        await this.ucitajFraze();
    }

    async ucitajJezike() {
        const { ok, podaci } = await this.api.zahtjev("/api/jezici");
        if (!ok) return;
        for (const j of podaci) {
            this.dom.jezik.add(new Option(j.naziv, j.id));
            this.dom.filterJezik.add(new Option(j.naziv, j.id));
        }
    }

    async ucitajFraze() {
        const d = this.dom;
        const upit = new URLSearchParams();
        if (d.filterJezik.value) upit.set("jezikId", d.filterJezik.value);
        if (d.pretraga.value.trim()) upit.set("pretraga", d.pretraga.value.trim());
        if (d.sortiranje.value) upit.set("sortiranje", d.sortiranje.value);

        const { ok, podaci } = await this.api.zahtjev(`/api/fraze?${upit}`);
        if (!ok) return;
        this.tablica.ispuni(podaci);
    }

    // SCRUM-51: forma za unos služi i za uređivanje
    zapocniUredivanje(f) {
        const d = this.dom;
        this.uredujeSe = f.id;
        d.jezik.value = f.jezikId;
        d.tekst.value = f.tekst;
        d.znacenje.value = f.znacenje;
        d.situacija.value = f.situacija ?? "";
        d.spremi.textContent = "Spremi izmjene";
        d.odustani.hidden = false;
        d.poruka.textContent = "";
        d.tekst.focus();
    }

    zavrsiUredivanje() {
        const d = this.dom;
        this.uredujeSe = null;
        d.tekst.value = d.znacenje.value = d.situacija.value = "";
        d.spremi.textContent = "Dodaj frazu";
        d.odustani.hidden = true;
    }

    // SCRUM-52: brisanje uz potvrdu
    async obrisi(f) {
        if (!this.potvrdi(`Obrisati frazu "${f.tekst}"?`)) return;

        const { status } = await this.api.zahtjev(`/api/fraze/${f.id}`, { metoda: "DELETE" });
        if (status === 401) return;
        if (this.uredujeSe === f.id) this.zavrsiUredivanje();
        await this.ucitajFraze();
    }

    // Vraća "uspjeh", "neuspjeh" ili "nijePrijavljen"
    async posalji() {
        const d = this.dom;
        d.poruka.textContent = "";

        const uredjivanje = this.uredujeSe !== null;
        const { ok, status, podaci } = await this.api.zahtjev(
            uredjivanje ? `/api/fraze/${this.uredujeSe}` : "/api/fraze",
            {
                metoda: uredjivanje ? "PUT" : "POST",
                tijelo: {
                    jezikID: Number(d.jezik.value),
                    tekst: d.tekst.value,
                    znacenje: d.znacenje.value,
                    situacija: d.situacija.value
                }
            });
        if (status === 401) return "nijePrijavljen";

        if (!ok) {
            d.poruka.textContent = podaci.poruka ?? "Spremanje nije uspjelo.";
            return "neuspjeh";
        }

        // Jezik ostaje odabran radi bržeg unosa više fraza
        this.zavrsiUredivanje();
        d.tekst.focus();
        await this.ucitajFraze();
        return "uspjeh";
    }
}
