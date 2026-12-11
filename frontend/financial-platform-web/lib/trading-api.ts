import { getJson, postJson } from "@/lib/api";

export interface PortfolioSummary {
  id: string;
  userId: string;
  name: string;
  baseCurrency: string;
  status: "ACTIVE" | "DISABLED";
  notes: string | null;
  marketValue: number;
  unrealizedPnL: number;
  realizedPnL: number;
  totalPnL: number;
  createdAt: string;
}

export interface PositionItem {
  id: string;
  portfolioId: string;
  assetId: string;
  symbol: string;
  assetName: string;
  quantity: number;
  averageEntryPrice: number | null;
  currentPrice: number;
  marketValue: number;
  costBasis: number;
  unrealizedPnL: number;
  unrealizedPnLPercent: number;
  realizedPnL: number;
  isClosed: boolean;
}

export interface PortfolioDetail {
  id: string;
  name: string;
  baseCurrency: string;
  status: "ACTIVE" | "DISABLED";
  notes: string | null;
  marketValue: number;
  costBasis: number;
  unrealizedPnL: number;
  realizedPnL: number;
  totalPnL: number;
  positions: PositionItem[];
  createdAt: string;
  updatedAt: string | null;
}

export interface AssetItem {
  id: string;
  symbol: string;
  name: string;
  assetType: "STOCK" | "ETF";
  currentPrice: number;
  currency: string;
  priceUpdatedAt: string;
  status: "ACTIVE" | "INACTIVE";
}

export interface ExecutionSummary {
  executionId: string;
  transactionId: string;
  executedQuantity: number;
  executionPrice: number;
  grossAmount: number;
  fee: number;
  executedAt: string;
}

export interface OrderDetail {
  id: string;
  portfolioId: string;
  assetId: string;
  symbol: string;
  side: "BUY" | "SELL";
  orderType: "MARKET" | "LIMIT";
  quantity: number;
  limitPrice: number | null;
  filledQuantity: number;
  remainingQuantity: number;
  status: "PENDING" | "PROCESSING" | "FILLED" | "REJECTED" | "CANCELLED";
  rejectionReason: string | null;
  createdAt: string;
  completedAt: string | null;
  execution: ExecutionSummary | null;
}

export interface TransactionItem {
  id: string;
  orderId: string;
  executionId: string;
  portfolioId: string;
  assetId: string;
  symbol: string;
  assetName: string;
  side: "BUY" | "SELL";
  quantity: number;
  price: number;
  grossAmount: number;
  fee: number;
  netAmount: number;
  executedAt: string;
}

export interface InvestorDashboard {
  baseCurrency: string;
  totalPortfolios: number;
  activePortfolios: number;
  totalMarketValue: number;
  totalCostBasis: number;
  totalUnrealizedPnL: number;
  totalRealizedPnL: number;
  totalPnL: number;
  pendingOrdersCount: number;
  portfolios: PortfolioSummary[];
  topPositions: PositionItem[];
  recentTransactions: TransactionItem[];
}

export function fetchDashboardOverview(token: string) {
  return getJson<InvestorDashboard>("/api/dashboard/overview", token);
}

export function fetchPortfolios(token: string) {
  return getJson<PortfolioSummary[]>("/api/account/list", token);
}

export function fetchPortfolioDetail(token: string, portfolioId: string) {
  return getJson<PortfolioDetail>(`/api/account/${portfolioId}`, token);
}

export function fetchPortfolioPositions(
  token: string,
  portfolioId: string,
  includeClosed = false,
) {
  return getJson<PositionItem[]>(
    `/api/account/${portfolioId}/positions?includeClosed=${includeClosed}`,
    token,
  );
}

export function createPortfolio(
  token: string,
  payload: { name: string; baseCurrency?: string; notes?: string | null },
) {
  return postJson<PortfolioSummary>("/api/account/create", payload, token);
}

export function updatePortfolio(
  token: string,
  portfolioId: string,
  payload: { name: string; notes?: string | null },
) {
  return postJson<PortfolioSummary>(
    `/api/account/${portfolioId}/update`,
    payload,
    token,
  );
}

export function updatePortfolioStatus(
  token: string,
  portfolioId: string,
  status: "ACTIVE" | "DISABLED",
) {
  return postJson<PortfolioSummary>(
    `/api/account/${portfolioId}/status`,
    { status },
    token,
  );
}

export function fetchAssets(
  token: string,
  params: { search?: string; assetType?: string; status?: string } = {},
) {
  const qs = new URLSearchParams();
  if (params.search) qs.set("search", params.search);
  if (params.assetType) qs.set("assetType", params.assetType);
  if (params.status) qs.set("status", params.status);
  const query = qs.toString();
  return getJson<AssetItem[]>(`/api/asset/list${query ? `?${query}` : ""}`, token);
}

export function placeOrder(
  token: string,
  payload: {
    portfolioId: string;
    symbol: string;
    side: "BUY" | "SELL";
    orderType: "MARKET" | "LIMIT";
    quantity: number;
    limitPrice?: number | null;
    autoExecute?: boolean;
  },
) {
  return postJson<OrderDetail>("/api/order/place", payload, token);
}

export function executeOrder(token: string, orderId: string) {
  return postJson<OrderDetail>(`/api/order/${orderId}/execute`, {}, token);
}

export function cancelOrder(token: string, orderId: string) {
  return postJson<OrderDetail>(`/api/order/${orderId}/cancel`, {}, token);
}

export function fetchOrders(
  token: string,
  params: { portfolioId: string; status?: string; symbol?: string },
) {
  const qs = new URLSearchParams({ portfolioId: params.portfolioId });
  if (params.status) qs.set("status", params.status);
  if (params.symbol) qs.set("symbol", params.symbol);
  return getJson<OrderDetail[]>(`/api/order/list?${qs.toString()}`, token);
}

export function fetchTransactions(
  token: string,
  params: {
    portfolioId: string;
    symbol?: string;
    side?: string;
    from?: string;
    to?: string;
  },
) {
  const qs = new URLSearchParams({ portfolioId: params.portfolioId });
  if (params.symbol) qs.set("symbol", params.symbol);
  if (params.side) qs.set("side", params.side);
  if (params.from) qs.set("from", params.from);
  if (params.to) qs.set("to", params.to);
  return getJson<TransactionItem[]>(`/api/transaction/list?${qs.toString()}`, token);
}

export function fetchTransactionDetail(token: string, transactionId: string) {
  return getJson<TransactionItem>(`/api/transaction/${transactionId}`, token);
}
