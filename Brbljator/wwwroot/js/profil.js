// Stranica profila (profil.html): čitanje i promjena imena, e-maila i lozinke (SCRUM-15).
export class ProfilStranica {
    constructor(api, { forma, ime, email, trenutna, nova, ponovljena, poruka }) {
        this.api = api;
        this.forma = forma;
        this.ime = ime;
        this.email = email;
        this.trenutna = trenutna;
        this.nova = nova;
        this.ponovljena = ponovljena;
        this.poruka = poruka;
    }

    povezi() {
        this.forma.addEventListener("submit", (e) => {
            e.preventDefault();
            this.spremi();
        });
        return this;
    }

    prikazi(tekst, uspjeh) {
        this.poruka.textContent = tekst;
        this.poruka.className = uspjeh ? "tocno" : "greska";
    }

    async pokreni() {
        const { ok, status, podaci } = await this.api.zahtjev("/api/profil");
        if (status === 401) return;   // ApiKlijent je već preusmjerio na prijavu
        if (!ok) {
            this.prikazi("Profil nije moguće učitati.", false);
            return;
        }
        this.ime.value = podaci.korisnickoIme;
        this.email.value = podaci.email;
    }

    async spremi() {
        this.prikazi("", false);

        if (this.nova.value !== this.ponovljena.value) {
            this.prikazi("Nove lozinke se ne podudaraju.", false);
            this.ponovljena.focus();
            return "lokalnaGreska";
        }

        // SCRUM-43: izmjene se šalju u jednom zahtjevu
        const { ok, status, podaci } = await this.api.zahtjev("/api/profil", {
            metoda: "PUT",
            tijelo: {
                korisnickoIme: this.ime.value,
                email: this.email.value,
                trenutnaLozinka: this.trenutna.value,
                novaLozinka: this.nova.value
            }
        });
        if (status === 401) return "nijePrijavljen";

        if (!ok) {
            this.prikazi(podaci.poruka ?? "Spremanje nije uspjelo.", false);
            return "neuspjeh";
        }

        this.trenutna.value = this.nova.value = this.ponovljena.value = "";
        this.prikazi("Promjene su spremljene.", true);
        return "uspjeh";
    }
}
