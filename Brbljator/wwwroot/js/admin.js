import { Ui } from "./ui.js";

// UI komponenta: tablica korisnika s gumbom za blokadu (SCRUM-44, SCRUM-16)
export class TablicaKorisnika {
    // naPromjenuBlokade(id, novaVrijednost) poziva se kad se klikne gumb
    constructor(tablica, naPromjenuBlokade) {
        this.tablica = tablica;
        this.naPromjenuBlokade = naPromjenuBlokade;
    }

    ispuni(korisnici) {
        this.tablica.replaceChildren();

        for (const k of korisnici) {
            const red = this.tablica.insertRow();
            this.celija(red, k.id);
            this.celija(red, k.korisnickoIme);
            this.celija(red, k.email);
            this.celija(red, k.isAdmin ? "administrator" : "korisnik");
            this.celija(red, k.blokiran ? "blokiran" : "aktivan");

            const gumb = Ui.gumb(k.blokiran ? "Odblokiraj" : "Blokiraj",
                () => this.naPromjenuBlokade(k.id, !k.blokiran),
                k.blokiran ? undefined : "opasno");
            red.insertCell().appendChild(gumb);
        }
    }

    // textContent, ne innerHTML – zaštita od ubacivanja HTML-a
    celija(red, tekst) {
        const td = red.insertCell();
        td.textContent = tekst;
        return td;
    }
}

// Stranica za administraciju (admin.html)
export class AdminStranica {
    constructor(api, { tablica, poruka, odjava }) {
        this.api = api;
        this.poruka = poruka;
        this.odjava = odjava;
        this.tablica = new TablicaKorisnika(tablica, (id, blokiran) => this.promijeniBlokadu(id, blokiran));
    }

    povezi() {
        this.odjava.addEventListener("click", () => this.odjavi());
        return this;
    }

    async ucitaj() {
        const { ok, status, podaci } = await this.api.zahtjev("/api/admin/korisnici");
        if (status === 401) return;                                  // nije prijavljen (ApiKlijent)
        if (status === 403) {                                        // nije admin (SCRUM-45)
            this.api.preusmjeri("pocetna.html");
            return;
        }
        if (ok) this.tablica.ispuni(podaci);
    }

    // SCRUM-16: blokiranje / odblokiranje
    async promijeniBlokadu(id, blokiran) {
        this.poruka.textContent = "";
        const { ok, status, podaci } = await this.api.zahtjev(`/api/admin/korisnici/${id}/blokiran`, {
            metoda: "PUT",
            tijelo: blokiran
        });
        if (!ok && status !== 401)
            this.poruka.textContent = podaci.poruka ?? "Promjena nije uspjela.";
        await this.ucitaj();
    }

    async odjavi() {
        await this.api.zahtjev("/api/auth/logout", { metoda: "POST" });
        this.api.preusmjeri("index.html");
    }
}
