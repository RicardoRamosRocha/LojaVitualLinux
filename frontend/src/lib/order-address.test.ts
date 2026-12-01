import assert from "node:assert/strict";
import test from "node:test";
import { formatOrderAddressLines } from "./order-address.ts";

test("formats structured delivery address without losing fields", () => {
  assert.deepEqual(formatOrderAddressLines({
    address: "Rua Marieta Alexandrina de Macedo",
    addressNumber: "260",
    addressComplement: "Apto 2",
    neighborhood: "Minascaixa",
    city: "Belo Horizonte",
    state: "MG",
    zipCode: "31615-150",
  }), [
    "Rua Marieta Alexandrina de Macedo, 260",
    "Complemento: Apto 2",
    "Minascaixa — Belo Horizonte — MG",
    "CEP: 31615-150",
  ]);
});
