"use client";

import * as React from "react";

import Link from "next/link";
import { useParams } from "next/navigation";

import { toast } from "sonner";

import { FieldError, FormLabel } from "@/components/forms/form-field";
import { StudentCourseFeeChart } from "@/components/report-charts";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { paymentSchema, reversalSchema, zodFieldErrors } from "@/lib/validation";
import { useBranch } from "@/providers/branch-provider";
import { dhakaDateTimeToIso, eduLedgerApi, formatBdt, formatDhakaDateTime } from "@/services/eduledger";
import type { StudentDetails } from "@/types/eduledger";

export default function StudentDetailsPage() {
  const { studentId } = useParams<{ studentId: string }>();
  const { activeBranchId, activeBranch } = useBranch();
  const [student, setStudent] = React.useState<StudentDetails | null>(null);
  const [amount, setAmount] = React.useState("");
  const [receivedAt, setReceivedAt] = React.useState("");
  const [reasons, setReasons] = React.useState<Record<string, string>>({});
  const [paymentErrors, setPaymentErrors] = React.useState<Record<string, string>>({});
  const [reversalErrors, setReversalErrors] = React.useState<Record<string, string>>({});
  const [paying, setPaying] = React.useState(false);
  const [reversing, setReversing] = React.useState("");
  const [loadError, setLoadError] = React.useState("");
  const busyOperations = React.useRef(new Set<string>());
  const paymentKey = React.useRef<string | null>(null);
  const reversalKeys = React.useRef<Record<string, string>>({});

  const load = React.useCallback(async () => {
    try {
      setLoadError("");
      setStudent(await eduLedgerApi.getStudent(studentId));
    } catch (error) {
      const msg = error instanceof Error ? error.message : "Could not load student details.";
      setLoadError(msg);
      toast.error(msg);
    }
  }, [studentId]);

  React.useEffect(() => {
    void load();
  }, [load]);

  const collectPayment = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (busyOperations.current.has("payment") || !student) return;
    const validation = paymentSchema.safeParse({ receivingBranchId: activeBranchId ?? "", amount, receivedAt });
    if (!validation.success) {
      setPaymentErrors(zodFieldErrors(validation.error));
      return;
    }
    const maxPaymentAmount = Math.max(0, Math.min(student.totalPayable, student.currentDue));
    if (Number(validation.data.amount) > maxPaymentAmount) {
      setPaymentErrors({ amount: `Payment cannot exceed the remaining due (${formatBdt(maxPaymentAmount)}).` });
      return;
    }
    setPaymentErrors({});
    busyOperations.current.add("payment");
    setPaying(true);
    paymentKey.current ??= crypto.randomUUID();
    try {
      const result = await eduLedgerApi.createPayment(
        studentId,
        {
          receivingBranchId: validation.data.receivingBranchId,
          amount: Number(validation.data.amount),
          receivedAt: validation.data.receivedAt ? dhakaDateTimeToIso(validation.data.receivedAt) : null,
        },
        paymentKey.current,
      );
      paymentKey.current = null;
      setAmount("");
      setReceivedAt("");
      toast.success(`Payment received. Receipt ${result.receiptNumber}. Due: ${formatBdt(result.currentDue)}.`);
      await load();
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not collect payment.");
    } finally {
      busyOperations.current.delete("payment");
      setPaying(false);
    }
  };

  const reversePayment = async (paymentId: string) => {
    if (busyOperations.current.has(paymentId)) return;
    const validation = reversalSchema.safeParse({ reason: reasons[paymentId] ?? "" });
    if (!validation.success) {
      setReversalErrors((c) => ({ ...c, [paymentId]: zodFieldErrors(validation.error).reason }));
      return;
    }
    setReversalErrors((c) => ({ ...c, [paymentId]: "" }));
    busyOperations.current.add(paymentId);
    setReversing(paymentId);
    reversalKeys.current[paymentId] ??= crypto.randomUUID();
    try {
      const result = await eduLedgerApi.reversePayment(
        paymentId,
        validation.data.reason,
        reversalKeys.current[paymentId],
      );
      delete reversalKeys.current[paymentId];
      toast.success(`Receipt ${result.receiptNumber} reversed. Due: ${formatBdt(result.currentDue)}.`);
      await load();
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not reverse payment.");
    } finally {
      busyOperations.current.delete(paymentId);
      setReversing("");
    }
  };

  if (loadError)
    return (
      <Card className="border-destructive/30">
        <CardContent className="space-y-3 pt-6">
          <p className="text-sm text-destructive">{loadError}</p>
          <Button variant="outline" onClick={() => void load()}>
            Try again
          </Button>
        </CardContent>
      </Card>
    );
  if (!student)
    return (
      <Card>
        <CardContent className="text-muted-foreground pt-6 text-sm">Loading student details...</CardContent>
      </Card>
    );

  const noBranch = !activeBranchId;
  const maxPaymentAmount = Math.max(0, Math.min(student.totalPayable, student.currentDue));
  let paymentButtonLabel = "Receive payment";
  if (paying) paymentButtonLabel = "Processing...";
  else if (noBranch) paymentButtonLabel = "Select a branch first";
  else if (student.currentDue <= 0) paymentButtonLabel = "No due remaining";

  return (
    <div className="flex flex-col gap-5">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="space-y-1">
          <Button asChild variant="link" className="h-auto p-0 text-muted-foreground">
            <Link href="/dashboard/students">← Back to students</Link>
          </Button>
          <h1 className="text-2xl font-semibold tracking-tight">{student.fullName}</h1>
          <p className="text-muted-foreground text-sm">
            {student.mobile} · {student.programName} · Admitted at {student.enrollmentBranchName}
          </p>
        </div>
        <Badge variant={student.currentDue > 0 ? "secondary" : "outline"} className="px-3 py-1 text-sm">
          Due: {formatBdt(student.currentDue)}
        </Badge>
      </div>

      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        {[
          { label: "Total fee", value: student.totalFee },
          { label: "Discount", value: student.totalDiscount },
          { label: "Total payable", value: student.totalPayable },
          { label: "Total paid", value: student.totalPayment },
        ].map((item) => (
          <Card key={item.label} size="sm" className="bg-linear-to-t from-primary/5 to-card shadow-xs">
            <CardHeader>
              <CardTitle className="text-muted-foreground text-sm font-medium">{item.label}</CardTitle>
            </CardHeader>
            <CardContent>
              <div className="text-xl font-semibold tabular-nums">{formatBdt(item.value)}</div>
            </CardContent>
          </Card>
        ))}
      </div>

      <div className="grid gap-4 lg:grid-cols-[minmax(0,1.4fr)_minmax(340px,1fr)]">
        <Card>
          <CardHeader>
            <CardTitle>Course fee snapshot</CardTitle>
            <p className="text-muted-foreground text-sm">
              Payable fee split by course. Fees are locked at admission time.
            </p>
          </CardHeader>
          <CardContent className="overflow-x-auto">
            {student.courses.length > 0 ? <StudentCourseFeeChart courses={student.courses} /> : null}
            <table className="w-full min-w-[520px] text-sm">
              <thead>
                <tr className="text-muted-foreground border-b text-left">
                  <th className="py-2 pr-3 font-medium">Course</th>
                  <th className="py-2 pr-3 text-right font-medium">Fee</th>
                  <th className="py-2 pr-3 text-right font-medium">Discount</th>
                  <th className="py-2 text-right font-medium">Payable</th>
                </tr>
              </thead>
              <tbody>
                {student.courses.map((course) => (
                  <tr key={course.courseId} className="border-b last:border-0">
                    <td className="py-3 pr-3">{course.courseName}</td>
                    <td className="py-3 pr-3 text-right">{formatBdt(course.unitFee)}</td>
                    <td className="py-3 pr-3 text-right">{formatBdt(course.discountAmount)}</td>
                    <td className="py-3 text-right font-medium">{formatBdt(course.payableAmount)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </CardContent>
        </Card>

        <Card className="border-primary/20">
          <CardHeader>
            <CardTitle>Receive payment</CardTitle>
            <p className="text-muted-foreground text-sm">
              Receiving branch:{" "}
              <span className="text-foreground font-medium">{activeBranch?.name ?? "No branch selected"}</span>
            </p>
          </CardHeader>
          <CardContent>
            {noBranch ? (
              <div className="rounded-md border border-dashed p-4 text-sm text-muted-foreground">
                Select a branch from the top bar before collecting a payment.
              </div>
            ) : null}
            <form className="mt-3 grid gap-4" onSubmit={collectPayment}>
              <div className="grid gap-2">
                <FormLabel htmlFor="payment-amount" required>
                  Amount (৳)
                </FormLabel>
                <Input
                  id="payment-amount"
                  type="number"
                  min="1"
                  max={maxPaymentAmount}
                  step="1"
                  value={amount}
                  onChange={(e) => {
                    const value = e.target.value;
                    const numericValue = Number(value);
                    setAmount(
                      value !== "" && Number.isFinite(numericValue) && numericValue > maxPaymentAmount
                        ? String(maxPaymentAmount)
                        : value,
                    );
                    setPaymentErrors((c) => ({ ...c, amount: "" }));
                  }}
                  disabled={student.currentDue <= 0 || noBranch}
                  aria-invalid={!!paymentErrors.amount}
                  aria-describedby={paymentErrors.amount ? "payment-amount-error" : undefined}
                  placeholder={maxPaymentAmount > 0 ? `Max ${formatBdt(maxPaymentAmount)}` : "0"}
                />
                <FieldError id="payment-amount-error" message={paymentErrors.amount} />
              </div>
              <div className="grid gap-2">
                <FormLabel htmlFor="received-at">Received time (Bangladesh time, optional)</FormLabel>
                <Input
                  id="received-at"
                  type="datetime-local"
                  value={receivedAt}
                  onChange={(e) => {
                    setReceivedAt(e.target.value);
                    setPaymentErrors((c) => ({ ...c, receivedAt: "" }));
                  }}
                  disabled={noBranch || student.currentDue <= 0}
                  aria-invalid={!!paymentErrors.receivedAt}
                  aria-describedby={paymentErrors.receivedAt ? "received-at-error" : undefined}
                />
                <FieldError id="received-at-error" message={paymentErrors.receivedAt} />
                <p className="text-muted-foreground text-xs">
                  Leave empty to use current time. Future time is not allowed.
                </p>
              </div>
              <FieldError id="receiving-branch-error" message={paymentErrors.receivingBranchId} />
              <Button type="submit" disabled={paying || student.currentDue <= 0 || noBranch} className="w-full">
                {paymentButtonLabel}
              </Button>
            </form>
          </CardContent>
        </Card>
      </div>

      <Card>
        <CardHeader>
          <CardTitle>Payment history</CardTitle>
          <p className="text-muted-foreground text-sm">All times shown in Asia/Dhaka.</p>
        </CardHeader>
        <CardContent>
          {student.paymentHistory.length === 0 ? (
            <p className="text-muted-foreground text-sm">No payments received yet.</p>
          ) : (
            <div className="space-y-3">
              {student.paymentHistory.map((payment) => (
                <div key={payment.paymentId} className="rounded-lg border p-4">
                  <div className="flex flex-wrap items-start justify-between gap-3">
                    <div className="space-y-1">
                      <div className="flex flex-wrap items-center gap-2">
                        <span className="font-medium">Receipt {payment.receiptNumber}</span>
                        <Badge variant={payment.isReversed ? "destructive" : "secondary"}>
                          {payment.isReversed ? "Reversed" : "Received"}
                        </Badge>
                      </div>
                      <div className="text-muted-foreground text-sm">
                        {formatBdt(payment.amount)} · {payment.receivingBranchName} ·{" "}
                        {formatDhakaDateTime(payment.receivedAt)}
                      </div>
                      {payment.isReversed ? (
                        <p className="text-sm text-destructive">
                          Reason: {payment.reversalReason}
                          {payment.reversedAt ? ` · Reversed at ${formatDhakaDateTime(payment.reversedAt)}` : ""}
                        </p>
                      ) : null}
                    </div>
                    {!payment.isReversed ? (
                      <div className="grid w-full max-w-md gap-2 sm:grid-cols-[minmax(0,1fr)_auto] sm:items-end">
                        <div className="grid gap-1">
                          <FormLabel htmlFor={`reversal-reason-${payment.paymentId}`} required>
                            Reversal reason
                          </FormLabel>
                          <Input
                            id={`reversal-reason-${payment.paymentId}`}
                            placeholder="Enter reason"
                            value={reasons[payment.paymentId] ?? ""}
                            onChange={(e) => {
                              setReasons((c) => ({ ...c, [payment.paymentId]: e.target.value }));
                              setReversalErrors((c) => ({ ...c, [payment.paymentId]: "" }));
                            }}
                            aria-invalid={!!reversalErrors[payment.paymentId]}
                            aria-describedby={
                              reversalErrors[payment.paymentId]
                                ? `reversal-reason-${payment.paymentId}-error`
                                : undefined
                            }
                          />
                          <FieldError
                            id={`reversal-reason-${payment.paymentId}-error`}
                            message={reversalErrors[payment.paymentId]}
                          />
                        </div>
                        <Button
                          type="button"
                          variant="destructive"
                          disabled={reversing !== "" || noBranch}
                          onClick={() => void reversePayment(payment.paymentId)}
                        >
                          {reversing === payment.paymentId ? "Reversing..." : "Reverse"}
                        </Button>
                      </div>
                    ) : null}
                  </div>
                </div>
              ))}
            </div>
          )}
        </CardContent>
      </Card>

      {student.reversalHistory.length > 0 ? (
        <Card>
          <CardHeader>
            <CardTitle>Reversal history</CardTitle>
          </CardHeader>
          <CardContent className="overflow-x-auto">
            <table className="w-full min-w-[640px] text-sm">
              <thead>
                <tr className="text-muted-foreground border-b text-left">
                  <th className="py-2 pr-3 font-medium">Receipt</th>
                  <th className="py-2 pr-3 font-medium">Amount</th>
                  <th className="py-2 pr-3 font-medium">Reason</th>
                  <th className="py-2 pr-3 font-medium">Branch</th>
                  <th className="py-2 font-medium">Reversed at (BD)</th>
                </tr>
              </thead>
              <tbody>
                {student.reversalHistory.map((item) => (
                  <tr key={item.reversalId} className="border-b last:border-0">
                    <td className="py-3 pr-3">{item.receiptNumber}</td>
                    <td className="py-3 pr-3">{formatBdt(item.amount)}</td>
                    <td className="py-3 pr-3">{item.reason}</td>
                    <td className="py-3 pr-3">{item.receivingBranchName}</td>
                    <td className="py-3">{formatDhakaDateTime(item.reversedAt)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </CardContent>
        </Card>
      ) : null}
    </div>
  );
}
