import type { Metadata } from "next";
import localFont from "next/font/local";
import "./globals.css";
import QueryProvider from "@/providers/query-provider";

// Inter variável (pesos 100–900), subconjunto latino, de @fontsource-variable/inter 5.3.0.
// Fica no repositório para o build não depender do Google Fonts. Licença: fonts/Inter-OFL.txt.
const inter = localFont({
  src: "./fonts/InterVariable-latin.woff2",
  weight: "100 900",
  style: "normal",
  display: "swap",
});

export const metadata: Metadata = {
  title: "ProvaOn - Plataforma de Avaliações",
  description: "Gerencie e realize avaliações online",
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html lang="pt-BR">
      <body className={inter.className}>
        <QueryProvider>
          {children}
        </QueryProvider>
      </body>
    </html>
  );
}
