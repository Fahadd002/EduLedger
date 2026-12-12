"use client";

import * as React from "react";

import { useRouter } from "next/navigation";

import { CheckCircle2, GraduationCap, UserRound } from "lucide-react";
import { toast } from "sonner";

import { FieldError, FormLabel } from "@/components/forms/form-field";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { admissionSchema, zodFieldErrors } from "@/lib/validation";
import { useBranch } from "@/providers/branch-provider";
import { eduLedgerApi, formatBdt } from "@/services/eduledger";
import type { Branch, Program } from "@/types/eduledger";

export default function AdmissionPage() {
  const router = useRouter();
  const { activeBranchId } = useBranch();
  const [branches, setBranches] = React.useState<Branch[]>([]);
  const [programs, setPrograms] = React.useState<Program[]>([]);
  const [branchId, setBranchId] = React.useState("");
  const [programId, setProgramId] = React.useState("");
  const [fullName, setFullName] = React.useState("");
  const [mobile, setMobile] = React.useState("");
  const [courseIds, setCourseIds] = React.useState<string[]>([]);
  const [discount, setDiscount] = React.useState("0");
  const [busy, setBusy] = React.useState(false);
  const [errors, setErrors] = React.useState<Record<string, string>>({});

  React.useEffect(() => {
    Promise.all([eduLedgerApi.getBranches(), eduLedgerApi.getPrograms()])
      .then(([branchList, programList]) => {
        const activeBranches = branchList.filter((branch) => branch.isActive);
        setBranches(activeBranches);
        setPrograms(programList.filter((program) => program.isActive));
        setBranchId(
          (current) =>
            current || activeBranches.find((branch) => branch.id === activeBranchId)?.id || activeBranches[0]?.id || "",
        );
      })
      .catch((error: unknown) =>
        toast.error(error instanceof Error ? error.message : "Could not load admission form."),
      );
  }, [activeBranchId]);

  const program = programs.find((item) => item.id === programId);
  const selectedCourses =
    program?.courses.filter((course) => course.isActive && courseIds.includes(course.courseId)) ?? [];
  const totalFee = selectedCourses.reduce((sum, course) => sum + course.fee, 0);
  const percent = Number(discount);
  const safePercent = Number.isFinite(percent) && percent >= 0 && percent <= 100 ? percent : 0;
  const totalDiscount = Math.round((totalFee * safePercent) / 100);
  const courseRows = (() => {
    const rows = selectedCourses.map((course) => {
      const raw = (course.fee * safePercent) / 100;
      const discountAmount = Math.round(raw);
      return { ...course, discountAmount: Math.min(discountAmount, course.fee) };
    });
    let diff = totalDiscount - rows.reduce((sum, row) => sum + row.discountAmount, 0);
    let i = 0;
    while (diff !== 0 && rows.length > 0) {
      const row = rows[i % rows.length];
      if (diff > 0 && row.discountAmount < row.fee) {
        row.discountAmount += 1;
        diff -= 1;
      } else if (diff < 0 && row.discountAmount > 0) {
        row.discountAmount -= 1;
        diff += 1;
      }
      i += 1;
      if (i > rows.length * 400) break;
      if (rows.every((r) => (diff > 0 ? r.discountAmount >= r.fee : r.discountAmount <= 0))) break;
    }
    return rows.map((row) => ({ ...row, payable: row.fee - row.discountAmount }));
  })();
  const totalPayable = totalFee - totalDiscount;

  const handleDiscountChange = (value: string) => {
    const numericValue = Number(value);
    setDiscount(value !== "" && Number.isFinite(numericValue) && numericValue > 100 ? "100" : value);
    setErrors((current) => ({ ...current, discount: "" }));
  };

  const save = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (busy) return;
    const validation = admissionSchema.safeParse({ fullName, mobile, branchId, programId, courseIds, discount });
    if (!validation.success) {
      setErrors(zodFieldErrors(validation.error));
      return;
    }
    setErrors({});
    setBusy(true);
    try {
      const student = await eduLedgerApi.createAdmission({
        fullName: validation.data.fullName,
        mobile: validation.data.mobile,
        branchId: validation.data.branchId,
        programId: validation.data.programId,
        courseIds: validation.data.courseIds,
        discountPercent: Number(validation.data.discount),
      });
      toast.success("Admission saved.");
      router.push(`/dashboard/students/${student.studentId}`);
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not save admission.");
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="flex flex-col gap-5">
      <div>
        <h1 className="text-2xl font-semibold tracking-tight">Student Admission</h1>
        <p className="text-muted-foreground text-sm">
          Enroll a student, select courses, and confirm the fee snapshot before saving.
        </p>
      </div>

      <form onSubmit={save} className="grid gap-5 xl:grid-cols-[minmax(0,1.4fr)_minmax(340px,0.8fr)]">
        <div className="space-y-5">
          <Card>
            <CardHeader className="border-b">
              <div className="flex items-center gap-3">
                <div className="bg-primary/10 text-primary flex size-10 items-center justify-center rounded-xl">
                  <UserRound className="size-5" />
                </div>
                <div>
                  <CardTitle>Student information</CardTitle>
                  <CardDescription>Basic student details for admission.</CardDescription>
                </div>
              </div>
            </CardHeader>
            <CardContent className="grid gap-4 pt-6 sm:grid-cols-2">
              <div className="grid gap-2">
                <FormLabel htmlFor="student-name" required>
                  Student name
                </FormLabel>
                <Input
                  id="student-name"
                  value={fullName}
                  onChange={(e) => setFullName(e.target.value)}
                  aria-invalid={!!errors.fullName}
                  aria-describedby={errors.fullName ? "student-name-error" : undefined}
                  placeholder="Full name"
                />
                <FieldError id="student-name-error" message={errors.fullName} />
              </div>
              <div className="grid gap-2">
                <FormLabel htmlFor="mobile" required>
                  Mobile number
                </FormLabel>
                <Input
                  id="mobile"
                  value={mobile}
                  onChange={(e) => setMobile(e.target.value)}
                  aria-invalid={!!errors.mobile}
                  aria-describedby={errors.mobile ? "mobile-error" : undefined}
                  placeholder="01XXXXXXXXX"
                />
                <FieldError id="mobile-error" message={errors.mobile} />
              </div>
            </CardContent>
          </Card>

          <Card>
            <CardHeader className="border-b">
              <div className="flex items-center gap-3">
                <div className="bg-primary/10 text-primary flex size-10 items-center justify-center rounded-xl">
                  <GraduationCap className="size-5" />
                </div>
                <div>
                  <CardTitle>Program & courses</CardTitle>
                  <CardDescription>Select branch, program, and the courses for this admission.</CardDescription>
                </div>
              </div>
            </CardHeader>
            <CardContent className="space-y-5 pt-6">
              <div className="grid gap-4 sm:grid-cols-2">
                <div className="grid gap-2">
                  <FormLabel required>Branch</FormLabel>
                  <Select value={branchId} onValueChange={setBranchId}>
                    <SelectTrigger
                      className="w-full"
                      aria-invalid={!!errors.branchId}
                      aria-describedby={errors.branchId ? "branch-id-error" : undefined}
                    >
                      <SelectValue placeholder="Select a branch" />
                    </SelectTrigger>
                    <SelectContent>
                      {branches.length === 0 ? (
                        <div className="text-muted-foreground px-3 py-2 text-sm">No active branches</div>
                      ) : null}
                      {branches.map((branch) => (
                        <SelectItem key={branch.id} value={branch.id}>
                          {branch.name} ({branch.code})
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                  <FieldError id="branch-id-error" message={errors.branchId} />
                </div>
                <div className="grid gap-2">
                  <FormLabel required>Program</FormLabel>
                  <Select
                    value={programId}
                    onValueChange={(value) => {
                      setProgramId(value);
                      setCourseIds([]);
                      setErrors((c) => ({ ...c, programId: "", courseIds: "" }));
                    }}
                  >
                    <SelectTrigger
                      className="w-full"
                      aria-invalid={!!errors.programId}
                      aria-describedby={errors.programId ? "program-id-error" : undefined}
                    >
                      <SelectValue placeholder="Select a program" />
                    </SelectTrigger>
                    <SelectContent>
                      {programs.length === 0 ? (
                        <div className="text-muted-foreground px-3 py-2 text-sm">No active programs</div>
                      ) : null}
                      {programs.map((item) => (
                        <SelectItem key={item.id} value={item.id}>
                          {item.name}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                  <FieldError id="program-id-error" message={errors.programId} />
                </div>
              </div>

              <div className="grid gap-3">
                <div className="flex items-center justify-between gap-2">
                  <FormLabel required>Courses</FormLabel>
                  {selectedCourses.length > 0 ? (
                    <Badge variant="secondary">{selectedCourses.length} selected</Badge>
                  ) : null}
                </div>
                {!program ? (
                  <div className="text-muted-foreground rounded-lg border border-dashed p-6 text-sm">
                    Select a program to see available courses.
                  </div>
                ) : (
                  <div className="grid gap-2">
                    {program.courses
                      .filter((course) => course.isActive)
                      .map((course) => {
                        const checked = courseIds.includes(course.courseId);
                        return (
                          <label
                            key={course.courseId}
                            className={`flex cursor-pointer items-center gap-3 rounded-lg border p-4 text-sm transition-colors ${checked ? "border-primary/40 bg-primary/5" : "hover:bg-muted/30"}`}
                          >
                            <input
                              type="checkbox"
                              checked={checked}
                              onChange={(e) => {
                                setCourseIds((ids) =>
                                  e.target.checked
                                    ? [...ids, course.courseId]
                                    : ids.filter((id) => id !== course.courseId),
                                );
                                setErrors((c) => ({ ...c, courseIds: "" }));
                              }}
                            />
                            <div className="min-w-0 flex-1">
                              <div className="font-medium">{course.courseName}</div>
                              {course.description ? (
                                <div className="text-muted-foreground text-xs">{course.description}</div>
                              ) : null}
                            </div>
                            <div className="text-right">
                              <div className="font-semibold">{formatBdt(course.fee)}</div>
                              {checked ? <div className="text-primary text-xs">Selected</div> : null}
                            </div>
                          </label>
                        );
                      })}
                  </div>
                )}
                <FieldError id="course-ids-error" message={errors.courseIds} />
              </div>

              <div className="grid max-w-xs gap-2">
                <FormLabel htmlFor="discount" required>
                  Discount percent
                </FormLabel>
                <Input
                  id="discount"
                  type="number"
                  min="0"
                  max="100"
                  step="0.01"
                  value={discount}
                  onChange={(e) => handleDiscountChange(e.target.value)}
                  aria-invalid={!!errors.discount}
                  aria-describedby={errors.discount ? "discount-error" : undefined}
                />
                <FieldError id="discount-error" message={errors.discount} />
                <p className="text-muted-foreground text-xs">0–100, up to 2 decimal places.</p>
              </div>
            </CardContent>
          </Card>

          <div className="flex justify-end">
            <Button type="submit" disabled={busy} size="lg" className="min-w-44">
              {busy ? "Saving..." : "Save admission"}
            </Button>
          </div>
        </div>

        <div className="xl:sticky xl:top-20 xl:self-start">
          <Card className="overflow-hidden">
            <CardHeader className="border-b bg-muted/20">
              <CardTitle>Fee summary</CardTitle>
              <CardDescription>Course-wise fee snapshot preview before saving.</CardDescription>
            </CardHeader>
            <CardContent className="space-y-4 pt-6">
              {courseRows.length === 0 ? (
                <div className="text-muted-foreground rounded-lg border border-dashed p-8 text-center text-sm">
                  Select courses to preview the fee breakdown.
                </div>
              ) : (
                <div className="overflow-x-auto rounded-lg border">
                  <table className="w-full text-sm">
                    <thead>
                      <tr className="text-muted-foreground border-b bg-muted/30 text-left">
                        <th className="px-3 py-2 font-medium">Course</th>
                        <th className="px-3 py-2 text-right font-medium">Fee</th>
                        <th className="px-3 py-2 text-right font-medium">Discount</th>
                        <th className="px-3 py-2 text-right font-medium">Payable</th>
                      </tr>
                    </thead>
                    <tbody>
                      {courseRows.map((course) => (
                        <tr key={course.courseId} className="border-b last:border-0">
                          <td className="px-3 py-2">{course.courseName}</td>
                          <td className="px-3 py-2 text-right">{formatBdt(course.fee)}</td>
                          <td className="px-3 py-2 text-right text-muted-foreground">
                            -{formatBdt(course.discountAmount)}
                          </td>
                          <td className="px-3 py-2 text-right font-medium">{formatBdt(course.payable)}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}

              <div className="space-y-3 rounded-lg border bg-muted/10 p-4">
                <div className="flex items-center justify-between text-sm">
                  <span className="text-muted-foreground">Total fee</span>
                  <span className="font-semibold">{formatBdt(totalFee)}</span>
                </div>
                <div className="flex items-center justify-between text-sm">
                  <span className="text-muted-foreground">Discount ({Number.isFinite(percent) ? discount : "0"}%)</span>
                  <span className="font-semibold text-emerald-700 dark:text-emerald-400">
                    -{formatBdt(totalDiscount)}
                  </span>
                </div>
                <div className="border-t pt-3">
                  <div className="flex items-center justify-between">
                    <span className="font-medium">Total payable</span>
                    <span className="text-xl font-bold">{formatBdt(totalPayable)}</span>
                  </div>
                </div>
              </div>

              <div className="text-muted-foreground flex items-start gap-2 text-xs">
                <CheckCircle2 className="mt-0.5 size-4 shrink-0 text-primary" />
                <p>Fee, discount, and payable are saved as a snapshot at admission time.</p>
              </div>
            </CardContent>
          </Card>
        </div>
      </form>
    </div>
  );
}
