// Stranica za prijavu (index.html). Admin ide na admin.html, ostali na pocetna.html.
export class PrijavaStranica {
    constructor(api, { forma, ime, lozinka, poruka }) {
        this.api = api;
        this.forma = forma;
        this.ime = ime;
        this.lozinka = lozinka;
        this.poruka = poruka;
    }

    povezi() {
        this.forma.addEventListener("submit", (e) => {
            e.preventDefault();
            this.posalji();
        });
        return this;
    }

    // Vraća "uspjeh" ili "neuspjeh" (zbog testova i čitljivosti toka)
    async posalji() {
        this.poruka.textContent = "";

        const { ok, podaci } = await this.api.zahtjev("/api/auth/login", {
            metoda: "POST",
            tijelo: { korisnickoIme: this.ime.value, lozinka: this.lozinka.value },
            preusmjeriNa401: false   // 401 ovdje znači pogrešnu lozinku, a ne „nisi prijavljen"
        });

        if (!ok) {
            this.poruka.textContent = podaci.poruka ?? "Prijava nije uspjela.";
            this.lozinka.value = "";
            this.lozinka.focus();
            return "neuspjeh";
        }

        this.api.preusmjeri(podaci.isAdmin ? "admin.html" : "pocetna.html");
        return "uspjeh";
    }
}
