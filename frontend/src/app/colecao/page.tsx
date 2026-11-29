import type { Metadata } from "next";
import { Suspense } from "react";
import { HomeHeader } from "@/components/home-header";
import { CollectionCatalog, ProductGridFallback } from "@/components/collection-catalog";

export const metadata: Metadata = {
  title: "Coleção | Angel Acessórios",
  description: "Explore a coleção de acessórios da Angel Acessórios.",
};

export default function CollectionPage() {
  return (
    <main className="collection-page">
      <HomeHeader currentPath="/colecao" />
      <section className="collection-page__intro">
        <h1>Nossa coleção</h1>
        <p>Encontre os detalhes que combinam com você.</p>
      </section>
      <section className="collection-page__content" aria-label="Todos os produtos">
        <Suspense fallback={<ProductGridFallback />}>
          <CollectionCatalog />
        </Suspense>
      </section>
    </main>
  );
}
