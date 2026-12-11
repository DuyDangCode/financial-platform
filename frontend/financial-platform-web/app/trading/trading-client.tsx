"use client";

import Link from "next/link";
import { useSearchParams } from "next/navigation";
import { Suspense, useCallback, useEffect, useState } from "react";
import type { FormEvent } from "react";
import { AppNav } from "@/components/app-nav";
import { useAuth } from "@/components/auth-provider";
import { RequireAuth } from "@/components/require-auth";
import { Spinner } from "@/components/spinner";
import { ApiRequestError } from "@/lib/api";
import {
  formatCurrency,
  formatQuantity,
  formatUtcTimestamp,
} from "@/lib/format";
import {
  cancelOrder,
  executeOrder,
  fetchAssets,
  fetchOrders,
  fetchPortfolios,
  placeOrder,
  type AssetItem,
  type OrderDetail,
  type PortfolioSummary,
} from "@/lib/trading-api";

function statusBadgeClass(status: OrderDetail["status"]): string {
  switch (status) {
    case "FILLED":
      return "bg-emerald-500/10 text-emerald-400";
    case "PENDING":
    case "PROCESSING":
      return "bg-amber-500/10 text-amber-300";
    case "REJECTED":
      return "bg-red-500/10 text-red-400";
    default:
      return "bg-zinc-800 text-zinc-400";
  }
}

