// @vitest-environment jsdom
// UNIT TESTOVI: FormatStatistike, StatistikaStranica, TablicaKorisnika, AdminStranica.
import { describe, it, expect, vi, beforeEach } from "vitest";
import { FormatStatistike, StatistikaStranica } from "../../../Brbljator/wwwroot/js/statistika.js";
import { TablicaKorisnika, AdminStranica } from "../../../Brbljator/wwwroot/js/admin.js";
import { dom } from "../pomocnici/lazni.js";

function lazniApi(...odgovori) {
    const zahtjev = vi.fn();
    for (const o of odgovori) zahtjev.mockResolvedValueOnce(o);
    return { zahtjev, preusmjeri: vi.fn() };
}
const ok = (podaci) => ({ ok: true, status: 200, podaci });
const greska = (status, podaci = {}) => ({ ok: false, status, podaci });

