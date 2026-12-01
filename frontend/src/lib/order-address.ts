export type StructuredOrderAddress = {
  address?: string;
  addressNumber?: string;
  addressComplement?: string;
  neighborhood?: string;
  city?: string;
  state?: string;
  zipCode?: string;
};

export function formatOrderAddressLines(order: StructuredOrderAddress) {
  const street = [order.address, order.addressNumber].filter(Boolean).join(", ");
  const locality = [order.neighborhood, order.city, order.state].filter(Boolean).join(" — ");
  return [street, order.addressComplement ? `Complemento: ${order.addressComplement}` : "", locality, order.zipCode ? `CEP: ${order.zipCode}` : ""].filter(Boolean);
}
