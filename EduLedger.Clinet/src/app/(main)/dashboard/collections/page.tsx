"use client";

import * as React from "react";

import { toast } from "sonner";

import { FieldError, FormLabel } from "@/components/forms/form-field";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { collectionFilterSchema, zodFieldErrors } from "@/lib/validation";
import { eduLedgerApi, formatBdt, formatDhakaDateTime, getDhakaDate } from "@/services/eduledger";
import type { Branch, DailyCollectionReport } from "@/types/eduledger";

export default function CollectionsPage() {
  const [branches, setBranches] = React.useState<Branch[]>([]);
  const [branchId, setBranchId] = React.useState("");
  const [date, setDate] = React.useState(getDhakaDate());
  const [report, setReport] = React.useState<DailyCollectionReport | null>(null);
  const [loadingBranches, setLoadingBranches] = React.useState(true);
  const [loadingReport, setLoadingReport] = React.useState(false);
  const [errors, setErrors] = React.useState<Record<string, string>>({});

  React.useEffect(() => {
    eduLedgerApi
      .getBranches()
      .then((items) => {
        const active = items.filter((branch) => branch.isActive);
        setBranches(active);
        const saved = window.sessionStorage.getItem("eduledger.selectedBranch");
        setBranchId(active.find((branch) => branch.id === saved)?.id ?? active[0]?.id ?? "");
      })
      .catch((error: unknown) => toast.error(error instanceof Error ? error.message : "Could not load branches."))
      .finally(() => setLoadingBranches(false));
  }, []);

  React.useEffect(() => {
    const validation = collectionFilterSchema.safeParse({ branchId, date });
    if (!validation.success) {
      setErrors(zodFieldErrors(validation.error));
      setReport(null);
      setLoadingReport(false);
      return;
    }
    setErrors({});
    let active = true;
    setLoadingReport(true);
    eduLedgerApi
      .getDailyCollection(validation.data.branchId, validation.data.date)
      .then((result) => {
        if (active) setReport(result);
      })
      .catch((error: unknown) => {
        if (active) {
          setReport(null);
          toast.error(error instanceof Error ? error.message : "Could not load collection report.");
        }
      })
      .finally(() => {
        if (active) setLoadingReport(false);
      });
    return () => {
      active = false;
    };
  }, [branchId, date]);

  return (
    <div className="flex flex-col gap-4">
      <div>
        <h1 className="text-2xl font-semibold">Daily collection</h1>
        <p className="text-muted-foreground text-sm">Collection and reversals are grouped by Bangladesh date.</p>
      </div>
      <Card>
        <CardHeader>
          <CardTitle>Report filters</CardTitle>
        </CardHeader>
        <CardContent className="grid gap-4 sm:grid-cols-2">
          <div className="grid gap-2">
            <FormLabel required>Branch</FormLabel>
            <Select value={branchId} onValueChange={setBranchId} disabled={loadingBranches}>
              <SelectTrigger
                aria-invalid={!!errors.branchId}
                aria-describedby={errors.branchId ? "collection-branch-error" : undefined}
              >
                <SelectValue placeholder="Select branch" />
              </SelectTrigger>
              <SelectContent>
                {branches.map((branch) => (
                  <SelectItem key={branch.id} value={branch.id}>
                    {branch.name}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
            <FieldError id="collection-branch-error" message={errors.branchId} />
          </div>
          <div className="grid gap-2">
            <FormLabel htmlFor="collection-date" required>
              Date (Bangladesh)
            </FormLabel>
            <Input
              id="collection-date"
              type="date"
              value={date}
              onChange={(event) => setDate(event.target.value)}
              aria-invalid={!!errors.date}
              aria-describedby={errors.date ? "collection-date-error" : undefined}
            />
            <FieldError id="collection-date-error" message={errors.date} />
          </div>
        </CardContent>
      </Card>
      {loadingReport ? <p className="text-muted-foreground text-sm">Loading report…</p> : null}
      {!loadingReport && report ? (
        <>
          <div className="grid gap-3 md:grid-cols-3">
            {[
              ["Total collection", report.totalCollection],
              ["Total reversals", report.totalReversal],
              ["Net collection", report.netCollection],
            ].map(([label, amount]) => (
              <Card key={String(label)}>
                <CardHeader className="pb-2">
                  <CardTitle className="text-sm">{label}</CardTitle>
                </CardHeader>
                <CardContent className="text-xl font-semibold">{formatBdt(Number(amount))}</CardContent>
              </Card>
            ))}
          </div>
          <Card>
            <CardHeader>
              <CardTitle>Payments ({report.payments.length})</CardTitle>
            </CardHeader>
            <CardContent>
              {report.payments.length === 0 ? (
                <p className="text-muted-foreground text-sm">No payments for this branch and date.</p>
              ) : (
                <div className="overflow-x-auto">
                  <table className="w-full min-w-[600px] text-sm">
                    <thead>
                      <tr className="text-muted-foreground border-b text-left">
                        <th className="py-2">Receipt</th>
                        <th>Student</th>
                        <th>Received</th>
                        <th className="text-right">Amount</th>
                        <th>Status</th>
                      </tr>
                    </thead>
                    <tbody>
                      {report.payments.map((payment) => (
                        <tr key={payment.paymentId} className="border-b last:border-0">
                          <td className="py-3">{payment.receiptNumber}</td>
                          <td>{payment.studentName}</td>
                          <td>{formatDhakaDateTime(payment.receivedAt)}</td>
                          <td className="text-right">{formatBdt(payment.amount)}</td>
                          <td>{payment.isReversed ? "Reversed" : "Received"}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </CardContent>
          </Card>
          <Card>
            <CardHeader>
              <CardTitle>Reversals ({report.reversals.length})</CardTitle>
            </CardHeader>
            <CardContent>
              {report.reversals.length === 0 ? (
                <p className="text-muted-foreground text-sm">No reversals for this branch and date.</p>
              ) : (
                <div className="overflow-x-auto">
                  <table className="w-full min-w-[600px] text-sm">
                    <thead>
                      <tr className="text-muted-foreground border-b text-left">
                        <th className="py-2">Receipt</th>
                        <th>Student</th>
                        <th>Reversed</th>
                        <th className="text-right">Amount</th>
                        <th>Reason</th>
                      </tr>
                    </thead>
                    <tbody>
                      {report.reversals.map((reversal) => (
                        <tr key={reversal.reversalId} className="border-b last:border-0">
                          <td className="py-3">{reversal.receiptNumber}</td>
                          <td>{reversal.studentName}</td>
                          <td>{formatDhakaDateTime(reversal.reversedAt)}</td>
                          <td className="text-right">−{formatBdt(reversal.amount)}</td>
                          <td>{reversal.reason}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </CardContent>
          </Card>
        </>
      ) : null}
      {!loadingReport && !report ? (
        <p className="text-muted-foreground text-sm">
          {branches.length === 0
            ? "Create a branch before viewing collections."
            : "Choose a branch and date to view the report."}
        </p>
      ) : null}
    </div>
  );
}
