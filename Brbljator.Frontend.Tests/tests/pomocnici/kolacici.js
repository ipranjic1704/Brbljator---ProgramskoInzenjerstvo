// Stvarni fetch koji čuva kolačiće, kao što to radi preglednik. ApiKlijent ga dobiva umjesto
// zadanog fetch-a, pa prijava u jednom testu vrijedi za sve sljedeće zahtjeve istog klijenta.
export function fetchSKolacicima(adresa) {
    const kolacici = new Map();

    return async (putanja, opcije = {}) => {
        const zaglavlja = new Headers(opcije.headers ?? {});
        if (kolacici.size > 0)
            zaglavlja.set("Cookie", [...kolacici].map(([ime, vrijednost]) => `${ime}=${vrijednost}`).join("; "));

        const odgovor = await fetch(new URL(putanja, adresa), { ...opcije, headers: zaglavlja, redirect: "manual" });

        for (const postavljen of odgovor.headers.getSetCookie()) {
            const [par] = postavljen.split(";");
            const znak = par.indexOf("=");
            const ime = par.slice(0, znak);
            const vrijednost = par.slice(znak + 1);
            // Brisanje kolačića (odjava) dolazi s praznom vrijednošću
            if (vrijednost === "") kolacici.delete(ime);
            else kolacici.set(ime, vrijednost);
        }
        return odgovor;
    };
}
