"use client";

import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { useBranch } from "@/providers/branch-provider";

export function BranchSelector() {
  const { branches, activeBranchId, loading, error, setActiveBranchId } = useBranch();

  if (error) return <span className="text-destructive text-xs" title={error}>Branch unavailable</span>;
  if (loading) return <span className="text-muted-foreground text-xs">Loading branches...</span>;
  if (branches.length === 0) return <span className="text-muted-foreground text-xs">No branch</span>;

  return (
    <Select value={activeBranchId} onValueChange={setActiveBranchId}>
      <SelectTrigger aria-label="Active branch" className="h-8 w-[180px]">
        <SelectValue placeholder="Select branch" />
      </SelectTrigger>
      <SelectContent>
        {branches.map((branch) => (
          <SelectItem key={branch.id} value={branch.id}>
            {branch.code} - {branch.name}
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}
