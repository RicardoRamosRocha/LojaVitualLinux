import type { CSSProperties } from "react";

type ProductImageStageStyle = CSSProperties & {
  "--product-image-url": string;
};

export function getProductImageStageStyle(imageUrl: string | null | undefined): ProductImageStageStyle | undefined {
  if (!imageUrl) return undefined;

  return {
    "--product-image-url": "url(" + JSON.stringify(imageUrl) + ")",
  };
}
