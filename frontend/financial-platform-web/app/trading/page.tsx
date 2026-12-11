import type { Metadata } from "next";
import { TradingClient } from "@/app/trading/trading-client";

export const metadata: Metadata = {
  title: "Trading",
};

export default function TradingPage() {
  return <TradingClient />;
}
