import Link from "next/link";
import { Suspense } from "react";
import { CollectionCatalog, ProductGridFallback } from "@/components/collection-catalog";
import { HeroVideo } from "@/components/hero-video";
import { HomeHeader } from "@/components/home-header";

const backendUrl = (process.env.NEXT_PUBLIC_API_URL ?? "").replace(/\/$/, "");
const institutionalVideoUrl = backendUrl
  ? `${backendUrl}/videos/products/Video%20Home.mp4`
  : null;
const institutionalVideoPoster = backendUrl
  ? `${backendUrl}/images/products/banner-angel.jpg`
  : undefined;

export default function Home() {
  return (
    <main className="home-page">
      <HomeHeader currentPath="/" />

      <section className="home-hero" id="inicio">
        <div className="home-hero__media">
          {/* eslint-disable-next-line @next/next/no-img-element */}
          <img
            className="home-hero__image"
            src={institutionalVideoPoster ?? ""}
            alt="Mulher usando acessórios dourados da Angel Acessórios"
            fetchPriority="high"
            decoding="async"
          />
          <div className="home-hero__overlay">
            <p className="eyebrow">Angel Acessórios</p>
            <h1>Seu brilho, <em>seu momento.</em></h1>
            <a className="home-hero__cta" href="#colecao">
              Ver coleção <span aria-hidden="true">↘</span>
            </a>
          </div>
        </div>
      </section>

      <section className="collection-section home-featured-section" id="colecao">
        <div className="section-heading">
          <div>
            <h2>Essenciais para brilhar</h2>
          </div>
          <Link className="collection-link" href="/colecao">
            Ver toda a coleção <span aria-hidden="true">↗</span>
          </Link>
        </div>
        <Suspense fallback={<ProductGridFallback />}>
          <CollectionCatalog featuredOnly />
        </Suspense>
      </section>

      <section className="editorial-video" aria-label="Vídeo institucional Angel Acessórios">
        <div className="editorial-video__media">
          <div className="hero-video-fallback">
            <span>Angel</span>
            <small>Detalhes que iluminam</small>
          </div>
          {institutionalVideoUrl ? <HeroVideo src={institutionalVideoUrl} poster={institutionalVideoPoster} /> : null}
        </div>
      </section>

      <section className="home-editorial" aria-labelledby="home-editorial-title">
        <p className="eyebrow">A essência Angel</p>
        <h2 id="home-editorial-title">Pequenos detalhes. Grandes momentos.</h2>
        <p>Acreditamos que são os detalhes que tornam cada momento especial. Descubra acessórios para expressar sua beleza e seu estilo.</p>
      </section>

      <footer className="site-footer">
        <span>Angel Acessórios</span>
        <span>Feito para iluminar você.</span>
      </footer>
    </main>
  );
}
