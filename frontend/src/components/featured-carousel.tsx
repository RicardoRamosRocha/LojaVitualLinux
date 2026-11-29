"use client";

import { ChevronLeft, ChevronRight } from "lucide-react";
import { useRef } from "react";
import type { Product } from "@/lib/types";
import { ProductCard } from "@/components/product-card";

export function FeaturedCarousel({ products, ariaLabel = "Produtos em destaque", variant = "default" }: { products: Product[]; ariaLabel?: string; variant?: "default" | "collection" }) {
  const trackRef = useRef<HTMLDivElement>(null);
  const carouselClassName = `featured-carousel${variant === "collection" ? " featured-carousel--collection" : ""}`;

  function scroll(direction: -1 | 1) {
    trackRef.current?.scrollBy({
      behavior: "smooth",
      left: direction * Math.max(trackRef.current.clientWidth * 0.78, 250),
    });
  }

  return (
    <div className="featured-carousel-shell">
      <button className="featured-carousel__arrow featured-carousel__arrow--previous" type="button" onClick={() => scroll(-1)} aria-label="Produtos anteriores">
        <ChevronLeft aria-hidden="true" size={20} strokeWidth={1.5} />
      </button>
      <div className={carouselClassName} ref={trackRef} role="region" aria-label={ariaLabel}>
        {products.map((product) => (
          <div className="featured-carousel__item" key={product.id}>
            <ProductCard product={product} />
          </div>
        ))}
      </div>
      <button className="featured-carousel__arrow featured-carousel__arrow--next" type="button" onClick={() => scroll(1)} aria-label="Próximos produtos">
        <ChevronRight aria-hidden="true" size={20} strokeWidth={1.5} />
      </button>
    </div>
  );
}
