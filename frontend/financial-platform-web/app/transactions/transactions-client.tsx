"use client";

import { useCallback, useEffect, useState } from "react";
import { AppNav } from "@/components/app-nav";
import { useAuth } from "@/components/auth-provider";
import { RequireAuth } from "@/components/require-auth";
import { ApiRequestError } from "@/lib/api";
import {
  formatCurrency,
  formatQuantity,
  formatUtcTimestamp,
} from "@/lib/format";
import {
  fetchPortfolios,
  fetchTransactions,
  type PortfolioSummary,
  type TransactionItem,
} from "@/lib/trading-api";

function TransactionsWorkspace() {
  const { token } = useAuth();
  const [portfolios, setPortfolios] = useState<PortfolioSummary[]>([]);
  const [portfolioId, setPortfolioId] = useState("");
  const [symbol, setSymbol] = useState("");
  const [side, setSide] = useState("");
  const [fromDate, setFromDate] = useState("");
  const [toDate, setToDate] = useState("");

  const [transactions, setTransactions] = useState<TransactionItem[]>([]);
  const [selectedTx, setSelectedTx] = useState<TransactionItem | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const loadPortfolios = useCallback(async () => {
    if (!token) return;
    try {
      const list = await fetchPortfolios(token);
      setPortfolios(list);
      setPortfolioId((prev) => prev || list[0]?.id || "");
    } catch (err) {
      setError(
        err instanceof ApiRequestError
          ? err.message
          : "Failed to load portfolios.",
      );
    }
  }, [token]);

  const loadTransactions = useCallback(async () => {
    if (!token || !portfolioId) {
      setTransactions([]);
      setLoading(false);
      return;
    }
    setLoading(true);
    setError(null);
    try {
      const list = await fetchTransactions(token, {
        portfolioId,
        symbol: symbol.trim() || undefined,
        side: side || undefined,
        from: fromDate ? new Date(fromDate).toISOString() : undefined,
        to: toDate ? new Date(`${toDate}T23:59:59Z`).toISOString() : undefined,
      });
      setTransactions(list);
    } catch (err) {
      setError(
        err instanceof ApiRequestError
          ? err.message
          : "Failed to load transactions.",
      );
    } finally {
      setLoading(false);
    }
  }, [token, portfolioId, symbol, side, fromDate, toDate]);

  useEffect(() => {
    const id = setTimeout(() => {
      void loadPortfolios();
    }, 0);
    return () => clearTimeout(id);
  }, [loadPortfolios]);

  useEffect(() => {
    const id = setTimeout(() => {
      void loadTransactions();
    }, 0);
    return () => clearTimeout(id);
  }, [loadTransactions]);

  function clearFilters() {
    setSymbol("");
    setSide("");
    setFromDate("");
    setToDate("");
  }

  return (
    <div className="min-h-screen bg-zinc-950 text-zinc-100">
      <AppNav />
      <main className="mx-auto w-full max-w-7xl px-4 py-8 sm:px-6">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight text-zinc-50">
            Transaction History
          </h1>
          <p className="mt-1 text-sm text-zinc-400">
            Immutable record of executed trades across your portfolios.
          </p>
        </div>

        {/* Filter Bar */}
        <section className="mt-6 rounded-xl border border-zinc-800 bg-zinc-900 p-4">
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-5">
            <div>
              <label
                htmlFor="tx-portfolio"
                className="block text-xs font-medium text-zinc-400"
              >
                Portfolio
              </label>
              <select
                id="tx-portfolio"
                value={portfolioId}
                onChange={(e) => setPortfolioId(e.target.value)}
                className="mt-1 h-9 w-full rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-sm text-zinc-100"
              >
                {portfolios.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.name}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label
                htmlFor="tx-symbol"
                className="block text-xs font-medium text-zinc-400"
              >
                Symbol
              </label>
              <input
                id="tx-symbol"
                type="text"
                value={symbol}
                onChange={(e) => setSymbol(e.target.value)}
                placeholder="e.g. AAPL"
                className="mt-1 h-9 w-full rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-sm text-zinc-100"
              />
            </div>
            <div>
              <label
                htmlFor="tx-side"
                className="block text-xs font-medium text-zinc-400"
              >
                Side
              </label>
              <select
                id="tx-side"
                value={side}
                onChange={(e) => setSide(e.target.value)}
                className="mt-1 h-9 w-full rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-sm text-zinc-100"
              >
                <option value="">All</option>
                <option value="BUY">BUY</option>
                <option value="SELL">SELL</option>
              </select>
            </div>
            <div>
              <label
                htmlFor="tx-from"
                className="block text-xs font-medium text-zinc-400"
              >
                From
              </label>
              <input
                id="tx-from"
                type="date"
                value={fromDate}
                onChange={(e) => setFromDate(e.target.value)}
                className="mt-1 h-9 w-full rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-sm text-zinc-100"
              />
            </div>
            <div>
              <label
                htmlFor="tx-to"
                className="block text-xs font-medium text-zinc-400"
              >
                To
              </label>
              <input
                id="tx-to"
                type="date"
                value={toDate}
                onChange={(e) => setToDate(e.target.value)}
                className="mt-1 h-9 w-full rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-sm text-zinc-100"
              />
            </div>
          </div>
        </section>

        {error ? (
          <div
            role="alert"
            className="mt-6 flex items-center justify-between rounded-xl border border-red-500/40 bg-red-500/10 px-4 py-3 text-sm text-red-300"
          >
            <span>{error}</span>
            <button
              type="button"
              onClick={loadTransactions}
              className="rounded border border-red-400/40 px-3 py-1 text-xs"
            >
              Retry
            </button>
          </div>
        ) : null}

        <section className="mt-6 rounded-xl border border-zinc-800 bg-zinc-900 p-6">
          {loading ? (
            <div className="h-48 animate-pulse rounded-lg bg-zinc-800/40" />
          ) : transactions.length === 0 ? (
            <div className="py-10 text-center">
              <p className="text-sm text-zinc-400">
                No transactions match the selected filters.
              </p>
              <button
                type="button"
                onClick={clearFilters}
                className="mt-3 rounded-lg border border-zinc-700 px-4 py-1.5 text-xs font-medium text-zinc-200 hover:bg-zinc-800"
              >
                Clear filters
              </button>
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <caption className="sr-only">Transaction ledger</caption>
                <thead className="border-b border-zinc-800 text-xs uppercase text-zinc-400">
                  <tr>
                    <th scope="col" className="py-2.5 pr-4">Executed At</th>
                    <th scope="col" className="py-2.5 pr-4">Symbol</th>
                    <th scope="col" className="py-2.5 pr-4">Side</th>
                    <th scope="col" className="py-2.5 pr-4 text-right">Quantity</th>
                    <th scope="col" className="py-2.5 pr-4 text-right">Price</th>
                    <th scope="col" className="py-2.5 pr-4 text-right">Gross Amount</th>
                    <th scope="col" className="py-2.5 text-right">Net Amount</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-zinc-800/70">
                  {transactions.map((tx) => (
                    <tr
                      key={tx.id}
                      onClick={() => setSelectedTx(tx)}
                      className="cursor-pointer transition-colors hover:bg-zinc-800/50"
                    >
                      <td className="py-3 pr-4 text-xs text-zinc-400 whitespace-nowrap">
                        {formatUtcTimestamp(tx.executedAt)}
                      </td>
                      <td className="py-3 pr-4 font-medium text-zinc-100">
                        {tx.symbol}
                      </td>
                      <td className="py-3 pr-4">
                        <span
                          className={`rounded border px-2 py-0.5 text-xs font-semibold ${
                            tx.side === "BUY"
                              ? "border-emerald-500/30 bg-emerald-500/10 text-emerald-400"
                              : "border-rose-500/30 bg-rose-500/10 text-rose-400"
                          }`}
                        >
                          {tx.side}
                        </span>
                      </td>
                      <td className="py-3 pr-4 text-right font-mono tabular-nums">
                        {formatQuantity(tx.quantity)}
                      </td>
                      <td className="py-3 pr-4 text-right font-mono tabular-nums">
                        {formatCurrency(tx.price)}
                      </td>
                      <td className="py-3 pr-4 text-right font-mono tabular-nums">
                        {formatCurrency(tx.grossAmount)}
                      </td>
                      <td className="py-3 text-right font-mono tabular-nums text-zinc-100">
                        {formatCurrency(tx.netAmount)}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      </main>

      {/* Transaction Detail Drawer */}
      {selectedTx ? (
        <div
          role="dialog"
          aria-modal="true"
          aria-labelledby="tx-detail-title"
          className="fixed inset-0 z-50 flex justify-end bg-black/60"
          onClick={() => setSelectedTx(null)}
        >
          <div
            className="h-full w-full max-w-md overflow-y-auto border-l border-zinc-800 bg-zinc-900 p-6"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="flex items-center justify-between">
              <h2
                id="tx-detail-title"
                className="text-lg font-semibold text-zinc-50"
              >
                Transaction Details
              </h2>
              <button
                type="button"
                onClick={() => setSelectedTx(null)}
                className="rounded-lg border border-zinc-700 px-3 py-1 text-xs text-zinc-300 hover:bg-zinc-800"
              >
                Close
              </button>
            </div>
            <dl className="mt-6 space-y-4 text-sm">
              <div className="flex justify-between">
                <dt className="text-zinc-400">Symbol</dt>
                <dd className="font-semibold text-zinc-100">
                  {selectedTx.symbol} ({selectedTx.assetName})
                </dd>
              </div>
              <div className="flex justify-between">
                <dt className="text-zinc-400">Side</dt>
                <dd className="font-semibold">{selectedTx.side}</dd>
              </div>
              <div className="flex justify-between">
                <dt className="text-zinc-400">Quantity</dt>
                <dd className="font-mono tabular-nums">
                  {formatQuantity(selectedTx.quantity)}
                </dd>
              </div>
              <div className="flex justify-between">
                <dt className="text-zinc-400">Price</dt>
                <dd className="font-mono tabular-nums">
                  {formatCurrency(selectedTx.price)}
                </dd>
              </div>
              <div className="flex justify-between">
                <dt className="text-zinc-400">Gross Amount</dt>
                <dd className="font-mono tabular-nums">
                  {formatCurrency(selectedTx.grossAmount)}
                </dd>
              </div>
              <div className="flex justify-between">
                <dt className="text-zinc-400">Fee</dt>
                <dd className="font-mono tabular-nums">
                  {formatCurrency(selectedTx.fee)}
                </dd>
              </div>
              <div className="flex justify-between border-t border-zinc-800 pt-3">
                <dt className="text-zinc-400">Net Amount</dt>
                <dd className="font-mono font-semibold tabular-nums text-zinc-50">
                  {formatCurrency(selectedTx.netAmount)}
                </dd>
              </div>
              <div className="border-t border-zinc-800 pt-4 space-y-2 text-xs">
                <div>
                  <span className="text-zinc-500">Transaction ID:</span>
                  <div className="font-mono text-zinc-300 break-all">
                    {selectedTx.id}
                  </div>
                </div>
                <div>
                  <span className="text-zinc-500">Order ID:</span>
                  <div className="font-mono text-zinc-300 break-all">
                    {selectedTx.orderId}
                  </div>
                </div>
                <div>
                  <span className="text-zinc-500">Execution ID:</span>
                  <div className="font-mono text-zinc-300 break-all">
                    {selectedTx.executionId}
                  </div>
                </div>
              </div>
            </dl>
          </div>
        </div>
      ) : null}
    </div>
  );
}

export function TransactionsClient() {
  return (
    <RequireAuth>
      <TransactionsWorkspace />
    </RequireAuth>
  );
}
