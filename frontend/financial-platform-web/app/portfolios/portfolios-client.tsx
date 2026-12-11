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
import { formatCurrency, formatPnL, formatQuantity } from "@/lib/format";
import {
  createPortfolio,
  fetchPortfolioDetail,
  fetchPortfolioPositions,
  fetchPortfolios,
  updatePortfolio,
  updatePortfolioStatus,
  type PortfolioDetail,
  type PortfolioSummary,
  type PositionItem,
} from "@/lib/trading-api";

function PortfoliosWorkspace() {
  const { token } = useAuth();
  const searchParams = useSearchParams();
  const initialId = searchParams.get("id");

  const [portfolios, setPortfolios] = useState<PortfolioSummary[]>([]);
  const [selectedId, setSelectedId] = useState<string | null>(initialId);
  const [detail, setDetail] = useState<PortfolioDetail | null>(null);
  const [positions, setPositions] = useState<PositionItem[]>([]);
  const [includeClosed, setIncludeClosed] = useState(false);

  const [loadingList, setLoadingList] = useState(true);
  const [loadingDetail, setLoadingDetail] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Create / Edit modal state
  const [modalMode, setModalMode] = useState<"create" | "edit" | null>(null);
  const [formName, setFormName] = useState("");
  const [formNotes, setFormNotes] = useState("");
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  const loadList = useCallback(async () => {
    if (!token) return;
    setLoadingList(true);
    setError(null);
    try {
      const list = await fetchPortfolios(token);
      setPortfolios(list);
      setSelectedId((prev) => {
        if (prev && list.some((p) => p.id === prev)) return prev;
        return list[0]?.id ?? null;
      });
    } catch (err) {
      setError(
        err instanceof ApiRequestError
          ? err.message
          : "Failed to load portfolios.",
      );
    } finally {
      setLoadingList(false);
    }
  }, [token]);

  const loadSelected = useCallback(async () => {
    if (!token || !selectedId) {
      setDetail(null);
      setPositions([]);
      return;
    }
    setLoadingDetail(true);
    setError(null);
    try {
      const [d, pos] = await Promise.all([
        fetchPortfolioDetail(token, selectedId),
        fetchPortfolioPositions(token, selectedId, includeClosed),
      ]);
      setDetail(d);
      setPositions(pos);
    } catch (err) {
      setError(
        err instanceof ApiRequestError
          ? err.message
          : "Failed to load portfolio details.",
      );
    } finally {
      setLoadingDetail(false);
    }
  }, [token, selectedId, includeClosed]);

  useEffect(() => {
    const id = setTimeout(() => {
      void loadList();
    }, 0);
    return () => clearTimeout(id);
  }, [loadList]);

  useEffect(() => {
    const id = setTimeout(() => {
      void loadSelected();
    }, 0);
    return () => clearTimeout(id);
  }, [loadSelected]);

  function openCreateModal() {
    setFormName("");
    setFormNotes("");
    setFormError(null);
    setModalMode("create");
  }

  function openEditModal() {
    if (!detail) return;
    setFormName(detail.name);
    setFormNotes(detail.notes ?? "");
    setFormError(null);
    setModalMode("edit");
  }

  async function handleSaveModal(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (!token) return;
    setFormError(null);
    if (!formName.trim()) {
      setFormError("Portfolio name is required.");
      return;
    }

    setSaving(true);
    try {
      if (modalMode === "create") {
        const created = await createPortfolio(token, {
          name: formName.trim(),
          baseCurrency: "USD",
          notes: formNotes.trim() || null,
        });
        setModalMode(null);
        await loadList();
        setSelectedId(created.id);
      } else if (modalMode === "edit" && detail) {
        await updatePortfolio(token, detail.id, {
          name: formName.trim(),
          notes: formNotes.trim() || null,
        });
        setModalMode(null);
        await Promise.all([loadList(), loadSelected()]);
      }
    } catch (err) {
      setFormError(
        err instanceof ApiRequestError ? err.message : "Failed to save portfolio.",
      );
    } finally {
      setSaving(false);
    }
  }

  async function handleToggleStatus() {
    if (!token || !detail) return;
    const nextStatus = detail.status === "ACTIVE" ? "DISABLED" : "ACTIVE";
    if (
      nextStatus === "DISABLED" &&
      !window.confirm(
        "Disable this portfolio? Disabled portfolios cannot accept new orders.",
      )
    ) {
      return;
    }

    try {
      await updatePortfolioStatus(token, detail.id, nextStatus);
      await Promise.all([loadList(), loadSelected()]);
    } catch (err) {
      setError(
        err instanceof ApiRequestError
          ? err.message
          : "Failed to update portfolio status.",
      );
    }
  }

  const unrealized = formatPnL(detail?.unrealizedPnL ?? 0, detail?.baseCurrency);
  const realized = formatPnL(detail?.realizedPnL ?? 0, detail?.baseCurrency);

  return (
    <div className="min-h-screen bg-zinc-950 text-zinc-100">
      <AppNav />
      <main className="mx-auto w-full max-w-7xl px-4 py-8 sm:px-6">
        {error ? (
          <div
            role="alert"
            className="mb-6 flex items-center justify-between gap-4 rounded-xl border border-red-500/40 bg-red-500/10 px-4 py-3 text-sm text-red-300"
          >
            <span>{error}</span>
            <button
              type="button"
              onClick={loadList}
              className="rounded-md border border-red-400/40 px-3 py-1 text-xs font-medium hover:bg-red-500/20"
            >
              Retry
            </button>
          </div>
        ) : null}

        {loadingList ? (
          <div className="h-64 animate-pulse rounded-xl border border-zinc-800 bg-zinc-900/50" />
        ) : portfolios.length === 0 ? (
          <div className="rounded-xl border border-dashed border-zinc-700 bg-zinc-900/40 p-10 text-center">
            <h1 className="text-xl font-semibold text-zinc-100">
              No portfolios yet
            </h1>
            <p className="mt-2 text-sm text-zinc-400">
              Create a portfolio to track positions and start trading.
            </p>
            <button
              type="button"
              onClick={openCreateModal}
              className="mt-5 inline-flex h-10 items-center rounded-lg bg-emerald-500 px-5 text-sm font-medium text-white hover:bg-emerald-400"
            >
              + Create Portfolio
            </button>
          </div>
        ) : (
          <div className="grid grid-cols-1 gap-6 md:grid-cols-12">
            {/* Sidebar */}
            <aside className="md:col-span-4 lg:col-span-3">
              <div className="rounded-xl border border-zinc-800 bg-zinc-900 p-4">
                <div className="flex items-center justify-between">
                  <h2 className="text-xs font-semibold uppercase tracking-wider text-zinc-400">
                    Portfolios
                  </h2>
                  <button
                    type="button"
                    onClick={openCreateModal}
                    className="rounded-md bg-emerald-500 px-2.5 py-1 text-xs font-medium text-white hover:bg-emerald-400"
                  >
                    + New
                  </button>
                </div>

                {/* Mobile selector */}
                <select
                  aria-label="Select portfolio"
                  value={selectedId ?? ""}
                  onChange={(e) => setSelectedId(e.target.value)}
                  className="mt-3 h-10 w-full rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-sm text-zinc-100 md:hidden"
                >
                  {portfolios.map((p) => (
                    <option key={p.id} value={p.id}>
                      {p.name} ({p.status})
                    </option>
                  ))}
                </select>

                {/* Desktop list */}
                <ul className="mt-3 hidden flex-col gap-1.5 md:flex">
                  {portfolios.map((p) => {
                    const active = p.id === selectedId;
                    return (
                      <li key={p.id}>
                        <button
                          type="button"
                          onClick={() => setSelectedId(p.id)}
                          className={`w-full rounded-lg border p-3 text-left transition-colors ${
                            active
                              ? "border-emerald-500/40 bg-emerald-500/10 text-zinc-50"
                              : "border-transparent hover:bg-zinc-800/60 text-zinc-300"
                          }`}
                        >
                          <div className="flex items-center justify-between gap-2">
                            <span className="truncate text-sm font-medium">
                              {p.name}
                            </span>
                            <span
                              className={`rounded-full px-2 py-0.5 text-[10px] font-medium ${
                                p.status === "ACTIVE"
                                  ? "bg-emerald-500/10 text-emerald-400"
                                  : "bg-zinc-800 text-zinc-400"
                              }`}
                            >
                              {p.status}
                            </span>
                          </div>
                          <div className="mt-1 font-mono text-xs tabular-nums text-zinc-400">
                            {formatCurrency(p.marketValue, p.baseCurrency)}
                          </div>
                        </button>
                      </li>
                    );
                  })}
                </ul>
              </div>
            </aside>

            {/* Detail Workspace */}
            <section className="md:col-span-8 lg:col-span-9">
              {loadingDetail || !detail ? (
                <div className="h-64 animate-pulse rounded-xl border border-zinc-800 bg-zinc-900/50" />
              ) : (
                <div className="flex flex-col gap-6">
                  {/* Header */}
                  <div className="rounded-xl border border-zinc-800 bg-zinc-900 p-6">
                    <div className="flex flex-wrap items-start justify-between gap-4">
                      <div>
                        <div className="flex items-center gap-3">
                          <h1 className="text-2xl font-semibold text-zinc-50">
                            {detail.name}
                          </h1>
                          <span
                            className={`rounded-full px-2.5 py-0.5 text-xs font-medium ${
                              detail.status === "ACTIVE"
                                ? "bg-emerald-500/10 text-emerald-400"
                                : "bg-zinc-800 text-zinc-400"
                            }`}
                          >
                            {detail.status}
                          </span>
                        </div>
                        {detail.notes ? (
                          <p className="mt-1 text-sm text-zinc-400">
                            {detail.notes}
                          </p>
                        ) : null}
                      </div>

                      <div className="flex flex-wrap items-center gap-2">
                        <button
                          type="button"
                          onClick={openEditModal}
                          className="h-9 rounded-lg border border-zinc-700 px-3 text-xs font-medium text-zinc-200 hover:bg-zinc-800"
                        >
                          Edit
                        </button>
                        <button
                          type="button"
                          onClick={handleToggleStatus}
                          className="h-9 rounded-lg border border-zinc-700 px-3 text-xs font-medium text-zinc-200 hover:bg-zinc-800"
                        >
                          {detail.status === "ACTIVE" ? "Disable" : "Activate"}
                        </button>
                        <Link
                          href={`/trading?portfolioId=${detail.id}`}
                          className="inline-flex h-9 items-center rounded-lg bg-emerald-500 px-3.5 text-xs font-medium text-white hover:bg-emerald-400"
                        >
                          Trade
                        </Link>
                      </div>
                    </div>

                    <div className="mt-6 grid grid-cols-2 gap-4 border-t border-zinc-800 pt-5 sm:grid-cols-4">
                      <div>
                        <p className="text-xs text-zinc-400">Market Value</p>
                        <p className="mt-1 font-mono text-lg font-semibold tabular-nums">
                          {formatCurrency(detail.marketValue, detail.baseCurrency)}
                        </p>
                      </div>
                      <div>
                        <p className="text-xs text-zinc-400">Cost Basis</p>
                        <p className="mt-1 font-mono text-lg font-semibold tabular-nums">
                          {formatCurrency(detail.costBasis, detail.baseCurrency)}
                        </p>
                      </div>
                      <div>
                        <p className="text-xs text-zinc-400">Unrealized P/L</p>
                        <p
                          className={`mt-1 font-mono text-lg font-semibold tabular-nums ${unrealized.colorClass}`}
                        >
                          {unrealized.text}
                        </p>
                      </div>
                      <div>
                        <p className="text-xs text-zinc-400">Realized P/L</p>
                        <p
                          className={`mt-1 font-mono text-lg font-semibold tabular-nums ${realized.colorClass}`}
                        >
                          {realized.text}
                        </p>
                      </div>
                    </div>
                  </div>

                  {/* Positions */}
                  <div className="rounded-xl border border-zinc-800 bg-zinc-900 p-6">
                    <div className="flex flex-wrap items-center justify-between gap-3">
                      <h2 className="text-base font-semibold text-zinc-100">
                        Positions
                      </h2>
                      <label className="flex cursor-pointer items-center gap-2 text-xs text-zinc-300">
                        <input
                          type="checkbox"
                          checked={includeClosed}
                          onChange={(e) => setIncludeClosed(e.target.checked)}
                          className="h-4 w-4 rounded border-zinc-600 bg-zinc-950 accent-emerald-500"
                        />
                        Include closed
                      </label>
                    </div>

                    {positions.length === 0 ? (
                      <div className="mt-6 rounded-lg border border-dashed border-zinc-800 p-6 text-center">
                        <p className="text-sm text-zinc-400">
                          No positions in this portfolio yet.
                        </p>
                        <Link
                          href={`/trading?portfolioId=${detail.id}`}
                          className="mt-3 inline-flex h-9 items-center rounded-lg bg-emerald-500 px-4 text-xs font-medium text-white hover:bg-emerald-400"
                        >
                          Place your first order
                        </Link>
                      </div>
                    ) : (
                      <div className="mt-4 overflow-x-auto">
                        <table className="w-full text-left text-sm">
                          <caption className="sr-only">Portfolio positions</caption>
                          <thead className="border-b border-zinc-800 text-xs uppercase text-zinc-400">
                            <tr>
                              <th scope="col" className="py-2.5 pr-4">Symbol</th>
                              <th scope="col" className="py-2.5 pr-4 text-right">Qty</th>
                              <th scope="col" className="py-2.5 pr-4 text-right">Avg Cost</th>
                              <th scope="col" className="py-2.5 pr-4 text-right">Cur Price</th>
                              <th scope="col" className="py-2.5 pr-4 text-right">Market Value</th>
                              <th scope="col" className="py-2.5 pr-4 text-right">Unrealized P/L</th>
                              <th scope="col" className="py-2.5 text-right">Realized P/L</th>
                            </tr>
                          </thead>
                          <tbody className="divide-y divide-zinc-800/70">
                            {positions.map((pos) => {
                              const u = formatPnL(pos.unrealizedPnL);
                              const r = formatPnL(pos.realizedPnL);
                              return (
                                <tr
                                  key={pos.id}
                                  className={pos.isClosed ? "text-zinc-500" : ""}
                                >
                                  <td className="py-3 pr-4 font-medium">
                                    <div className="flex items-center gap-2">
                                      <span>{pos.symbol}</span>
                                      {pos.isClosed ? (
                                        <span className="rounded bg-zinc-800 px-1.5 py-0.5 text-[10px] text-zinc-400">
                                          CLOSED
                                        </span>
                                      ) : null}
                                    </div>
                                  </td>
                                  <td className="py-3 pr-4 text-right font-mono tabular-nums">
                                    {formatQuantity(pos.quantity)}
                                  </td>
                                  <td className="py-3 pr-4 text-right font-mono tabular-nums">
                                    {pos.averageEntryPrice !== null
                                      ? formatCurrency(pos.averageEntryPrice)
                                      : "—"}
                                  </td>
                                  <td className="py-3 pr-4 text-right font-mono tabular-nums">
                                    {formatCurrency(pos.currentPrice)}
                                  </td>
                                  <td className="py-3 pr-4 text-right font-mono tabular-nums">
                                    {formatCurrency(pos.marketValue)}
                                  </td>
                                  <td className={`py-3 pr-4 text-right font-mono tabular-nums ${u.colorClass}`}>
                                    {u.text}
                                  </td>
                                  <td className={`py-3 text-right font-mono tabular-nums ${r.colorClass}`}>
                                    {r.text}
                                  </td>
                                </tr>
                              );
                            })}
                          </tbody>
                        </table>
                      </div>
                    )}
                  </div>
                </div>
              )}
            </section>
          </div>
        )}
      </main>

      {modalMode ? (
        <div
          role="dialog"
          aria-modal="true"
          aria-labelledby="portfolio-modal-title"
          className="fixed inset-0 z-50 flex items-center justify-center bg-black/70 p-4"
        >
          <div className="w-full max-w-md rounded-xl border border-zinc-800 bg-zinc-900 p-6">
            <h2
              id="portfolio-modal-title"
              className="text-lg font-semibold text-zinc-50"
            >
              {modalMode === "create" ? "Create Portfolio" : "Edit Portfolio"}
            </h2>
            <form onSubmit={handleSaveModal} className="mt-4 flex flex-col gap-4">
              {formError ? (
                <div
                  role="alert"
                  className="rounded-lg border border-red-500/40 bg-red-500/10 px-3 py-2 text-sm text-red-300"
                >
                  {formError}
                </div>
              ) : null}
              <div>
                <label
                  htmlFor="portfolio-modal-name"
                  className="block text-sm font-medium text-zinc-200"
                >
                  Name *
                </label>
                <input
                  id="portfolio-modal-name"
                  type="text"
                  maxLength={128}
                  value={formName}
                  onChange={(e) => setFormName(e.target.value)}
                  className="mt-1.5 h-10 w-full rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-sm text-zinc-100 focus:border-emerald-500 focus:outline-none"
                  disabled={saving}
                />
              </div>
              <div>
                <label
                  htmlFor="portfolio-modal-notes"
                  className="block text-sm font-medium text-zinc-200"
                >
                  Notes
                </label>
                <textarea
                  id="portfolio-modal-notes"
                  maxLength={512}
                  rows={3}
                  value={formNotes}
                  onChange={(e) => setFormNotes(e.target.value)}
                  className="mt-1.5 w-full rounded-lg border border-zinc-700 bg-zinc-950 p-3 text-sm text-zinc-100 focus:border-emerald-500 focus:outline-none"
                  disabled={saving}
                />
              </div>
              <div className="mt-2 flex justify-end gap-3">
                <button
                  type="button"
                  onClick={() => setModalMode(null)}
                  disabled={saving}
                  className="h-10 rounded-lg border border-zinc-700 px-4 text-sm font-medium text-zinc-300 hover:bg-zinc-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={saving}
                  className="inline-flex h-10 items-center gap-2 rounded-lg bg-emerald-500 px-4 text-sm font-medium text-white hover:bg-emerald-400 disabled:opacity-60"
                >
                  {saving ? <Spinner /> : null}
                  {modalMode === "create" ? "Create" : "Save"}
                </button>
              </div>
            </form>
          </div>
        </div>
      ) : null}
    </div>
  );
}

export function PortfoliosClient() {
  return (
    <RequireAuth>
      <Suspense
        fallback={
          <div className="flex min-h-screen items-center justify-center bg-zinc-950 text-sm text-zinc-400">
            Loading portfolios…
          </div>
        }
      >
        <PortfoliosWorkspace />
      </Suspense>
    </RequireAuth>
  );
}
