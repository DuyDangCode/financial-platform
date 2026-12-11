"use client";

import Link from "next/link";
import { useCallback, useEffect, useState } from "react";
import type { FormEvent } from "react";
import { AppNav } from "@/components/app-nav";
import { useAuth } from "@/components/auth-provider";
import { RequireAuth } from "@/components/require-auth";
import { Spinner } from "@/components/spinner";
import { ApiRequestError } from "@/lib/api";
import {
  formatCurrency,
  formatPnL,
  formatQuantity,
  formatUtcTimestamp,
} from "@/lib/format";
import {
  createPortfolio,
  fetchDashboardOverview,
  type InvestorDashboard,
} from "@/lib/trading-api";

function DashboardWorkspace() {
  const { token } = useAuth();
  const [data, setData] = useState<InvestorDashboard | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [showCreate, setShowCreate] = useState(false);
  const [name, setName] = useState("");
  const [notes, setNotes] = useState("");
  const [creating, setCreating] = useState(false);
  const [createError, setCreateError] = useState<string | null>(null);

  const load = useCallback(async () => {
    if (!token) return;
    setLoading(true);
    setError(null);
    try {
      const overview = await fetchDashboardOverview(token);
      setData(overview);
    } catch (err) {
      setError(
        err instanceof ApiRequestError
          ? err.message
          : "Failed to load dashboard overview.",
      );
    } finally {
      setLoading(false);
    }
  }, [token]);

  useEffect(() => {
    const id = setTimeout(() => {
      void load();
    }, 0);
    return () => clearTimeout(id);
  }, [load]);

  async function handleCreatePortfolio(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (!token) return;
    setCreateError(null);
    if (!name.trim()) {
      setCreateError("Portfolio name is required.");
      return;
    }

    setCreating(true);
    try {
      await createPortfolio(token, {
        name: name.trim(),
        baseCurrency: "USD",
        notes: notes.trim() || null,
      });
      setName("");
      setNotes("");
      setShowCreate(false);
      await load();
    } catch (err) {
      setCreateError(
        err instanceof ApiRequestError
          ? err.message
          : "Failed to create portfolio.",
      );
    } finally {
      setCreating(false);
    }
  }

  const unrealized = formatPnL(data?.totalUnrealizedPnL ?? 0);
  const realized = formatPnL(data?.totalRealizedPnL ?? 0);
  const totalPnL = formatPnL(data?.totalPnL ?? 0);

  return (
    <div className="min-h-screen bg-zinc-950 text-zinc-100">
      <AppNav />
      <main className="mx-auto w-full max-w-7xl px-4 py-8 sm:px-6">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div>
            <h1 className="text-2xl font-semibold tracking-tight text-zinc-50">
              Portfolio Overview
            </h1>
            <p className="mt-1 text-sm text-zinc-400">
              Aggregated valuation, top holdings, and recent trading activity.
            </p>
          </div>
          <div className="flex items-center gap-3">
            <Link
              href="/trading"
              className="inline-flex h-10 items-center rounded-lg border border-zinc-700 px-4 text-sm font-medium text-zinc-200 transition-colors hover:bg-zinc-900"
            >
              Place Order
            </Link>
            <button
              type="button"
              onClick={() => setShowCreate(true)}
              className="inline-flex h-10 items-center rounded-lg bg-emerald-500 px-4 text-sm font-medium text-white transition-colors hover:bg-emerald-400"
            >
              + Create Portfolio
            </button>
          </div>
        </div>

        {error ? (
          <div
            role="alert"
            className="mt-6 flex items-center justify-between gap-4 rounded-xl border border-red-500/40 bg-red-500/10 px-4 py-3 text-sm text-red-300"
          >
            <span>{error}</span>
            <button
              type="button"
              onClick={load}
              className="rounded-md border border-red-400/40 px-3 py-1 text-xs font-medium hover:bg-red-500/20"
            >
              Retry
            </button>
          </div>
        ) : null}

        {/* KPI Strip */}
        <section className="mt-6 grid grid-cols-2 gap-4 lg:grid-cols-4">
          {loading ? (
            Array.from({ length: 4 }).map((_, i) => (
              <div
                key={i}
                className="h-28 animate-pulse rounded-xl border border-zinc-800 bg-zinc-900/60"
              />
            ))
          ) : (
            <>
              <div className="rounded-xl border border-zinc-800 bg-zinc-900 p-5">
                <p className="text-xs font-medium uppercase tracking-wider text-zinc-400">
                  Total Market Value
                </p>
                <p className="mt-2 font-mono text-2xl font-semibold tabular-nums text-zinc-50">
                  {formatCurrency(data?.totalMarketValue ?? 0)}
                </p>
                <p className="mt-1 text-xs text-zinc-500">
                  {data?.activePortfolios ?? 0} active portfolio(s)
                </p>
              </div>
              <div className="rounded-xl border border-zinc-800 bg-zinc-900 p-5">
                <p className="text-xs font-medium uppercase tracking-wider text-zinc-400">
                  Unrealized P/L
                </p>
                <p
                  className={`mt-2 font-mono text-2xl font-semibold tabular-nums ${unrealized.colorClass}`}
                >
                  {unrealized.text}
                </p>
                <p className="mt-1 text-xs text-zinc-500">Open positions</p>
              </div>
              <div className="rounded-xl border border-zinc-800 bg-zinc-900 p-5">
                <p className="text-xs font-medium uppercase tracking-wider text-zinc-400">
                  Realized P/L
                </p>
                <p
                  className={`mt-2 font-mono text-2xl font-semibold tabular-nums ${realized.colorClass}`}
                >
                  {realized.text}
                </p>
                <p className="mt-1 text-xs text-zinc-500">Closed &amp; partial sells</p>
              </div>
              <div className="rounded-xl border border-zinc-800 bg-zinc-900 p-5">
                <p className="text-xs font-medium uppercase tracking-wider text-zinc-400">
                  Total P/L
                </p>
                <p
                  className={`mt-2 font-mono text-2xl font-semibold tabular-nums ${totalPnL.colorClass}`}
                >
                  {totalPnL.text}
                </p>
                <p className="mt-1 text-xs text-zinc-500">
                  {data?.pendingOrdersCount ?? 0} pending order(s)
                </p>
              </div>
            </>
          )}
        </section>

        {!loading && data && data.portfolios.length === 0 ? (
          <div className="mt-8 rounded-xl border border-dashed border-zinc-700 bg-zinc-900/40 p-10 text-center">
            <h2 className="text-lg font-semibold text-zinc-100">
              You don&apos;t have any portfolios yet
            </h2>
            <p className="mt-2 text-sm text-zinc-400">
              Create your first investment portfolio to start holding assets and placing simulated trades.
            </p>
            <button
              type="button"
              onClick={() => setShowCreate(true)}
              className="mt-5 inline-flex h-10 items-center rounded-lg bg-emerald-500 px-5 text-sm font-medium text-white hover:bg-emerald-400"
            >
              Create your first portfolio
            </button>
          </div>
        ) : (
          <>
            {/* Portfolios & Top Positions */}
            <div className="mt-6 grid grid-cols-1 gap-6 lg:grid-cols-12">
              <section className="rounded-xl border border-zinc-800 bg-zinc-900 p-6 lg:col-span-7">
                <div className="flex items-center justify-between">
                  <h2 className="text-base font-semibold text-zinc-100">
                    My Portfolios
                  </h2>
                  <Link
                    href="/portfolios"
                    className="text-xs font-medium text-emerald-400 hover:text-emerald-300"
                  >
                    Manage all →
                  </Link>
                </div>
                <div className="mt-4 divide-y divide-zinc-800">
                  {(data?.portfolios ?? []).map((p) => {
                    const pnl = formatPnL(p.totalPnL, p.baseCurrency);
                    return (
                      <Link
                        key={p.id}
                        href={`/portfolios?id=${p.id}`}
                        className="flex items-center justify-between gap-4 py-3.5 transition-colors hover:bg-zinc-800/40 -mx-2 px-2 rounded-lg"
                      >
                        <div>
                          <div className="flex items-center gap-2">
                            <span className="font-medium text-zinc-100">
                              {p.name}
                            </span>
                            <span
                              className={`rounded-full px-2 py-0.5 text-[11px] font-medium ${
                                p.status === "ACTIVE"
                                  ? "bg-emerald-500/10 text-emerald-400"
                                  : "bg-zinc-800 text-zinc-400"
                              }`}
                            >
                              {p.status}
                            </span>
                          </div>
                          {p.notes ? (
                            <p className="mt-0.5 text-xs text-zinc-500 line-clamp-1">
                              {p.notes}
                            </p>
                          ) : null}
                        </div>
                        <div className="text-right font-mono tabular-nums">
                          <div className="text-sm font-medium text-zinc-100">
                            {formatCurrency(p.marketValue, p.baseCurrency)}
                          </div>
                          <div className={`text-xs ${pnl.colorClass}`}>
                            {pnl.text}
                          </div>
                        </div>
                      </Link>
                    );
                  })}
                </div>
              </section>

              <section className="rounded-xl border border-zinc-800 bg-zinc-900 p-6 lg:col-span-5">
                <h2 className="text-base font-semibold text-zinc-100">
                  Top Positions
                </h2>
                {!data || data.topPositions.length === 0 ? (
                  <p className="mt-4 text-sm text-zinc-500">
                    No open positions yet.{" "}
                    <Link
                      href="/trading"
                      className="text-emerald-400 hover:underline"
                    >
                      Place a trade
                    </Link>
                    .
                  </p>
                ) : (
                  <div className="mt-4 divide-y divide-zinc-800">
                    {data.topPositions.map((pos) => {
                      const pnl = formatPnL(pos.unrealizedPnL);
                      return (
                        <div
                          key={pos.id}
                          className="flex items-center justify-between gap-3 py-3"
                        >
                          <div>
                            <div className="font-medium text-zinc-100">
                              {pos.symbol}
                            </div>
                            <div className="text-xs text-zinc-500">
                              {formatQuantity(pos.quantity)} sh @{" "}
                              {formatCurrency(pos.currentPrice)}
                            </div>
                          </div>
                          <div className="text-right font-mono tabular-nums">
                            <div className="text-sm font-medium text-zinc-100">
                              {formatCurrency(pos.marketValue)}
                            </div>
                            <div className={`text-xs ${pnl.colorClass}`}>
                              {pnl.text}
                            </div>
                          </div>
                        </div>
                      );
                    })}
                  </div>
                )}
              </section>
            </div>

            {/* Recent Transactions */}
            <section className="mt-6 rounded-xl border border-zinc-800 bg-zinc-900 p-6">
              <div className="flex items-center justify-between">
                <h2 className="text-base font-semibold text-zinc-100">
                  Recent Transactions
                </h2>
                <Link
                  href="/transactions"
                  className="text-xs font-medium text-emerald-400 hover:text-emerald-300"
                >
                  View full history →
                </Link>
              </div>
              {!data || data.recentTransactions.length === 0 ? (
                <p className="mt-4 text-sm text-zinc-500">
                  No executed transactions yet.
                </p>
              ) : (
                <div className="mt-4 overflow-x-auto">
                  <table className="w-full text-left text-sm">
                    <caption className="sr-only">Recent transactions</caption>
                    <thead className="border-b border-zinc-800 text-xs uppercase text-zinc-400">
                      <tr>
                        <th scope="col" className="py-2.5 pr-4">
                          Executed At
                        </th>
                        <th scope="col" className="py-2.5 pr-4">
                          Symbol
                        </th>
                        <th scope="col" className="py-2.5 pr-4">
                          Side
                        </th>
                        <th scope="col" className="py-2.5 pr-4 text-right">
                          Quantity
                        </th>
                        <th scope="col" className="py-2.5 pr-4 text-right">
                          Price
                        </th>
                        <th scope="col" className="py-2.5 text-right">
                          Gross Amount
                        </th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-zinc-800/70">
                      {data.recentTransactions.map((tx) => (
                        <tr key={tx.id}>
                          <td className="py-3 pr-4 text-xs text-zinc-400 whitespace-nowrap">
                            {formatUtcTimestamp(tx.executedAt)}
                          </td>
                          <td className="py-3 pr-4 font-medium text-zinc-100">
                            {tx.symbol}
                          </td>
                          <td className="py-3 pr-4">
                            <span
                              className={`rounded px-2 py-0.5 text-xs font-semibold ${
                                tx.side === "BUY"
                                  ? "bg-emerald-500/10 text-emerald-400"
                                  : "bg-rose-500/10 text-rose-400"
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
                          <td className="py-3 text-right font-mono tabular-nums text-zinc-100">
                            {formatCurrency(tx.grossAmount)}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </section>
          </>
        )}
      </main>

      {/* Create Portfolio Modal */}
      {showCreate ? (
        <div
          role="dialog"
          aria-modal="true"
          aria-labelledby="create-portfolio-title"
          className="fixed inset-0 z-50 flex items-center justify-center bg-black/70 p-4"
        >
          <div className="w-full max-w-md rounded-xl border border-zinc-800 bg-zinc-900 p-6">
            <h2
              id="create-portfolio-title"
              className="text-lg font-semibold text-zinc-50"
            >
              Create Portfolio
            </h2>
            <form onSubmit={handleCreatePortfolio} className="mt-4 flex flex-col gap-4">
              {createError ? (
                <div
                  role="alert"
                  className="rounded-lg border border-red-500/40 bg-red-500/10 px-3 py-2 text-sm text-red-300"
                >
                  {createError}
                </div>
              ) : null}
              <div>
                <label
                  htmlFor="dash-portfolio-name"
                  className="block text-sm font-medium text-zinc-200"
                >
                  Name *
                </label>
                <input
                  id="dash-portfolio-name"
                  type="text"
                  maxLength={128}
                  value={name}
                  onChange={(e) => setName(e.target.value)}
                  placeholder="Long-Term Growth"
                  className="mt-1.5 h-10 w-full rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-sm text-zinc-100 focus:border-emerald-500 focus:outline-none"
                  disabled={creating}
                />
              </div>
              <div>
                <label
                  htmlFor="dash-portfolio-notes"
                  className="block text-sm font-medium text-zinc-200"
                >
                  Notes
                </label>
                <textarea
                  id="dash-portfolio-notes"
                  maxLength={512}
                  rows={3}
                  value={notes}
                  onChange={(e) => setNotes(e.target.value)}
                  placeholder="Core US equities and ETFs"
                  className="mt-1.5 w-full rounded-lg border border-zinc-700 bg-zinc-950 p-3 text-sm text-zinc-100 focus:border-emerald-500 focus:outline-none"
                  disabled={creating}
                />
              </div>
              <div className="mt-2 flex justify-end gap-3">
                <button
                  type="button"
                  onClick={() => setShowCreate(false)}
                  disabled={creating}
                  className="h-10 rounded-lg border border-zinc-700 px-4 text-sm font-medium text-zinc-300 hover:bg-zinc-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={creating}
                  className="inline-flex h-10 items-center gap-2 rounded-lg bg-emerald-500 px-4 text-sm font-medium text-white hover:bg-emerald-400 disabled:opacity-60"
                >
                  {creating ? <Spinner /> : null}
                  Create
                </button>
              </div>
            </form>
          </div>
        </div>
      ) : null}
    </div>
  );
}

export function DashboardClient() {
  return (
    <RequireAuth>
      <DashboardWorkspace />
    </RequireAuth>
  );
}
