export const maxProviderAddressLength = 64;

/** Keeps the street field separate from the structured address fields. */
export function formatOrderAddress(street: string) {
  return street.trim();
}
