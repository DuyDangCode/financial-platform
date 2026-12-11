import type { Metadata } from "next";
import { PortfoliosClient } from "@/app/portfolios/portfolios-client";

export const metadata: Metadata = {
  title: "Portfolios",
};

export default function PortfoliosPage() {
  return <PortfoliosClient />;
}
