export function formatCurrency(value: number, currency = "USD"): string {
  return new Intl.NumberFormat("en-US", {
    style: "currency",
    currency,
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  }).format(value);
}

export function formatQuantity(value: number): string {
  return new Intl.NumberFormat("en-US", {
    minimumFractionDigits: 0,
    maximumFractionDigits: 8,
  }).format(value);
}

export function formatPercent(value: number): string {
  const sign = value > 0 ? "+" : "";
  return `${sign}${value.toFixed(2)}%`;
}

export function formatPnL(value: number, currency = "USD"): {
  text: string;
  colorClass: string;
} {
  if (value > 0) {
    return {
      text: `▲ +${formatCurrency(value, currency)}`,
      colorClass: "text-emerald-400",
    };
  }
  if (value < 0) {
    return {
      text: `▼ -${formatCurrency(Math.abs(value), currency)}`,
      colorClass: "text-red-400",
    };
  }
  return {
    text: `— ${formatCurrency(0, currency)}`,
    colorClass: "text-zinc-400",
  };
}

export function formatUtcTimestamp(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) {
    return iso;
  }
  return date.toISOString().replace("T", " ").slice(0, 19) + " UTC";
}
