// Pomoćne funkcije za gradnju DOM-a. Sav tekst ide preko textContent,
// pa se korisnički unos nikad ne tumači kao HTML (zaštita od XSS-a).
export class Ui {
    static element(vrsta, tekst, klasa) {
        const e = document.createElement(vrsta);
        if (tekst) e.textContent = tekst;
        if (klasa) e.className = klasa;
        return e;
    }

    static gumb(tekst, akcija, klasa) {
        const g = Ui.element("button", tekst, klasa);
        g.type = "button";
        g.addEventListener("click", akcija);
        return g;
    }
}
