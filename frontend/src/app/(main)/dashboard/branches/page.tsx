"use client";

import * as React from "react";
import { toast } from "sonner";

import { FieldError, FormLabel } from "@/components/forms/form-field";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { branchSchema, zodFieldErrors } from "@/lib/validation";
import { eduLedgerApi } from "@/services/eduledger";
import { apiRequestRaw } from "@/lib/api";
import type { ApiResponse } from "@/types/eduledger";
import type { Branch } from "@/types/eduledger";

export default function BranchesPage() {
  const [branches, setBranches] = React.useState<Branch[]>([]);
  const [page, setPage] = React.useState(1);
  const pageSize = 10;
  const [branchName, setBranchName] = React.useState("");
  const [address, setAddress] = React.useState("");
  const [busy, setBusy] = React.useState(false);
  const [branchErrors, setBranchErrors] = React.useState<Record<string, string>>({});

  const [total, setTotal] = React.useState(0);
  const load = React.useCallback(async (nextPage: number) => {
    try {
      const res = await apiRequestRaw<Branch[]>("get", "/branches/paged", undefined, { params: { PageIndex: nextPage, PageSize: pageSize } });
      setBranches(res.data ?? []);
      const meta = (res.meta ?? {}) as { total?: number };
      setTotal(meta.total ?? (res.data ?? []).length);
      setPage(nextPage);
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not load branches.");
    }
  }, []);

  React.useEffect(() => { void load(1); }, [load]);
  const totalPages = Math.max(1, Math.ceil(total / pageSize));
  const paged = branches;

  const createBranch = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const validation = branchSchema.safeParse({ name: branchName, address });
    if (!validation.success) { setBranchErrors(zodFieldErrors(validation.error)); return; }
    setBranchErrors({});
    setBusy(true);
    try {
      await eduLedgerApi.createBranch({ name: validation.data.name, address: validation.data.address || null, isActive: true });
      setBranchName(""); setAddress("");
      toast.success("Branch created.");
      await load(1);
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not create branch.");
    } finally { setBusy(false); }
  };

  return (
    <div className="flex flex-col gap-5">
      <div>
        <h1 className="text-2xl font-semibold tracking-tight">Branches</h1>
        <p className="text-muted-foreground text-sm">Create and manage branches.</p>
      </div>

      <div className="grid gap-5 xl:grid-cols-[420px_minmax(0,1fr)]">
        <Card className="h-fit">
          <CardHeader>
            <CardTitle>Create branch</CardTitle>
            <CardDescription>Add a new branch/counter location.</CardDescription>
          </CardHeader>
          <CardContent>
            <form className="grid gap-4" onSubmit={createBranch}>
              <div className="grid gap-2">
                <FormLabel htmlFor="branch-name" required>Branch name</FormLabel>
                <Input id="branch-name" value={branchName} onChange={(e) => setBranchName(e.target.value)} aria-invalid={!!branchErrors.name} aria-describedby={branchErrors.name ? "branch-name-error" : undefined} placeholder="e.g. Dhanmondi" />
                <FieldError id="branch-name-error" message={branchErrors.name} />
              </div>
              <div className="grid gap-2">
                <FormLabel htmlFor="branch-address">Address</FormLabel>
                <Input id="branch-address" value={address} onChange={(e) => setAddress(e.target.value)} placeholder="Optional" />
              </div>
              <Button type="submit" disabled={busy} className="w-full">{busy ? "Saving..." : "Create branch"}</Button>
            </form>
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="flex flex-row items-start justify-between gap-3">
            <div>
              <CardTitle>Branch list</CardTitle>
              <CardDescription>All registered branches.</CardDescription>
            </div>
            <Badge variant="secondary">{total}</Badge>
          </CardHeader>
          <CardContent>
            {branches.length === 0 ? (
              <p className="text-muted-foreground rounded-md border border-dashed p-6 text-center text-sm">No branches created yet.</p>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full min-w-[420px] text-sm">
                  <thead>
                    <tr className="text-muted-foreground border-b text-left">
                      <th className="py-2 pr-3 font-medium">Code</th>
                      <th className="py-2 pr-3 font-medium">Name</th>
                      <th className="py-2 pr-3 font-medium">Address</th>
                      <th className="py-2 font-medium">Status</th>
                    </tr>
                  </thead>
                  <tbody>
                    {paged.map((branch) => (
                      <tr key={branch.id} className="border-b last:border-0">
                        <td className="py-3 pr-3 font-mono text-xs">{branch.code}</td>
                        <td className="py-3 pr-3 font-medium">{branch.name}</td>
                        <td className="py-3 pr-3 text-muted-foreground">{branch.address || "—"}</td>
                        <td className="py-3"><Badge variant={branch.isActive ? "secondary" : "outline"}>{branch.isActive ? "Active" : "Inactive"}</Badge></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
            {branches.length > 0 ? (
              <div className="mt-4 flex items-center justify-between gap-3 text-sm">
                <p className="text-muted-foreground">Page {page} of {totalPages}</p>
                <div className="flex gap-2">
                  <Button type="button" variant="outline" size="sm" disabled={page <= 1} onClick={() => void load(page - 1)}>Prev</Button>
                  <Button type="button" variant="outline" size="sm" disabled={page >= totalPages} onClick={() => void load(page + 1)}>Next</Button>
                </div>
              </div>
            ) : null}
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
