"use client";

import * as React from "react";

import type { Branch } from "@/types/eduledger";
import { eduLedgerApi } from "@/services/eduledger";

const STORAGE_KEY = "eduledger.selectedBranch";

type BranchContextValue = {
  branches: Branch[];
  activeBranchId: string;
  activeBranch: Branch | null;
  loading: boolean;
  error: string;
  setActiveBranchId: (id: string) => void;
  refreshBranches: () => Promise<void>;
};

const BranchContext = React.createContext<BranchContextValue | null>(null);

export function BranchProvider({ children }: { children: React.ReactNode }) {
  const [branches, setBranches] = React.useState<Branch[]>([]);
  const [activeBranchId, setActiveBranchIdState] = React.useState("");
  const [loading, setLoading] = React.useState(true);
  const [error, setError] = React.useState("");

  const refreshBranches = React.useCallback(async () => {
    setLoading(true);
    try {
      const items = await eduLedgerApi.getBranches();
      const active = items.filter((b) => b.isActive);
      const saved = typeof window !== "undefined" ? window.localStorage.getItem(STORAGE_KEY) : null;
      const selected = active.find((b) => b.id === saved)?.id ?? active[0]?.id ?? "";
      setBranches(active);
      setActiveBranchIdState(selected);
      if (selected) window.localStorage.setItem(STORAGE_KEY, selected);
      setError("");
    } catch (e) {
      setError(e instanceof Error ? e.message : "Could not load branch list.");
    } finally {
      setLoading(false);
    }
  }, []);

  React.useEffect(() => {
    void refreshBranches();
  }, [refreshBranches]);

  const setActiveBranchId = React.useCallback((id: string) => {
    setActiveBranchIdState(id);
    if (typeof window !== "undefined") window.localStorage.setItem(STORAGE_KEY, id);
  }, []);

  const activeBranch = branches.find((b) => b.id === activeBranchId) ?? null;

  return (
    <BranchContext.Provider value={{ branches, activeBranchId, activeBranch, loading, error, setActiveBranchId, refreshBranches }}>
      {children}
    </BranchContext.Provider>
  );
}

export function useBranch() {
  const ctx = React.useContext(BranchContext);
  if (!ctx) throw new Error("useBranch must be used within BranchProvider");
  return ctx;
}
