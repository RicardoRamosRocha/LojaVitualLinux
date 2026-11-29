"use client";

import { ChevronRight, ClipboardList, CreditCard, Gem, Home, Menu, ShoppingBag, X } from "lucide-react";
import Link from "next/link";
import { useEffect, useState } from "react";
import { fetchCart } from "@/lib/cart-client";
import { getCartQuantity } from "@/lib/cart-summary";

const cartUpdatedEvent = "angel:cart-updated";
const menuItems = [
  { href: "/", label: "Início", icon: Home },
  { href: "/colecao", label: "Coleção", icon: Gem },
  { href: "/carrinho", label: "Minha sacola", icon: ShoppingBag },
  { href: "/pedidos", label: "Meus pedidos", icon: ClipboardList },
  { href: "/checkout", label: "Finalizar compra", icon: CreditCard },
] as const;

export function HomeHeader({ currentPath = "" }: { currentPath?: string }) {
  const [menuOpen, setMenuOpen] = useState(false);
  const [cartQuantity, setCartQuantity] = useState(0);

  useEffect(() => {
    const refreshCartQuantity = () => {
      fetchCart()
        .then(({ cart }) => setCartQuantity(getCartQuantity(cart)))
        .catch(() => undefined);
    };

    refreshCartQuantity();
    window.addEventListener(cartUpdatedEvent, refreshCartQuantity);
    return () => window.removeEventListener(cartUpdatedEvent, refreshCartQuantity);
  }, []);

  useEffect(() => {
    if (!menuOpen) return;

    const closeOnEscape = (event: KeyboardEvent) => {
      if (event.key === "Escape") setMenuOpen(false);
    };

    document.body.style.overflow = "hidden";
    window.addEventListener("keydown", closeOnEscape);
    return () => {
      document.body.style.overflow = "";
      window.removeEventListener("keydown", closeOnEscape);
    };
  }, [menuOpen]);

  function closeMenu() {
    setMenuOpen(false);
  }

  return (
    <>
      <div className="campaign-strip">Detalhes escolhidos para acompanhar os seus momentos.</div>
      <header className="home-header">
        <div className="home-header__inner">
          <button
            className="home-header__icon-button"
            type="button"
            onClick={() => setMenuOpen((open) => !open)}
            aria-label={menuOpen ? "Fechar menu" : "Abrir menu"}
            aria-expanded={menuOpen}
            aria-controls="home-menu"
          >
            {menuOpen ? <X aria-hidden="true" size={22} strokeWidth={1.6} /> : <Menu aria-hidden="true" size={22} strokeWidth={1.6} />}
          </button>

          <Link className="home-logo" href="/" aria-label="Angel Acessórios, início" onClick={closeMenu}>
            <span className="home-logo__wordmark">
              <strong>Angel</strong>
              <span className="home-logo__divider" aria-hidden="true" />
              <small>ACESSÓRIOS</small>
            </span>
          </Link>

          <Link className="home-header__bag" href="/carrinho" aria-label={`Sacola com ${cartQuantity} ${cartQuantity === 1 ? "item" : "itens"}`}>
            <ShoppingBag aria-hidden="true" size={22} strokeWidth={1.6} />
            <span className="home-header__bag-count" aria-live="polite">{cartQuantity > 99 ? "99+" : cartQuantity}</span>
          </Link>
        </div>

        {menuOpen && (
          <div className="home-menu-backdrop" onClick={closeMenu}>
            <nav className="home-menu" id="home-menu" aria-label="Menu principal" onClick={(event) => event.stopPropagation()}>
              <p className="home-menu__eyebrow">Angel Acessórios</p>
              {menuItems.map((item) => {
                const Icon = item.icon;
                const isActive = currentPath === item.href || (item.href === "/colecao" && currentPath.startsWith("/produtos/"));

                return (
                  <Link
                    className={`home-menu__link${isActive ? " home-menu__link--active" : ""}`}
                    href={item.href}
                    key={item.href}
                    onClick={closeMenu}
                    aria-current={isActive ? "page" : undefined}
                  >
                    <span className="home-menu__link-content">
                      <Icon aria-hidden="true" size={18} strokeWidth={1.5} />
                      <span>{item.label}</span>
                    </span>
                    <ChevronRight aria-hidden="true" size={16} strokeWidth={1.5} />
                  </Link>
                );
              })}
            </nav>
          </div>
        )}
      </header>
    </>
  );
}
