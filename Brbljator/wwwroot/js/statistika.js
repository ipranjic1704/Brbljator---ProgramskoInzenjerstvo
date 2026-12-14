// Oblikovanje brojeva i tekstova za statistiku. Čista logika, bez DOM-a.
export class FormatStatistike {
    static postotak(tocnih, pitanja) {
        return pitanja ? `${Math.round(100 * tocnih / pitanja)} %` : "–";
    }

    static zbroj(redci, polje) {
        return redci.reduce((s, r) => s + r[polje], 0);
    }

    static dana(n) {
        return n === 1 ? "dan" : "dana";
    }

    // Tekst o nizu učenja; prazan ako korisnik nikad nije učio
    static opisNiza(niz) {
        if (niz.trenutni > 0)
            return `Učite ${niz.trenutni} ${FormatStatistike.dana(niz.trenutni)} zaredom ` +
                `(najdulji niz: ${niz.najdulji} ${FormatStatistike.dana(niz.najdulji)}).`;
        if (niz.najdulji > 0)
            return `Niz učenja je prekinut. Najdulji niz: ${niz.najdulji} ${FormatStatistike.dana(niz.najdulji)}.`;
        return "";
    }

    // SQLite ne čuva oznaku UTC, pa se "Z" dodaje ovdje
    static datum(zadnjiKviz) {
        const d = new Date(zadnjiKviz.endsWith("Z") ? zadnjiKviz : zadnjiKviz + "Z");
        return d.toLocaleDateString("hr-HR");
    }
}

// Stranica statistike (statistika.html) (SCRUM-27, SCRUM-28)
export class StatistikaStranica {
    constructor(api, { niz, poruka, ukupno, tablica, tijelo }) {
        this.api = api;
        this.niz = niz;
        this.poruka = poruka;
        this.ukupno = ukupno;
        this.tablica = tablica;
        this.tijelo = tijelo;
    }

    async pokreni() {
        await this.ucitajNiz();
        await this.ucitajStatistiku();
    }

    async ucitajNiz() {
        const { ok, podaci } = await this.api.zahtjev("/api/statistika/niz");
        if (!ok) return;
        this.niz.textContent = FormatStatistike.opisNiza(podaci);
    }

    async ucitajStatistiku() {
        const { ok, status, podaci: redci } = await this.api.zahtjev("/api/statistika");
        if (status === 401) return;
        if (!ok) {
            this.poruka.textContent = "Statistiku nije moguće učitati.";
            return;
        }

        if (redci.length === 0) {
            this.ukupno.textContent = "Još niste završili nijedan kviz.";
            return;
        }

        const tocnih = FormatStatistike.zbroj(redci, "brojTocnih");
        const pitanja = FormatStatistike.zbroj(redci, "brojPitanja");
        this.ukupno.textContent = `Ukupno kvizova: ${FormatStatistike.zbroj(redci, "brojKvizova")}, ` +
            `točnih odgovora: ${tocnih} / ${pitanja} (${FormatStatistike.postotak(tocnih, pitanja)})`;

        for (const r of redci) {
            const redak = this.tijelo.insertRow();
            for (const vrijednost of [
                r.jezik,
                r.brojKvizova,
                `${r.brojTocnih} / ${r.brojPitanja}`,
                FormatStatistike.postotak(r.brojTocnih, r.brojPitanja),
                FormatStatistike.datum(r.zadnjiKviz)
            ])
                redak.insertCell().textContent = vrijednost;
        }
        this.tablica.hidden = false;
    }
}