function TradingWorkspace() {
  const { token } = useAuth();
  const searchParams = useSearchParams();
  const initialPortfolioId = searchParams.get("portfolioId");
  const initialSymbol = searchParams.get("symbol");

  const [portfolios, setPortfolios] = useState<PortfolioSummary[]>([]);
  const [selectedPortfolioId, setSelectedPortfolioId] = useState<string>(
    initialPortfolioId ?? "",
  );
  const [assets, setAssets] = useState<AssetItem[]>([]);
  const [selectedAsset, setSelectedAsset] = useState<AssetItem | null>(null);
  const [orders, setOrders] = useState<OrderDetail[]>([]);

  // Asset filters
  const [search, setSearch] = useState("");
  const [assetType, setAssetType] = useState("");

  // Order history filter
  const [statusFilter, setStatusFilter] = useState("");

  // Order ticket state
  const [side, setSide] = useState<"BUY" | "SELL">("BUY");
  const [orderType, setOrderType] = useState<"MARKET" | "LIMIT">("MARKET");
  const [quantity, setQuantity] = useState("1");
  const [limitPrice, setLimitPrice] = useState("");
  const [autoExecute, setAutoExecute] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [ticketError, setTicketError] = useState<string | null>(null);
  const [ticketSuccess, setTicketSuccess] = useState<string | null>(null);
  const [busyOrderId, setBusyOrderId] = useState<string | null>(null);

  const loadInitial = useCallback(async () => {
    if (!token) return;
    try {
      const [pList, aList] = await Promise.all([
        fetchPortfolios(token),
        fetchAssets(token, { status: "ACTIVE" }),
      ]);
      setPortfolios(pList);
      setSelectedPortfolioId((prev) => {
        if (prev && pList.some((p) => p.id === prev)) return prev;
        const active = pList.find((p) => p.status === "ACTIVE");
        return active?.id ?? pList[0]?.id ?? "";
      });
      setAssets(aList);
      setSelectedAsset((prev) => {
        if (initialSymbol) {
          const match = aList.find(
            (a) => a.symbol === initialSymbol.toUpperCase(),
          );
          if (match) return match;
        }
        return prev ?? aList[0] ?? null;
      });
    } catch (err) {
      setTicketError(
        err instanceof ApiRequestError
          ? err.message
          : "Failed to load trading data.",
      );
    }
  }, [token, initialSymbol]);

  const loadAssets = useCallback(async () => {
    if (!token) return;
    try {
      const aList = await fetchAssets(token, {
        search: search.trim() || undefined,
        assetType: assetType || undefined,
        status: "ACTIVE",
      });
      setAssets(aList);
    } catch {
      // Keep existing list on transient filter error.
    }
  }, [token, search, assetType]);

  const loadOrders = useCallback(async () => {
    if (!token || !selectedPortfolioId) {
      setOrders([]);
      return;
    }
    try {
      const oList = await fetchOrders(token, {
        portfolioId: selectedPortfolioId,
        status: statusFilter || undefined,
      });
      setOrders(oList);
    } catch {
      // Ignore transient load error.
    }
  }, [token, selectedPortfolioId, statusFilter]);

  useEffect(() => {
    const id = setTimeout(() => {
      void loadInitial();
    }, 0);
    return () => clearTimeout(id);
  }, [loadInitial]);

  useEffect(() => {
    const id = setTimeout(() => {
      void loadAssets();
    }, 0);
    return () => clearTimeout(id);
  }, [loadAssets]);

  useEffect(() => {
    const id = setTimeout(() => {
      void loadOrders();
    }, 0);
    return () => clearTimeout(id);
  }, [loadOrders]);

  const parsedQty = Number(quantity);
  const parsedLimit = Number(limitPrice);
  const estimatedTotal =
    selectedAsset && Number.isFinite(parsedQty) && parsedQty > 0
      ? parsedQty *
        (orderType === "LIMIT" && Number.isFinite(parsedLimit) && parsedLimit > 0
          ? parsedLimit
          : selectedAsset.currentPrice)
      : 0;

  async function handleSubmitOrder(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (!token) return;
    setTicketError(null);
    setTicketSuccess(null);

    if (!selectedPortfolioId) {
      setTicketError("Please select an active portfolio.");
      return;
    }
    if (!selectedAsset) {
      setTicketError("Please select an asset from the market list.");
      return;
    }
    if (!Number.isFinite(parsedQty) || parsedQty <= 0) {
      setTicketError("Quantity must be greater than zero.");
      return;
    }
    if (orderType === "LIMIT" && (!Number.isFinite(parsedLimit) || parsedLimit <= 0)) {
      setTicketError("Limit price must be greater than zero for LIMIT orders.");
      return;
    }

    setSubmitting(true);
    try {
      const result = await placeOrder(token, {
        portfolioId: selectedPortfolioId,
        symbol: selectedAsset.symbol,
        side,
        orderType,
        quantity: parsedQty,
        limitPrice: orderType === "LIMIT" ? parsedLimit : null,
        autoExecute,
      });

      setTicketSuccess(
        result.status === "FILLED"
          ? `Order FILLED: ${result.side} ${formatQuantity(result.quantity)} ${result.symbol} @ ${formatCurrency(result.execution?.executionPrice ?? selectedAsset.currentPrice)}.`
          : `Order ${result.status}: ${result.side} ${formatQuantity(result.quantity)} ${result.symbol}.`,
      );
      await loadOrders();
    } catch (err) {
      setTicketError(
        err instanceof ApiRequestError ? err.message : "Failed to place order.",
      );
    } finally {
      setSubmitting(false);
    }
  }

  async function handleExecute(orderId: string) {
    if (!token) return;
    setBusyOrderId(orderId);
    setTicketError(null);
    setTicketSuccess(null);
    try {
      await executeOrder(token, orderId);
      await loadOrders();
    } catch (err) {
      setTicketError(
        err instanceof ApiRequestError ? err.message : "Failed to execute order.",
      );
    } finally {
      setBusyOrderId(null);
    }
  }

  async function handleCancel(orderId: string) {
    if (!token) return;
    setBusyOrderId(orderId);
    setTicketError(null);
    setTicketSuccess(null);
    try {
      await cancelOrder(token, orderId);
      await loadOrders();
    } catch (err) {
      setTicketError(
        err instanceof ApiRequestError ? err.message : "Failed to cancel order.",
      );
    } finally {
      setBusyOrderId(null);
    }
  }

  return (
    <div className="min-h-screen bg-zinc-950 text-zinc-100">
      <AppNav />
      <main className="mx-auto w-full max-w-7xl px-4 py-8 sm:px-6">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div>
            <h1 className="text-2xl font-semibold tracking-tight text-zinc-50">
              Trading &amp; Orders
            </h1>
            <p className="mt-1 text-sm text-zinc-400">
              Browse supported assets, place simulated MARKET or LIMIT orders, and manage open orders.
            </p>
          </div>
          {portfolios.length === 0 ? (
            <Link
              href="/portfolios"
              className="inline-flex h-10 items-center rounded-lg bg-emerald-500 px-4 text-sm font-medium text-white hover:bg-emerald-400"
            >
              Create Portfolio First
            </Link>
          ) : null}
        </div>

        <div className="mt-6 grid grid-cols-1 gap-6 lg:grid-cols-12">
          {/* Market Assets */}
          <section className="rounded-xl border border-zinc-800 bg-zinc-900 p-6 lg:col-span-7">
            <div className="flex flex-wrap items-center justify-between gap-3">
              <h2 className="text-base font-semibold text-zinc-100">
                Market Assets
              </h2>
              <div className="flex items-center gap-2">
                <input
                  type="search"
                  aria-label="Search symbol or name"
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                  placeholder="Search symbol or name..."
                  className="h-9 w-48 rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-xs text-zinc-100 focus:border-emerald-500 focus:outline-none"
                />
                <select
                  aria-label="Filter by asset type"
                  value={assetType}
                  onChange={(e) => setAssetType(e.target.value)}
                  className="h-9 rounded-lg border border-zinc-700 bg-zinc-950 px-2.5 text-xs text-zinc-100"
                >
                  <option value="">All Types</option>
                  <option value="STOCK">STOCK</option>
                  <option value="ETF">ETF</option>
                </select>
              </div>
            </div>

            <div className="mt-4 overflow-x-auto">
              <table className="w-full text-left text-sm">
                <caption className="sr-only">Market assets</caption>
                <thead className="border-b border-zinc-800 text-xs uppercase text-zinc-400">
                  <tr>
                    <th scope="col" className="py-2.5 pr-4">Symbol</th>
                    <th scope="col" className="py-2.5 pr-4">Name</th>
                    <th scope="col" className="py-2.5 pr-4">Type</th>
                    <th scope="col" className="py-2.5 text-right">Price</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-zinc-800/70">
                  {assets.map((asset) => {
                    const isSelected = selectedAsset?.id === asset.id;
                    return (
                      <tr
                        key={asset.id}
                        onClick={() => setSelectedAsset(asset)}
                        className={`cursor-pointer transition-colors ${
                          isSelected
                            ? "bg-emerald-500/10"
                            : "hover:bg-zinc-800/50"
                        }`}
                      >
                        <td className="py-3 pr-4 font-semibold text-zinc-100">
                          {asset.symbol}
                        </td>
                        <td className="py-3 pr-4 text-zinc-300">{asset.name}</td>
                        <td className="py-3 pr-4">
                          <span className="rounded bg-zinc-800 px-2 py-0.5 text-[11px] font-medium text-zinc-300">
                            {asset.assetType}
                          </span>
                        </td>
                        <td className="py-3 text-right font-mono tabular-nums text-zinc-100">
                          {formatCurrency(asset.currentPrice, asset.currency)}
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          </section>

          {/* Order Ticket */}
          <section className="rounded-xl border border-zinc-800 bg-zinc-900 p-6 lg:col-span-5">
            <h2 className="text-base font-semibold text-zinc-100">
              Place Order
            </h2>

            <form onSubmit={handleSubmitOrder} className="mt-4 flex flex-col gap-4">
              {ticketError ? (
                <div
                  role="alert"
                  className="rounded-lg border border-red-500/40 bg-red-500/10 px-3 py-2 text-sm text-red-300"
                >
                  {ticketError}
                </div>
              ) : null}
              {ticketSuccess ? (
                <div
                  role="status"
                  className="rounded-lg border border-emerald-500/40 bg-emerald-500/10 px-3 py-2 text-sm text-emerald-300"
                >
                  {ticketSuccess}
                </div>
              ) : null}

              <div>
                <label
                  htmlFor="order-portfolio"
                  className="block text-xs font-medium uppercase tracking-wider text-zinc-400"
                >
                  Portfolio
                </label>
                <select
                  id="order-portfolio"
                  value={selectedPortfolioId}
                  onChange={(e) => setSelectedPortfolioId(e.target.value)}
                  className="mt-1.5 h-10 w-full rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-sm text-zinc-100"
                  disabled={submitting || portfolios.length === 0}
                >
                  {portfolios.map((p) => (
                    <option key={p.id} value={p.id}>
                      {p.name} ({p.status})
                    </option>
                  ))}
                </select>
              </div>

              <div className="rounded-lg border border-zinc-800 bg-zinc-950 px-3 py-2.5">
                <div className="text-xs text-zinc-400">Selected Asset</div>
                <div className="mt-0.5 flex items-center justify-between">
                  <span className="font-semibold text-zinc-100">
                    {selectedAsset ? `${selectedAsset.symbol} — ${selectedAsset.name}` : "None"}
                  </span>
                  <span className="font-mono text-sm tabular-nums text-emerald-400">
                    {selectedAsset ? formatCurrency(selectedAsset.currentPrice) : "—"}
                  </span>
                </div>
              </div>

              {/* Side */}
              <div className="grid grid-cols-2 gap-2" role="group" aria-label="Order side">
                <button
                  type="button"
                  aria-pressed={side === "BUY"}
                  onClick={() => setSide("BUY")}
                  className={`h-10 rounded-lg text-sm font-semibold transition-colors ${
                    side === "BUY"
                      ? "bg-emerald-500 text-white"
                      : "border border-zinc-700 bg-zinc-950 text-zinc-400 hover:text-zinc-100"
                  }`}
                >
                  BUY
                </button>
                <button
                  type="button"
                  aria-pressed={side === "SELL"}
                  onClick={() => setSide("SELL")}
                  className={`h-10 rounded-lg text-sm font-semibold transition-colors ${
                    side === "SELL"
                      ? "bg-rose-600 text-white"
                      : "border border-zinc-700 bg-zinc-950 text-zinc-400 hover:text-zinc-100"
                  }`}
                >
                  SELL
                </button>
              </div>

              {/* Order Type */}
              <div className="grid grid-cols-2 gap-2" role="group" aria-label="Order type">
                <button
                  type="button"
                  aria-pressed={orderType === "MARKET"}
                  onClick={() => {
                    setOrderType("MARKET");
                    setLimitPrice("");
                  }}
                  className={`h-9 rounded-lg text-xs font-semibold transition-colors ${
                    orderType === "MARKET"
                      ? "bg-zinc-700 text-zinc-50"
                      : "border border-zinc-700 bg-zinc-950 text-zinc-400 hover:text-zinc-100"
                  }`}
                >
                  MARKET
                </button>
                <button
                  type="button"
                  aria-pressed={orderType === "LIMIT"}
                  onClick={() => setOrderType("LIMIT")}
                  className={`h-9 rounded-lg text-xs font-semibold transition-colors ${
                    orderType === "LIMIT"
                      ? "bg-zinc-700 text-zinc-50"
                      : "border border-zinc-700 bg-zinc-950 text-zinc-400 hover:text-zinc-100"
                  }`}
                >
                  LIMIT
                </button>
              </div>

              <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                <div>
                  <label
                    htmlFor="order-qty"
                    className="block text-xs font-medium text-zinc-300"
                  >
                    Quantity *
                  </label>
                  <input
                    id="order-qty"
                    type="number"
                    step="any"
                    min="0.00000001"
                    value={quantity}
                    onChange={(e) => setQuantity(e.target.value)}
                    className="mt-1 h-10 w-full rounded-lg border border-zinc-700 bg-zinc-950 px-3 font-mono text-sm tabular-nums text-zinc-100 focus:border-emerald-500 focus:outline-none"
                    disabled={submitting}
                  />
                </div>
                <div>
                  <label
                    htmlFor="order-limit"
                    className="block text-xs font-medium text-zinc-300"
                  >
                    Limit Price
                  </label>
                  <input
                    id="order-limit"
                    type="number"
                    step="0.01"
                    min="0.01"
                    disabled={orderType === "MARKET" || submitting}
                    aria-required={orderType === "LIMIT"}
                    value={limitPrice}
                    onChange={(e) => setLimitPrice(e.target.value)}
                    placeholder={orderType === "MARKET" ? "Market price" : "0.00"}
                    className="mt-1 h-10 w-full rounded-lg border border-zinc-700 bg-zinc-950 px-3 font-mono text-sm tabular-nums text-zinc-100 focus:border-emerald-500 focus:outline-none disabled:opacity-50"
                  />
                </div>
              </div>

              <label className="flex cursor-pointer items-center gap-2 text-xs text-zinc-300">
                <input
                  type="checkbox"
                  checked={autoExecute}
                  onChange={(e) => setAutoExecute(e.target.checked)}
                  className="h-4 w-4 rounded border-zinc-600 bg-zinc-950 accent-emerald-500"
                />
                Execute immediately if price condition is met
              </label>

              <div className="flex items-center justify-between border-t border-zinc-800 pt-3 text-sm">
                <span className="text-zinc-400">Estimated Total</span>
                <span className="font-mono font-semibold tabular-nums text-zinc-50">
                  {formatCurrency(estimatedTotal)}
                </span>
              </div>

              <button
                type="submit"
                disabled={submitting || portfolios.length === 0 || !selectedAsset}
                className={`inline-flex h-11 w-full items-center justify-center gap-2 rounded-lg text-sm font-semibold text-white transition-colors disabled:opacity-60 ${
                  side === "BUY"
                    ? "bg-emerald-500 hover:bg-emerald-400"
                    : "bg-rose-600 hover:bg-rose-500"
                }`}
              >
                {submitting ? <Spinner /> : null}
                {submitting ? "Placing order…" : `Submit ${side} Order`}
              </button>
            </form>
          </section>
        </div>

        {/* Order History */}
        <section className="mt-6 rounded-xl border border-zinc-800 bg-zinc-900 p-6">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <h2 className="text-base font-semibold text-zinc-100">
              Order History
            </h2>
            <select
              aria-label="Filter orders by status"
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
              className="h-9 rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-xs text-zinc-100"
            >
              <option value="">All Statuses</option>
              <option value="PENDING">PENDING</option>
              <option value="FILLED">FILLED</option>
              <option value="CANCELLED">CANCELLED</option>
              <option value="REJECTED">REJECTED</option>
            </select>
          </div>

          {orders.length === 0 ? (
            <p className="mt-4 text-sm text-zinc-500">
              No orders found for the selected portfolio.
            </p>
          ) : (
            <div className="mt-4 overflow-x-auto">
              <table className="w-full text-left text-sm">
                <caption className="sr-only">Order history</caption>
                <thead className="border-b border-zinc-800 text-xs uppercase text-zinc-400">
                  <tr>
                    <th scope="col" className="py-2.5 pr-4">Created</th>
                    <th scope="col" className="py-2.5 pr-4">Symbol</th>
                    <th scope="col" className="py-2.5 pr-4">Side</th>
                    <th scope="col" className="py-2.5 pr-4">Type</th>
                    <th scope="col" className="py-2.5 pr-4 text-right">Qty</th>
                    <th scope="col" className="py-2.5 pr-4 text-right">Limit</th>
                    <th scope="col" className="py-2.5 pr-4">Status</th>
                    <th scope="col" className="py-2.5 text-right">Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-zinc-800/70">
                  {orders.map((order) => (
                    <tr key={order.id}>
                      <td className="py-3 pr-4 text-xs text-zinc-400 whitespace-nowrap">
                        {formatUtcTimestamp(order.createdAt)}
                      </td>
                      <td className="py-3 pr-4 font-medium text-zinc-100">
                        {order.symbol}
                      </td>
                      <td className="py-3 pr-4">
                        <span
                          className={`rounded px-2 py-0.5 text-xs font-semibold ${
                            order.side === "BUY"
                              ? "bg-emerald-500/10 text-emerald-400"
                              : "bg-rose-500/10 text-rose-400"
                          }`}
                        >
                          {order.side}
                        </span>
                      </td>
                      <td className="py-3 pr-4 text-xs text-zinc-300">
                        {order.orderType}
                      </td>
                      <td className="py-3 pr-4 text-right font-mono tabular-nums">
                        {formatQuantity(order.quantity)}
                      </td>
                      <td className="py-3 pr-4 text-right font-mono tabular-nums">
                        {order.limitPrice !== null
                          ? formatCurrency(order.limitPrice)
                          : "—"}
                      </td>
                      <td className="py-3 pr-4">
                        <span
                          className={`rounded-full px-2 py-0.5 text-[11px] font-medium ${statusBadgeClass(
                            order.status,
                          )}`}
                        >
                          {order.status}
                        </span>
                      </td>
                      <td className="py-3 text-right">
                        {order.status === "PENDING" ? (
                          <div className="inline-flex items-center gap-2">
                            <button
                              type="button"
                              disabled={busyOrderId === order.id}
                              onClick={() => handleExecute(order.id)}
                              className="rounded border border-emerald-500/40 px-2.5 py-1 text-xs font-medium text-emerald-400 hover:bg-emerald-500/10 disabled:opacity-50"
                            >
                              Execute
                            </button>
                            <button
                              type="button"
                              disabled={busyOrderId === order.id}
                              onClick={() => handleCancel(order.id)}
                              className="rounded border border-zinc-700 px-2.5 py-1 text-xs font-medium text-zinc-300 hover:bg-zinc-800 disabled:opacity-50"
                            >
                              Cancel
                            </button>
                          </div>
                        ) : (
                          <span className="text-xs text-zinc-500">—</span>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      </main>
    </div>
  );
}

export function TradingClient() {
  return (
    <RequireAuth>
      <Suspense
        fallback={
          <div className="flex min-h-screen items-center justify-center bg-zinc-950 text-sm text-zinc-400">
            Loading trading workspace…
          </div>
        }
      >
        <TradingWorkspace />
      </Suspense>
    </RequireAuth>
  );
}
