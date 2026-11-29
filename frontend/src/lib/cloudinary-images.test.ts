import assert from "node:assert/strict";
import test from "node:test";
// @ts-expect-error Node's native TypeScript runner requires the explicit extension.
import { getCloudinaryImageSrcSet, getCloudinaryImageUrl } from "./cloudinary-images.ts";

const original = "https://res.cloudinary.com/vnrcuol7/image/upload/v1794092093/angel-acessorios/products/heart.jpg";

test("gera variante proporcional segura para produto", () => {
  const transformed = getCloudinaryImageUrl(original, "product");
  assert.match(transformed, /\/image\/upload\/f_auto,q_auto,c_limit,w_900\//);
  assert.match(transformed, /heart\.jpg$/);
});

test("gera srcset responsivo para cards", () => {
  const srcSet = getCloudinaryImageSrcSet(original, "card", [300, 600]);
  assert.match(srcSet ?? "", /f_auto,q_auto,c_limit,w_300/);
  assert.match(srcSet ?? "", /f_auto,q_auto,c_limit,w_600/);
  assert.doesNotMatch(srcSet ?? "", /c_pad/);
  assert.match(srcSet ?? "", /300w/);
  assert.match(srcSet ?? "", /600w/);
});

test("preserva provedores externos e URLs já transformadas", () => {
  const external = "https://images.example.com/products/heart.jpg";
  const alreadyTransformed = "https://res.cloudinary.com/vnrcuol7/image/upload/f_auto,q_auto,w_600/v1/angel-acessorios/products/heart.jpg";

  assert.equal(getCloudinaryImageUrl(external, "card"), external);
  assert.equal(getCloudinaryImageSrcSet(external, "card", [300, 600]), undefined);
  assert.equal(getCloudinaryImageUrl(alreadyTransformed, "card"), alreadyTransformed);
});
