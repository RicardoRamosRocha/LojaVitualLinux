"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import { addCartItem, fetchCart } from "@/lib/cart-client";

export function AddToCartButton({ productId, isAvailable }: { productId: number; isAvailable: boolean }) {
  const router = useRouter();
  const [csrfToken, setCsrfToken] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function handleAdd() {
    setPending(true);
    setError(null);

    try {
      const result = await fetchCart();
      const token = result.csrfToken ?? csrfToken;
      setCsrfToken(token);

      if (!token) throw new Error("Não foi possível proteger esta operação.");
      await addCartItem(productId, 1, token);
      router.push("/carrinho");
    } catch (caughtError) {
      setError(caughtError instanceof Error ? caughtError.message : "Não foi possível adicionar o produto.");
    } finally {
      setPending(false);
    }
  }

  if (!isAvailable) {
    return (
      <>
        <button className="cart-button" type="button" disabled>Adicionar ao carrinho</button>
        <p className="cart-note">Produto esgotado no momento.</p>
      </>
    );
  }

  return (
    <>
      <button className="cart-button cart-button--available" type="button" onClick={handleAdd} disabled={pending}>
        {pending ? "Adicionando..." : "Comprar agora"}
      </button>
      {error && <p className="cart-error" role="alert">{error}</p>}
    </>
  );
}
