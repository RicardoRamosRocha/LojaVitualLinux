export function normalizeBrazilianDocument(value: string) {
  return value.replace(/\D/g, "").slice(0, 14);
}

export function maskBrazilianDocument(value: string) {
  const digits = normalizeBrazilianDocument(value);
  if (digits.length <= 11) {
    return digits
      .replace(/(\d{3})(\d)/, "$1.$2")
      .replace(/(\d{3})(\d)/, "$1.$2")
      .replace(/(\d{3})(\d{1,2})$/, "$1-$2");
  }

  return digits
    .replace(/(\d{2})(\d)/, "$1.$2")
    .replace(/(\d{3})(\d)/, "$1.$2")
    .replace(/(\d{3})(\d)/, "$1/$2")
    .replace(/(\d{4})(\d{1,2})$/, "$1-$2");
}

function checkDigit(value: string, startWeight: number) {
  let weight = startWeight;
  let sum = 0;
  for (let index = 0; index < value.length; index += 1) {
    sum += Number(value[index]) * weight;
    weight -= 1;
    if (weight < 2) weight = 9;
  }
  const remainder = sum % 11;
  return remainder < 2 ? 0 : 11 - remainder;
}

export function isValidBrazilianDocument(value: string) {
  const digits = normalizeBrazilianDocument(value);
  if (![11, 14].includes(digits.length) || new Set(digits).size === 1) return false;
  if (digits.length === 11) {
    return Number(digits[9]) === checkDigit(digits.slice(0, 9), 10) &&
      Number(digits[10]) === checkDigit(digits.slice(0, 10), 11);
  }
  return Number(digits[12]) === checkDigit(digits.slice(0, 12), 5) &&
    Number(digits[13]) === checkDigit(digits.slice(0, 13), 6);
}
