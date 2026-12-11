"use client";

import * as React from "react";

import Link from "next/link";
import { useParams } from "next/navigation";

import { toast } from "sonner";

import { FieldError, FormLabel } from "@/components/forms/form-field";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { paymentSchema, reversalSchema, zodFieldErrors } from "@/lib/validation";
import { dhakaDateTimeToIso, eduLedgerApi, formatBdt, formatDhakaDateTime } from "@/services/eduledger";
import type { StudentDetails } from "@/types/eduledger";

export default function StudentDetailsPage() {
  const { studentId } = useParams<{ studentId: string }>();
  const [student, setStudent] = React.useState<StudentDetails | null>(null);
  const [amount, setAmount] = React.useState("");
  const [receivedAt, setReceivedAt] = React.useState("");
  const [reasons, setReasons] = React.useState<Record<string, string>>({});
  const [paymentErrors, setPaymentErrors] = React.useState<Record<string, string>>({});
  const [reversalErrors, setReversalErrors] = React.useState<Record<string, string>>({});
  const [paying, setPaying] = React.useState(false);
  const [reversing, setReversing] = React.useState("");
  const busyOperations = React.useRef(new Set<string>());
  const paymentKey = React.useRef<string | null>(null);
  const reversalKeys = React.useRef<Record<string, string>>({});

  const load = React.useCallback(async () => {
    try {
      setStudent(await eduLedgerApi.getStudent(studentId));
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not load student details.");
    }
  }, [studentId]);

  React.useEffect(() => {
    void load();
  }, [load]);

  const collectPayment = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (busyOperations.current.has("payment") || !student) return;
    const receivingBranchId = window.sessionStorage.getItem("eduledger.selectedBranch");
    const validation = paymentSchema.safeParse({ receivingBranchId: receivingBranchId ?? "", amount, receivedAt });
    if (!validation.success) {
      setPaymentErrors(zodFieldErrors(validation.error));
      return;
    }
    if (Number(validation.data.amount) > student.currentDue) {
      setPaymentErrors({ amount: "Payment cannot exceed the current due." });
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
      setReversalErrors((current) => ({ ...current, [paymentId]: zodFieldErrors(validation.error).reason }));
      return;
    }
    setReversalErrors((current) => ({ ...current, [paymentId]: "" }));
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
      toast.success(`Receipt ${result.receiptNumber} reversed.`);
      await load();
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not reverse payment.");
    } finally {
      busyOperations.current.delete(paymentId);
      setReversing("");
    }
  };

  if (!student)
    return (
      <Card>
        <CardContent className="text-muted-foreground pt-6 text-sm">Loading student details…</CardContent>
      </Card>
    );

  let paymentButtonLabel = "No due remaining";
  if (paying) paymentButtonLabel = "Processing…";
  else if (student.currentDue > 0) paymentButtonLabel = "Receive payment";

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <Button asChild variant="link" className="h-auto p-0">
            <Link href="/dashboard/students">← Students</Link>
          </Button>
          <h1 className="mt-2 text-2xl font-semibold">{student.fullName}</h1>
          <p className="text-muted-foreground text-sm">
            {student.mobile} · {student.programName}
          </p>
        </div>
        <p className="text-muted-foreground text-sm">Admitted at {student.enrollmentBranchName}</p>
      </div>
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        {[
          ["Total fee", student.totalFee],
          ["Discount", student.totalDiscount],
          ["Total payable", student.totalPayable],
          ["Current due", student.currentDue],
        ].map(([label, value]) => (
          <Card key={String(label)}>
            <CardHeader className="pb-2">
              <CardTitle className="text-sm">{label}</CardTitle>
            </CardHeader>
            <CardContent>
              <div className="text-xl font-semibold">{formatBdt(Number(value))}</div>
            </CardContent>
          </Card>
        ))}
      </div>
      <div className="grid gap-4 xl:grid-cols-[minmax(0,1fr)_340px]">
        <Card>
          <CardHeader>
            <CardTitle>Course fee snapshots</CardTitle>
          </CardHeader>
          <CardContent className="overflow-x-auto">
            <table className="w-full min-w-[500px] text-sm">
              <thead>
                <tr className="text-muted-foreground border-b text-left">
                  <th className="py-2">Course</th>
                  <th className="text-right">Fee</th>
                  <th className="text-right">Discount</th>
                  <th className="text-right">Payable</th>
                </tr>
              </thead>
              <tbody>
                {student.courses.map((course) => (
                  <tr key={course.courseId} className="border-b last:border-0">
                    <td className="py-3">{course.courseName}</td>
                    <td className="text-right">{formatBdt(course.unitFee)}</td>
                    <td className="text-right">{formatBdt(course.discountAmount)}</td>
                    <td className="text-right">{formatBdt(course.payableAmount)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </CardContent>
        </Card>
        <Card>
          <CardHeader>
            <CardTitle>Take payment</CardTitle>
          </CardHeader>
          <CardContent>
            <form className="grid gap-3" onSubmit={collectPayment}>
              <div>
                <FormLabel required>Receiving branch</FormLabel>
                <p className="text-muted-foreground text-sm">Selected in the dashboard header.</p>
                <FieldError id="receiving-branch-error" message={paymentErrors.receivingBranchId} />
              </div>
              <div className="grid gap-2">
                <FormLabel htmlFor="payment-amount" required>
                  Amount (BDT)
                </FormLabel>
                <Input
                  id="payment-amount"
                  type="number"
                  min="1"
                  max={student.currentDue}
                  step="1"
                  value={amount}
                  onChange={(event) => {
                    setAmount(event.target.value);
                    setPaymentErrors((current) => ({ ...current, amount: "" }));
                  }}
                  disabled={student.currentDue <= 0}
                  aria-invalid={!!paymentErrors.amount}
                  aria-describedby={paymentErrors.amount ? "payment-amount-error" : undefined}
                />
                <FieldError id="payment-amount-error" message={paymentErrors.amount} />
              </div>
              <div className="grid gap-2">
                <FormLabel htmlFor="received-at">Received time (Bangladesh time, optional)</FormLabel>
                <Input
                  id="received-at"
                  type="datetime-local"
                  value={receivedAt}
                  onChange={(event) => {
                    setReceivedAt(event.target.value);
                    setPaymentErrors((current) => ({ ...current, receivedAt: "" }));
                  }}
                  aria-invalid={!!paymentErrors.receivedAt}
                  aria-describedby={paymentErrors.receivedAt ? "received-at-error" : undefined}
                />
                <FieldError id="received-at-error" message={paymentErrors.receivedAt} />
              </div>
              <Button type="submit" disabled={paying || student.currentDue <= 0}>
                {paymentButtonLabel}
              </Button>
            </form>
          </CardContent>
        </Card>
      </div>
      <Card>
        <CardHeader>
          <CardTitle>Payment history</CardTitle>
        </CardHeader>
        <CardContent>
          {student.paymentHistory.length === 0 ? (
            <p className="text-muted-foreground text-sm">No payments received.</p>
          ) : (
            <div className="space-y-3">
              {student.paymentHistory.map((payment) => (
                <div key={payment.paymentId} className="grid gap-3 border-b pb-3 last:border-0 sm:grid-cols-[1fr_auto]">
                  <div className="grid gap-1 text-sm sm:grid-cols-2">
                    <strong>
                      Receipt {payment.receiptNumber} · {formatBdt(payment.amount)}
                    </strong>
                    <span>{payment.receivingBranchName}</span>
                    <span className="text-muted-foreground">{formatDhakaDateTime(payment.receivedAt)}</span>
                    {payment.isReversed ? (
                      <span className="text-destructive">Reversed: {payment.reversalReason}</span>
                    ) : null}
                  </div>
                  {!payment.isReversed ? (
                    <div className="grid gap-2 sm:grid-cols-[minmax(160px,1fr)_auto]">
                      <div className="grid gap-1">
                        <FormLabel htmlFor={`reversal-reason-${payment.paymentId}`} required>
                          Reversal reason
                        </FormLabel>
                        <Input
                          id={`reversal-reason-${payment.paymentId}`}
                          aria-label={`Reason to reverse ${payment.receiptNumber}`}
                          placeholder="Reason"
                          value={reasons[payment.paymentId] ?? ""}
                          onChange={(event) => {
                            setReasons((current) => ({ ...current, [payment.paymentId]: event.target.value }));
                            setReversalErrors((current) => ({ ...current, [payment.paymentId]: "" }));
                          }}
                          aria-invalid={!!reversalErrors[payment.paymentId]}
                          aria-describedby={
                            reversalErrors[payment.paymentId] ? `reversal-reason-${payment.paymentId}-error` : undefined
                          }
                        />
                        <FieldError
                          id={`reversal-reason-${payment.paymentId}-error`}
                          message={reversalErrors[payment.paymentId]}
                        />
                      </div>
                      <Button
                        type="button"
                        size="sm"
                        variant="destructive"
                        disabled={reversing !== ""}
                        onClick={() => void reversePayment(payment.paymentId)}
                      >
                        {reversing === payment.paymentId ? "Reversing…" : "Reverse"}
                      </Button>
                    </div>
                  ) : null}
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
          <CardContent className="space-y-2">
            {student.reversalHistory.map((item) => (
              <div
                key={item.reversalId}
                className="flex flex-wrap justify-between gap-2 border-b pb-2 text-sm last:border-0"
              >
                <span>
                  {item.receiptNumber} · {item.reason}
                </span>
                <span>
                  {formatBdt(item.amount)} · {formatDhakaDateTime(item.reversedAt)}
                </span>
              </div>
            ))}
          </CardContent>
        </Card>
      ) : null}
    </div>
  );
}
