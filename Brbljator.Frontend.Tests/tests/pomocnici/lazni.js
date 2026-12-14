import { vi } from "vitest";

// Imitira objekt odgovora iz fetch-a (samo ono što ApiKlijent koristi)
export function odgovor(status, tijelo) {
    return {
        ok: status >= 200 && status < 300,
        status,
        json: async () => {
            if (tijelo === undefined) throw new SyntaxError("Nema JSON tijela");
            return tijelo;
        }
    };
}

// Lažni fetch koji vraća odgovore redom kojim su zadani
export function redom(...odgovori) {
    const fetch = vi.fn();
    for (const o of odgovori) fetch.mockResolvedValueOnce(o);
    return fetch;
}

// Postavlja HTML u dokument i vraća pomoćnik za dohvat elemenata po id-u
export function dom(html) {
    document.body.innerHTML = html;
    return (id) => {
        const e = document.getElementById(id);
        if (!e) throw new Error(`Nedostaje element #${id}`);
        return e;
    };
}
