"use client";

import { useRouter } from "next/navigation";
import { useEffect } from "react";
import type { ReactNode } from "react";
import { useAuth } from "@/components/auth-provider";

export function RequireAuth({ children }: { children: ReactNode }) {
  const router = useRouter();
  const { isAuthenticated, isHydrated, token } = useAuth();

  useEffect(() => {
    if (isHydrated && (!isAuthenticated || !token)) {
      router.replace("/login");
    }
  }, [isHydrated, isAuthenticated, token, router]);

  if (!isHydrated || !isAuthenticated || !token) {
    return (
      <div className="flex min-h-screen items-center justify-center bg-zinc-950 text-sm text-zinc-400">
        Loading workspace…
      </div>
    );
  }

  return <>{children}</>;
}
