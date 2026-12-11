"use client";

import * as React from "react";

import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { eduLedgerApi } from "@/services/eduledger";
import type { Branch } from "@/types/eduledger";

const STORAGE_KEY = "eduledger.selectedBranch";

export function BranchSelector() {
  const [branches, setBranches] = React.useState<Branch[]>([]);
  const [selectedId, setSelectedId] = React.useState("");
  const [error, setError] = React.useState("");

  React.useEffect(() => {
    let active = true;
    eduLedgerApi.getBranches()
      .then((items) => {
        if (!active) return;
        const activeBranches = items.filter((branch) => branch.isActive);
        const saved = window.sessionStorage.getItem(STORAGE_KEY);
        const selected = activeBranches.find((branch) => branch.id === saved)?.id ?? activeBranches[0]?.id ?? "";
        setBranches(activeBranches);
        setSelectedId(selected);
        if (selected) window.sessionStorage.setItem(STORAGE_KEY, selected);
      })
      .catch((reason: unknown) => {
        if (active) setError(reason instanceof Error ? reason.message : "Could not load branches.");
      });
    return () => {
      active = false;
    };
  }, []);

  const changeBranch = (branchId: string) => {
    setSelectedId(branchId);
    window.sessionStorage.setItem(STORAGE_KEY, branchId);
    window.dispatchEvent(new CustomEvent("eduledger:branch-change", { detail: branchId }));
  };

  if (error) return <span className="text-destructive text-xs" title={error}>Branch unavailable</span>;
  if (branches.length === 0) return null;

  return (
    <Select value={selectedId} onValueChange={changeBranch}>
      <SelectTrigger aria-label="Active branch" className="h-8 w-[170px]">
        <SelectValue placeholder="Select branch" />
      </SelectTrigger>
      <SelectContent>
        {branches.map((branch) => <SelectItem key={branch.id} value={branch.id}>{branch.name}</SelectItem>)}
      </SelectContent>
    </Select>
  );
}
