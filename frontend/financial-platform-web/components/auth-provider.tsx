"use client";

import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
} from "react";
import type { ReactNode } from "react";
import {
  clearSession,
  loadSession,
  loginRequest,
  logoutRequest,
  registerRequest,
  subscribeSessionChange,
} from "@/lib/auth";
import type { AuthSession, AuthUser, RegisterInput } from "@/lib/auth";

interface AuthContextValue {
  user: AuthUser | null;
  token: string | null;
  isAuthenticated: boolean;
  isHydrated: boolean;
  login: (email: string, password: string) => Promise<AuthSession>;
  register: (input: RegisterInput) => Promise<AuthSession>;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<AuthSession | null>(null);
  const [isHydrated, setIsHydrated] = useState(false);

  useEffect(() => {
    const unsubscribe = subscribeSessionChange((next) => {
      setSession(next);
    });
    const id = setTimeout(() => {
      const stored = loadSession();
      if (stored) {
        setSession(stored);
      }
      setIsHydrated(true);
    }, 0);
    return () => {
      clearTimeout(id);
      unsubscribe();
    };
  }, []);

  const login = useCallback(async (email: string, password: string) => {
    const next = await loginRequest(email, password);
    setSession(next);
    return next;
  }, []);

  const register = useCallback(async (input: RegisterInput) => {
    const next = await registerRequest(input);
    setSession(next);
    return next;
  }, []);

  const logout = useCallback(async () => {
    const refreshToken = session?.refreshToken ?? null;
    setSession(null);
    clearSession();
    await logoutRequest(refreshToken);
  }, [session?.refreshToken]);

  const value = useMemo<AuthContextValue>(
    () => ({
      user: session?.user ?? null,
      token: session?.token ?? null,
      isAuthenticated: session !== null,
      isHydrated,
      login,
      register,
      logout,
    }),
    [session, isHydrated, login, register, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error("useAuth must be used within an <AuthProvider>.");
  }
  return ctx;
}
