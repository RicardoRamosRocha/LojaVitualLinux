import { connection } from "next/server";
import { getProducts } from "@/lib/api";
import { groupProductsByCategory } from "@/lib/product-groups";
import type { Product } from "@/lib/types";
import { FeaturedCarousel } from "@/components/featured-carousel";

export function ProductGridFallback() {
  return (
    <div className="product-grid" aria-label="Carregando produtos" aria-busy="true">
      {Array.from({ length: 4 }, (_, index) => <div className="product-skeleton" key={index} />)}
    </div>
  );
}

function ProductCategorySection({ name, products }: { name: string; products: Product[] }) {
  const headingId = `category-${name.toLowerCase().replace(/[^a-z0-9]+/g, "-")}`;

  return (
    <section className="category-section" aria-labelledby={headingId}>
      <div className="category-section__heading">
        <h3 id={headingId}>{name}</h3>
      </div>
      <FeaturedCarousel products={products} ariaLabel={`Produtos de ${name}`} variant="collection" />
    </section>
  );
}

function getFeaturedProducts(products: Product[]) {
  const available = products.filter((product) => product.isAvailable);
  const featured = available.filter((product) => product.isFeatured).sort((a, b) => a.id - b.id);
  return (featured.length > 0 ? featured : available.sort((a, b) => a.id - b.id)).slice(0, 8);
}

function CatalogMessage({ empty = false }: { empty?: boolean }) {
  return (
    <div className="catalog-message">
      <span className="catalog-message__eyebrow">{empty ? "Em breve" : "Estamos preparando tudo"}</span>
      <h3>{empty ? "Nossa coleção está sendo preparada." : "Não foi possível carregar a coleção agora."}</h3>
      <p>{empty ? "Novas peças Angel Acessórios chegarão por aqui em breve." : "Atualize a página em alguns instantes para ver as peças disponíveis."}</p>
    </div>
  );
}

export async function CollectionCatalog({ featuredOnly = false }: { featuredOnly?: boolean }) {
  await connection();
  const { products, unavailable } = await getProducts();

  if (unavailable) return <CatalogMessage />;
  if (products.length === 0) return <CatalogMessage empty />;

  if (featuredOnly) {
    const featuredProducts = getFeaturedProducts(products);
    return featuredProducts.length > 0 ? <FeaturedCarousel products={featuredProducts} /> : <CatalogMessage empty />;
  }

  return (
    <div className="category-sections">
      {groupProductsByCategory(products).map((group) => <ProductCategorySection key={group.key} name={group.name} products={group.products} />)}
    </div>
  );
}
