// Jedino mjesto koje zna za HTTP. Stranice ne zovu fetch izravno, nego preko ove klase,
// pa se u testovima može zamijeniti lažnim (mock) ili pravim (integracijski test) fetchom.
export class ApiKlijent {
    // fetchFn i preusmjeri su zamjenjivi: u pregledniku su pravi fetch i promjena adrese
    constructor(fetchFn = (url, opcije) => fetch(url, opcije), preusmjeri = (adresa) => { location.href = adresa; }) {
        this.fetchFn = fetchFn;
        this.preusmjeri = preusmjeri;
    }

    // Vraća { ok, status, podaci }. Ako korisnik nije prijavljen (401), šalje ga na prijavu.
    // Prijava sama treba 401 za pogrešnu lozinku, pa tada preusmjeriNa401 mora biti false.
    async zahtjev(url, { metoda = "GET", tijelo, preusmjeriNa401 = true } = {}) {
        const opcije = { method: metoda };
        if (tijelo !== undefined) {
            opcije.headers = { "Content-Type": "application/json" };
            opcije.body = JSON.stringify(tijelo);
        }

        const odgovor = await this.fetchFn(url, opcije);
        if (odgovor.status === 401 && preusmjeriNa401) {
            this.preusmjeri("index.html");
            return { ok: false, status: 401, podaci: {} };
        }

        // Odgovor bez tijela (npr. 204) pretvara se u prazan objekt
        const podaci = await odgovor.json().catch(() => ({}));
        return { ok: odgovor.ok, status: odgovor.status, podaci };
    }
}
