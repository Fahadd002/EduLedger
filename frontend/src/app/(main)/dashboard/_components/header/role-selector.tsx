"use client";

import * as React from "react";

import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";

const STORAGE_KEY = "eduledger.role";
export type AppRole = "admin" | "cashier";

export function getStoredRole(): AppRole {
  if (typeof window === "undefined") return "cashier";
  return window.sessionStorage.getItem(STORAGE_KEY) === "admin" ? "admin" : "cashier";
}

export function RoleSelector() {
  const [role, setRole] = React.useState<AppRole>("cashier");

  React.useEffect(() => {
    const saved = getStoredRole();
    setRole(saved);
  }, []);

  const change = (value: string) => {
    const next: AppRole = value === "admin" ? "admin" : "cashier";
    setRole(next);
    window.sessionStorage.setItem(STORAGE_KEY, next);
    window.dispatchEvent(new CustomEvent("eduledger:role-change", { detail: next }));
  };

  return (
    <Select value={role} onValueChange={change}>
      <SelectTrigger aria-label="Active role" className="h-8 w-[120px]">
        <SelectValue placeholder="Role" />
      </SelectTrigger>
      <SelectContent>
        <SelectItem value="admin">Admin</SelectItem>
        <SelectItem value="cashier">Cashier</SelectItem>
      </SelectContent>
    </Select>
  );
}
