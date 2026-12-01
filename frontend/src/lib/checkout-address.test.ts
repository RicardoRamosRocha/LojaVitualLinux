import assert from "node:assert/strict";
import test from "node:test";
import { formatOrderAddress, maxProviderAddressLength } from "./checkout-address.ts";

test("keeps the street field separate from number and neighborhood", () => {
  const address = formatOrderAddress(" Rua Marieta Alexandrina de Macedo ");

  assert.equal(address, "Rua Marieta Alexandrina de Macedo");
  assert.ok(address.length <= maxProviderAddressLength);
  assert.equal(address.includes("260"), false);
  assert.equal(address.includes("Minascaixa"), false);
});
