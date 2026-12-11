"use client";

import * as React from "react";

import { useRouter } from "next/navigation";

import { toast } from "sonner";

import { FieldError, FormLabel } from "@/components/forms/form-field";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { admissionSchema, zodFieldErrors } from "@/lib/validation";
import { eduLedgerApi, formatBdt } from "@/services/eduledger";
import type { Branch, Program } from "@/types/eduledger";

export default function AdmissionPage() {
  const router = useRouter();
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
        const saved = window.sessionStorage.getItem("eduledger.selectedBranch");
        setBranchId(activeBranches.find((branch) => branch.id === saved)?.id ?? activeBranches[0]?.id ?? "");
      })
      .catch((error: unknown) =>
        toast.error(error instanceof Error ? error.message : "Could not load admission form."),
      );
  }, []);

  const program = programs.find((item) => item.id === programId);
  const selectedCourses =
    program?.courses.filter((course) => course.isActive && courseIds.includes(course.courseId)) ?? [];
  const totalFee = selectedCourses.reduce((sum, course) => sum + course.fee, 0);
  const percent = Number(discount);
  const totalDiscount = Math.round((totalFee * percent) / 100);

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
    <div className="flex flex-col gap-4">
      <div>
        <h1 className="text-2xl font-semibold">Student admission</h1>
        <p className="text-muted-foreground text-sm">Select courses and confirm the student's fee snapshot.</p>
      </div>
      <form onSubmit={save} className="grid gap-4 xl:grid-cols-[minmax(0,1fr)_340px]">
        <Card>
          <CardHeader>
            <CardTitle>Admission details</CardTitle>
          </CardHeader>
          <CardContent className="grid gap-4">
            <div className="grid gap-4 sm:grid-cols-2">
              <div className="grid gap-2">
                <FormLabel htmlFor="student-name" required>
                  Student name
                </FormLabel>
                <Input
                  id="student-name"
                  value={fullName}
                  onChange={(event) => setFullName(event.target.value)}
                  aria-invalid={!!errors.fullName}
                  aria-describedby={errors.fullName ? "student-name-error" : undefined}
                />
                <FieldError id="student-name-error" message={errors.fullName} />
              </div>
              <div className="grid gap-2">
                <FormLabel htmlFor="mobile" required>
                  Mobile
                </FormLabel>
                <Input
                  id="mobile"
                  value={mobile}
                  onChange={(event) => setMobile(event.target.value)}
                  aria-invalid={!!errors.mobile}
                  aria-describedby={errors.mobile ? "mobile-error" : undefined}
                />
                <FieldError id="mobile-error" message={errors.mobile} />
              </div>
              <div className="grid gap-2">
                <FormLabel required>Branch</FormLabel>
                <Select value={branchId} onValueChange={setBranchId}>
                  <SelectTrigger
                    aria-invalid={!!errors.branchId}
                    aria-describedby={errors.branchId ? "branch-id-error" : undefined}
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
                <FieldError id="branch-id-error" message={errors.branchId} />
              </div>
              <div className="grid gap-2">
                <FormLabel required>Program</FormLabel>
                <Select
                  value={programId}
                  onValueChange={(value) => {
                    setProgramId(value);
                    setCourseIds([]);
                    setErrors((current) => ({ ...current, programId: "", courseIds: "" }));
                  }}
                >
                  <SelectTrigger
                    aria-invalid={!!errors.programId}
                    aria-describedby={errors.programId ? "program-id-error" : undefined}
                  >
                    <SelectValue placeholder="Select program" />
                  </SelectTrigger>
                  <SelectContent>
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
            <div className="grid gap-2">
              <FormLabel required>Courses</FormLabel>
              {program?.courses
                .filter((course) => course.isActive)
                .map((course) => (
                  <label key={course.courseId} className="flex items-center gap-3 rounded-md border p-3 text-sm">
                    <input
                      type="checkbox"
                      checked={courseIds.includes(course.courseId)}
                      onChange={(event) => {
                        setCourseIds((ids) =>
                          event.target.checked ? [...ids, course.courseId] : ids.filter((id) => id !== course.courseId),
                        );
                        setErrors((current) => ({ ...current, courseIds: "" }));
                      }}
                    />
                    <span className="flex-1">{course.courseName}</span>
                    <strong>{formatBdt(course.fee)}</strong>
                  </label>
                ))}
              {!program ? <p className="text-muted-foreground text-sm">Select a program to see its courses.</p> : null}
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
                onChange={(event) => setDiscount(event.target.value)}
                aria-invalid={!!errors.discount}
                aria-describedby={errors.discount ? "discount-error" : undefined}
              />
              <FieldError id="discount-error" message={errors.discount} />
            </div>
            <Button type="submit" disabled={busy}>
              {busy ? "Saving…" : "Save admission"}
            </Button>
          </CardContent>
        </Card>
        <Card className="h-fit">
          <CardHeader>
            <CardTitle>Fee summary</CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            {selectedCourses.length === 0 ? (
              <p className="text-muted-foreground text-sm">Select courses to preview fees.</p>
            ) : null}
            {selectedCourses.map((course) => (
              <div key={course.courseId} className="flex justify-between gap-2 border-b pb-2 text-sm">
                <span>{course.courseName}</span>
                <span>{formatBdt(course.fee)}</span>
              </div>
            ))}
            <div className="flex justify-between text-sm">
              <span>Total fee</span>
              <strong>{formatBdt(totalFee)}</strong>
            </div>
            <div className="flex justify-between text-sm">
              <span>Discount</span>
              <strong>−{formatBdt(totalDiscount)}</strong>
            </div>
            <div className="flex justify-between border-t pt-3">
              <span>Payable</span>
              <strong>{formatBdt(totalFee - totalDiscount)}</strong>
            </div>
          </CardContent>
        </Card>
      </form>
    </div>
  );
}
