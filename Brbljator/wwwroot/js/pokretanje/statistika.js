// Pokretanje ekrana sa statistikom (statistika.html)
import { ApiKlijent } from "../api.js";
import { StatistikaStranica } from "../statistika.js";

new StatistikaStranica(new ApiKlijent(), {
    niz: document.getElementById("niz"),
    poruka: document.getElementById("poruka"),
    ukupno: document.getElementById("ukupno"),
    tablica: document.getElementById("tablica"),
    tijelo: document.querySelector("#tablica tbody")
}).pokreni();
