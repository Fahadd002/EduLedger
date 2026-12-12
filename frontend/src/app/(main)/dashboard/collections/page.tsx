"use client";

import * as React from "react";

import { Activity, CircleDollarSign, RotateCcw, Wallet } from "lucide-react";
import { toast } from "sonner";

import { FieldError, FormLabel } from "@/components/forms/form-field";
import { CollectionActivityChart } from "@/components/report-charts";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { collectionFilterSchema, zodFieldErrors } from "@/lib/validation";
import { useBranch } from "@/providers/branch-provider";
import { eduLedgerApi, formatBdt, formatDhakaDateTime, getDhakaDate } from "@/services/eduledger";
import type { DailyCollectionReport } from "@/types/eduledger";

const dhakaHourFormatter = new Intl.DateTimeFormat("en-US", {
  timeZone: "Asia/Dhaka",
  hour: "2-digit",
  hourCycle: "h23",
});

function getActivityByTime(report: DailyCollectionReport) {
  const slots = Array.from({ length: 12 }, (_, index) => ({
    label: `${String(index * 2).padStart(2, "0")}:00`,
    collection: 0,
    reversal: 0,
  }));

  for (const payment of report.payments) {
    const hour = Number(dhakaHourFormatter.format(new Date(payment.receivedAt)));
    if (Number.isFinite(hour)) slots[Math.floor(hour / 2)].collection += payment.amount;
  }
  for (const reversal of report.reversals) {
    const hour = Number(dhakaHourFormatter.format(new Date(reversal.reversedAt)));
    if (Number.isFinite(hour)) slots[Math.floor(hour / 2)].reversal += reversal.amount;
  }

  return slots;
}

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
    if (!branchId) {
      setReport(null);
      return;
    }
    const validation = collectionFilterSchema.safeParse({ branchId, date });
    if (!validation.success) {
      setErrors(zodFieldErrors(validation.error));
      setReport(null);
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

  const noBranch = !branchId;
  const activity = report ? getActivityByTime(report) : [];
  const hasActivity = activity.some((slot) => slot.collection > 0 || slot.reversal > 0);
  const peakActivity = activity.reduce(
    (peak, slot) => (slot.collection + slot.reversal > peak.collection + peak.reversal ? slot : peak),
    activity[0] ?? { label: "", collection: 0, reversal: 0 },
  );
  const averagePayment = report && report.payments.length > 0 ? report.totalCollection / report.payments.length : 0;

  return (
    <div className="flex flex-col gap-4">
      <div>
        <h1 className="text-2xl font-semibold tracking-tight">Daily collection</h1>
        <p className="text-muted-foreground text-sm">Branch collection and reversal summary for the selected date.</p>
      </div>

      <Card size="sm">
        <CardHeader>
          <CardTitle>Report filters</CardTitle>
          <CardDescription>Select a branch and Bangladesh date.</CardDescription>
        </CardHeader>
        <CardContent className="grid gap-3 sm:grid-cols-2">
          <div className="grid gap-2">
            <FormLabel required>Branch</FormLabel>
            <Select value={branchId} onValueChange={setBranchId} disabled={loadingBranches || branches.length === 0}>
              <SelectTrigger
                aria-invalid={!!errors.branchId}
                aria-describedby={errors.branchId ? "collection-branch-error" : undefined}
              >
                <SelectValue placeholder={loadingBranches ? "Loading branches..." : "Select branch"} />
              </SelectTrigger>
              <SelectContent>
                {branches.map((branch) => (
                  <SelectItem key={branch.id} value={branch.id}>
                    {branch.code} - {branch.name}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
            <FieldError id="collection-branch-error" message={errors.branchId} />
            {!loadingBranches && branches.length === 0 ? (
              <p className="text-muted-foreground text-xs">Create a branch first in Setup.</p>
            ) : null}
          </div>
          <div className="grid gap-2">
            <FormLabel htmlFor="collection-date" required>
              Date (Bangladesh)
            </FormLabel>
            <Input
              id="collection-date"
              type="date"
              value={date}
              onChange={(e) => setDate(e.target.value)}
              disabled={noBranch}
              aria-invalid={!!errors.date}
              aria-describedby={errors.date ? "collection-date-error" : undefined}
            />
            <FieldError id="collection-date-error" message={errors.date} />
          </div>
        </CardContent>
      </Card>

      {noBranch ? (
        <Card size="sm" className="border-dashed">
          <CardContent className="pt-4 text-sm text-muted-foreground">
            Select a branch to view the daily collection report.
          </CardContent>
        </Card>
      ) : null}
      {loadingReport ? <p className="text-muted-foreground text-sm">Loading report...</p> : null}

      {!loadingReport && report ? (
        <>
          <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
            <MetricCard
              label="Net collection"
              amount={report.netCollection}
              detail="After reversals"
              icon={<Wallet className="size-4" />}
            />
            <MetricCard
              label="Total collected"
              amount={report.totalCollection}
              detail={`${report.payments.length} payments`}
              icon={<CircleDollarSign className="size-4" />}
            />
            <MetricCard
              label="Reversed"
              amount={report.totalReversal}
              detail={`${report.reversals.length} reversals`}
              icon={<RotateCcw className="size-4" />}
            />
            <MetricCard
              label="Average payment"
              amount={averagePayment}
              detail="Per receipt"
              icon={<Activity className="size-4" />}
            />
          </div>

          <Card size="sm">
            <CardHeader>
              <CardTitle>Collection activity</CardTitle>
              <CardDescription>Payment and reversal amount by two-hour interval, Bangladesh time.</CardDescription>
            </CardHeader>
            <CardContent>
              {hasActivity ? (
                <>
                  <CollectionActivityChart data={activity} />
                  <div className="text-muted-foreground flex justify-between border-t pt-2 text-xs">
                    <span>Peak interval</span>
                    <span className="font-medium text-foreground">{peakActivity.label}</span>
                  </div>
                </>
              ) : (
                <p className="text-muted-foreground py-8 text-center text-sm">
                  No payment or reversal activity for this branch and date.
                </p>
              )}
            </CardContent>
          </Card>

          <Card size="sm">
            <CardHeader>
              <CardTitle>Payments ({report.payments.length})</CardTitle>
            </CardHeader>
            <CardContent>
              {report.payments.length === 0 ? (
                <p className="text-muted-foreground text-sm">No payments for this branch and date.</p>
              ) : (
                <div className="overflow-x-auto">
                  <table className="w-full min-w-[680px] text-sm">
                    <thead>
                      <tr className="text-muted-foreground border-b text-left">
                        <th className="py-2 pr-3 font-medium">Receipt</th>
                        <th className="py-2 pr-3 font-medium">Student</th>
                        <th className="py-2 pr-3 font-medium">Received (BD)</th>
                        <th className="py-2 pr-3 text-right font-medium">Amount</th>
                        <th className="py-2 font-medium">Status</th>
                      </tr>
                    </thead>
                    <tbody>
                      {report.payments.map((payment) => (
                        <tr key={payment.paymentId} className="border-b last:border-0">
                          <td className="py-3 pr-3">{payment.receiptNumber}</td>
                          <td className="py-3 pr-3">{payment.studentName}</td>
                          <td className="py-3 pr-3">{formatDhakaDateTime(payment.receivedAt)}</td>
                          <td className="py-3 pr-3 text-right">{formatBdt(payment.amount)}</td>
                          <td className="py-3">
                            {payment.isReversed ? (
                              <span className="text-destructive">Reversed</span>
                            ) : (
                              <span className="text-emerald-600">Received</span>
                            )}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </CardContent>
          </Card>

          <Card size="sm">
            <CardHeader>
              <CardTitle>Reversals ({report.reversals.length})</CardTitle>
            </CardHeader>
            <CardContent>
              {report.reversals.length === 0 ? (
                <p className="text-muted-foreground text-sm">No reversals for this branch and date.</p>
              ) : (
                <div className="overflow-x-auto">
                  <table className="w-full min-w-[700px] text-sm">
                    <thead>
                      <tr className="text-muted-foreground border-b text-left">
                        <th className="py-2 pr-3 font-medium">Receipt</th>
                        <th className="py-2 pr-3 font-medium">Student</th>
                        <th className="py-2 pr-3 font-medium">Reversed (BD)</th>
                        <th className="py-2 pr-3 text-right font-medium">Amount</th>
                        <th className="py-2 font-medium">Reason</th>
                      </tr>
                    </thead>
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

function MetricCard({
  label,
  amount,
  detail,
  icon,
}: {
  label: string;
  amount: number;
  detail: string;
  icon: React.ReactNode;
}) {
  return (
    <Card size="sm" className="bg-linear-to-t from-primary/5 to-card shadow-xs">
      <CardHeader className="flex flex-row items-center justify-between gap-2">
        <div className="min-w-0">
          <CardDescription>{label}</CardDescription>
          <div className="mt-1 text-xl font-semibold leading-none tracking-tight tabular-nums">{formatBdt(amount)}</div>
        </div>
        <div className="bg-muted text-muted-foreground flex size-7 shrink-0 items-center justify-center rounded-lg border">
          {icon}
        </div>
      </CardHeader>
      <CardContent>
        <p className="text-muted-foreground text-xs">{detail}</p>
      </CardContent>
    </Card>
  );
}
