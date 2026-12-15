// Početna stranica (pocetna.html): prikazuje ime prijavljenog korisnika i nudi odjavu.
export class PocetnaStranica {
    constructor(api, { korisnik, odjava }) {
        this.api = api;
        this.korisnik = korisnik;
        this.odjava = odjava;
    }

    povezi() {
        this.odjava.addEventListener("click", () => this.odjavi());
        return this;
    }

    async pokreni() {
        const { ok, podaci } = await this.api.zahtjev("/api/auth/ja");
        if (!ok) {
            this.api.preusmjeri("index.html");   // nije prijavljen
            return;
        }
        this.korisnik.textContent = podaci.korisnickoIme;
    }

    async odjavi() {
        await this.api.zahtjev("/api/auth/logout", { metoda: "POST" });
        this.api.preusmjeri("index.html");
    }
}
