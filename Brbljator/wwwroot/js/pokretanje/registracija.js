// Pokretanje ekrana za registraciju (registracija.html)
import { ApiKlijent } from "../api.js";
import { RegistracijaStranica } from "../registracija.js";

new RegistracijaStranica(new ApiKlijent(), {
    forma: document.getElementById("forma"),
    ime: document.getElementById("ime"),
    email: document.getElementById("email"),
    lozinka: document.getElementById("lozinka"),
    ponovljena: document.getElementById("ponovljena"),
    poruka: document.getElementById("poruka")
}).povezi();
