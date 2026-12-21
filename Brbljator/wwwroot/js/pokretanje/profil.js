// Pokretanje ekrana profila (profil.html)
import { ApiKlijent } from "../api.js";
import { ProfilStranica } from "../profil.js";

new ProfilStranica(new ApiKlijent(), {
    forma: document.getElementById("forma"),
    ime: document.getElementById("ime"),
    email: document.getElementById("email"),
    trenutna: document.getElementById("trenutna"),
    nova: document.getElementById("nova"),
    ponovljena: document.getElementById("ponovljena"),
    poruka: document.getElementById("poruka")
}).povezi().pokreni();
