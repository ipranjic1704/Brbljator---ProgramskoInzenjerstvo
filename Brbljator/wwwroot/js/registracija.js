// Ekran za registraciju (registracija.html). Lozinke se uspoređuju u pregledniku;
// ostala pravila (duljina, oblik e-maila, zauzetost) provjerava poslužitelj.
export class RegistracijaStranica {
    constructor(api, { forma, ime, email, lozinka, ponovljena, poruka }) {
        this.api = api;
        this.forma = forma;
        this.ime = ime;
        this.email = email;
        this.lozinka = lozinka;
        this.ponovljena = ponovljena;
        this.poruka = poruka;
    }

    povezi() {
        this.forma.addEventListener("submit", (e) => {
            e.preventDefault();
            this.posalji();
        });
        return this;
    }

    // Vraća poruku greške ili null ako su lozinke iste
    provjeriPodudaranje() {
        return this.lozinka.value !== this.ponovljena.value ? "Lozinke se ne podudaraju." : null;
    }

    // Vraća "uspjeh", "lokalnaGreska" ili "neuspjeh"
    async posalji() {
        this.poruka.textContent = "";

        const lokalna = this.provjeriPodudaranje();
        if (lokalna) {
            this.poruka.textContent = lokalna;
            this.ponovljena.focus();
            return "lokalnaGreska";
        }

        const { ok, podaci } = await this.api.zahtjev("/api/auth/registracija", {
            metoda: "POST",
            tijelo: { korisnickoIme: this.ime.value, email: this.email.value, lozinka: this.lozinka.value },
            preusmjeriNa401: false
        });

        if (!ok) {
            this.poruka.textContent = podaci.poruka ?? "Registracija nije uspjela.";
            return "neuspjeh";
        }

        // Novi korisnik je odmah prijavljen
        this.api.preusmjeri("pocetna.html");
        return "uspjeh";
    }
}
