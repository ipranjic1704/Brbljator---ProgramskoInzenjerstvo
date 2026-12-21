// Pokretanje početnog ekrana (pocetna.html)
import { ApiKlijent } from "../api.js";
import { PocetnaStranica } from "../pocetna.js";

new PocetnaStranica(new ApiKlijent(), {
    korisnik: document.getElementById("korisnik"),
    odjava: document.getElementById("odjava")
}).povezi().pokreni();
