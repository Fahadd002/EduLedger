"use client";

import * as React from "react";
import { toast } from "sonner";

import { FieldError, FormLabel } from "@/components/forms/form-field";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { collectionFilterSchema, zodFieldErrors } from "@/lib/validation";
import { eduLedgerApi, formatBdt, formatDhakaDateTime, getDhakaDate } from "@/services/eduledger";
import { useBranch } from "@/providers/branch-provider";
import type { DailyCollectionReport } from "@/types/eduledger";

export default function CollectionsPage() {
  const { branches, activeBranchId, loading: loadingBranches } = useBranch();
  const [branchId, setBranchId] = React.useState("");
  const [date, setDate] = React.useState(getDhakaDate());
  const [report, setReport] = React.useState<DailyCollectionReport | null>(null);
  const [loadingReport, setLoadingReport] = React.useState(false);
  const [errors, setErrors] = React.useState<Record<string, string>>({});

  React.useEffect(() => {
    if (!branchId && activeBranchId) setBranchId(activeBranchId);
  }, [activeBranchId, branchId]);

  React.useEffect(() => {
    if (!branchId) { setReport(null); return; }
    const validation = collectionFilterSchema.safeParse({ branchId, date });
    if (!validation.success) { setErrors(zodFieldErrors(validation.error)); setReport(null); return; }
    setErrors({});
    let active = true;
    setLoadingReport(true);
    eduLedgerApi.getDailyCollection(validation.data.branchId, validation.data.date)
      .then((result) => { if (active) setReport(result); })
      .catch((error: unknown) => { if (active) { setReport(null); toast.error(error instanceof Error ? error.message : "Could not load collection report."); } })
      .finally(() => { if (active) setLoadingReport(false); });
    return () => { active = false; };
  }, [branchId, date]);

  const noBranch = !branchId;

  return (
    <div className="flex flex-col gap-5">
      <div>
        <h1 className="text-2xl font-semibold tracking-tight">Daily collection</h1>
        <p className="text-muted-foreground text-sm">Collections and reversals grouped by Asia/Dhaka date.</p>
      </div>

      <Card>
        <CardHeader><CardTitle>Report filters</CardTitle></CardHeader>
        <CardContent className="grid gap-4 sm:grid-cols-2">
          <div className="grid gap-2">
            <FormLabel required>Branch</FormLabel>
            <Select value={branchId} onValueChange={setBranchId} disabled={loadingBranches || branches.length === 0}>
              <SelectTrigger aria-invalid={!!errors.branchId} aria-describedby={errors.branchId ? "collection-branch-error" : undefined}>
                <SelectValue placeholder={loadingBranches ? "Loading branches..." : "Select branch"} />
              </SelectTrigger>
              <SelectContent>
                {branches.map((branch) => <SelectItem key={branch.id} value={branch.id}>{branch.code} - {branch.name}</SelectItem>)}
              </SelectContent>
            </Select>
            <FieldError id="collection-branch-error" message={errors.branchId} />
            {!loadingBranches && branches.length === 0 ? <p className="text-muted-foreground text-xs">Create a branch first in Setup.</p> : null}
          </div>
          <div className="grid gap-2">
            <FormLabel htmlFor="collection-date" required>Date (Bangladesh)</FormLabel>
            <Input id="collection-date" type="date" value={date} onChange={(e) => setDate(e.target.value)}
              disabled={noBranch} aria-invalid={!!errors.date} aria-describedby={errors.date ? "collection-date-error" : undefined} />
            <FieldError id="collection-date-error" message={errors.date} />
          </div>
        </CardContent>
      </Card>

      {noBranch ? (
        <Card className="border-dashed"><CardContent className="pt-6 text-sm text-muted-foreground">Select a branch to view the daily collection report.</CardContent></Card>
      ) : null}
      {loadingReport ? <p className="text-muted-foreground text-sm">Loading report...</p> : null}

      {!loadingReport && report ? (
        <>
          <div className="grid gap-3 md:grid-cols-3">
            {[{ label: "Total collection", amount: report.totalCollection }, { label: "Total reversals", amount: report.totalReversal }, { label: "Net collection", amount: report.netCollection }].map((item) => (
              <Card key={item.label}>
                <CardHeader className="pb-2"><CardTitle className="text-muted-foreground text-sm font-medium">{item.label}</CardTitle></CardHeader>
                <CardContent className="text-2xl font-semibold">{formatBdt(item.amount)}</CardContent>
              </Card>
            ))}
          </div>

          <Card>
            <CardHeader><CardTitle>Payments ({report.payments.length})</CardTitle></CardHeader>
            <CardContent>
              {report.payments.length === 0 ? <p className="text-muted-foreground text-sm">No payments for this branch and date.</p> : (
                <div className="overflow-x-auto">
                  <table className="w-full min-w-[680px] text-sm">
                    <thead><tr className="text-muted-foreground border-b text-left"><th className="py-2 pr-3 font-medium">Receipt</th><th className="py-2 pr-3 font-medium">Student</th><th className="py-2 pr-3 font-medium">Received (BD)</th><th className="py-2 pr-3 text-right font-medium">Amount</th><th className="py-2 font-medium">Status</th></tr></thead>
                    <tbody>
                      {report.payments.map((payment) => (
                        <tr key={payment.paymentId} className="border-b last:border-0">
                          <td className="py-3 pr-3">{payment.receiptNumber}</td>
                          <td className="py-3 pr-3">{payment.studentName}</td>
                          <td className="py-3 pr-3">{formatDhakaDateTime(payment.receivedAt)}</td>
                          <td className="py-3 pr-3 text-right">{formatBdt(payment.amount)}</td>
                          <td className="py-3">{payment.isReversed ? <span className="text-destructive">Reversed</span> : <span className="text-emerald-600">Received</span>}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </CardContent>
          </Card>

          <Card>
            <CardHeader><CardTitle>Reversals ({report.reversals.length})</CardTitle></CardHeader>
            <CardContent>
              {report.reversals.length === 0 ? <p className="text-muted-foreground text-sm">No reversals for this branch and date.</p> : (
                <div className="overflow-x-auto">
                  <table className="w-full min-w-[700px] text-sm">
                    <thead><tr className="text-muted-foreground border-b text-left"><th className="py-2 pr-3 font-medium">Receipt</th><th className="py-2 pr-3 font-medium">Student</th><th className="py-2 pr-3 font-medium">Reversed (BD)</th><th className="py-2 pr-3 text-right font-medium">Amount</th><th className="py-2 font-medium">Reason</th></tr></thead>
                    <tbody>
                      {report.reversals.map((reversal) => (
                        <tr key={reversal.reversalId} className="border-b last:border-0">
                          <td className="py-3 pr-3">{reversal.receiptNumber}</td>
                          <td className="py-3 pr-3">{reversal.studentName}</td>
                          <td className="py-3 pr-3">{formatDhakaDateTime(reversal.reversedAt)}</td>
                          <td className="py-3 pr-3 text-right">{formatBdt(reversal.amount)}</td>
                          <td className="py-3">{reversal.reason}</td>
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
    </div>
  );
}