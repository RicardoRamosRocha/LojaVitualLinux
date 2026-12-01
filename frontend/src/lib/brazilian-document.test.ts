import assert from "node:assert/strict";
import test from "node:test";
import { isValidBrazilianDocument, maskBrazilianDocument, normalizeBrazilianDocument } from "./brazilian-document.ts";

test("normalizes and masks CPF while preserving leading zeroes", () => {
  assert.equal(normalizeBrazilianDocument("045.349.146-44"), "04534914644");
  assert.equal(maskBrazilianDocument("04534914644"), "045.349.146-44");
  assert.equal(isValidBrazilianDocument("04534914644"), true);
});

test("accepts valid CNPJ and rejects invalid documents", () => {
  assert.equal(isValidBrazilianDocument("11.222.333/0001-81"), true);
  assert.equal(isValidBrazilianDocument("11111111111"), false);
});
