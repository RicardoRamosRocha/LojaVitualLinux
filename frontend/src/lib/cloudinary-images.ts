const CLOUDINARY_HOST = "res.cloudinary.com";
const CLOUDINARY_UPLOAD_MARKER = "/image/upload/";

export type CloudinaryImageVariant = "card" | "product" | "thumbnail" | "zoom";

type VariantSize = {
  width: number;
  height?: number;
};

const variantSizes: Record<CloudinaryImageVariant, VariantSize> = {
  card: { width: 600, height: 750 },
  product: { width: 900, height: 900 },
  thumbnail: { width: 120, height: 120 },
  zoom: { width: 1400 },
};

const transformTokenPattern = /^(?:w|h|c|f|q|b|ar|g|fl|e|r|d|t|so|du|z|x|y)_/i;

function getCloudinaryImageParts(value: string) {
  try {
    const url = new URL(value);
    if (
      url.protocol !== "https:" ||
      url.hostname !== CLOUDINARY_HOST ||
      url.username ||
      url.password ||
      url.port ||
      !url.pathname.includes(CLOUDINARY_UPLOAD_MARKER)
    ) {
      return null;
    }

    const markerIndex = url.pathname.indexOf(CLOUDINARY_UPLOAD_MARKER);
    const suffix = url.pathname.slice(markerIndex + CLOUDINARY_UPLOAD_MARKER.length);
    const firstSegment = suffix.split("/")[0] ?? "";

    // Do not stack transformations on a URL that already has a Cloudinary
    // transformation segment. The original URL remains the safe fallback.
    if (firstSegment.includes(",") || transformTokenPattern.test(firstSegment)) {
      return null;
    }

    return { url, markerIndex, suffix };
  } catch {
    return null;
  }
}

function getTransformation(variant: CloudinaryImageVariant, width?: number) {
  const size = variantSizes[variant];
  const resolvedWidth = width ?? size.width;

  if (variant === "zoom" || variant === "product") {
    return `f_auto,q_auto,c_limit,w_${resolvedWidth}`;
  }

  if (variant === "card") {
    return `f_auto,q_auto,c_limit,w_${resolvedWidth}`;
  }

  const resolvedHeight = resolvedWidth;
  return `f_auto,q_auto,c_pad,w_${resolvedWidth},h_${resolvedHeight},b_rgb:fbf8f3`;
}

export function getCloudinaryImageUrl(value: string, variant: CloudinaryImageVariant, width?: number) {
  const parts = getCloudinaryImageParts(value);
  if (!parts) return value;

  const { url, markerIndex, suffix } = parts;
  const prefix = url.pathname.slice(0, markerIndex + CLOUDINARY_UPLOAD_MARKER.length);
  url.pathname = `${prefix}${getTransformation(variant, width)}/${suffix}`;
  return url.toString();
}

export function getCloudinaryImageSrcSet(value: string, variant: CloudinaryImageVariant, widths: number[]) {
  if (!getCloudinaryImageParts(value)) return undefined;

  return widths
    .map((width) => `${getCloudinaryImageUrl(value, variant, width)} ${width}w`)
    .join(", ");
}
