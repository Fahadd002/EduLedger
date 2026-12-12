"use client";

import { BranchProvider } from "@/providers/branch-provider";
import { ErrorBoundary } from "@/components/error-boundary";

export function DashboardProviders({ children }: { children: React.ReactNode }) {
  return (
    <BranchProvider>
      <ErrorBoundary>{children}</ErrorBoundary>
    </BranchProvider>
  );
}
