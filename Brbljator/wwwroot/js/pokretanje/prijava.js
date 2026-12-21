// Pokretanje ekrana za prijavu (index.html)
import { ApiKlijent } from "../api.js";
import { PrijavaStranica } from "../prijava.js";

new PrijavaStranica(new ApiKlijent(), {
    forma: document.getElementById("forma"),
    ime: document.getElementById("ime"),
    lozinka: document.getElementById("lozinka"),
    poruka: document.getElementById("poruka")
}).povezi();
