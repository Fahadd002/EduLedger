"use client";

import * as React from "react";

import Link from "next/link";

import { toast } from "sonner";

import { FieldError, FormLabel } from "@/components/forms/form-field";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { studentSearchSchema, zodFieldErrors } from "@/lib/validation";
import { eduLedgerApi, formatBdt } from "@/services/eduledger";
import type { StudentListItem } from "@/types/eduledger";

export default function StudentsPage() {
  const [students, setStudents] = React.useState<StudentListItem[]>([]);
  const [name, setName] = React.useState("");
  const [mobile, setMobile] = React.useState("");
  const [loading, setLoading] = React.useState(false);
  const [errors, setErrors] = React.useState<Record<string, string>>({});

  const load = React.useCallback(async (filters?: { name?: string; mobile?: string }) => {
    setLoading(true);
    try {
      setStudents(await eduLedgerApi.getStudents(filters));
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not load students.");
    } finally {
      setLoading(false);
    }
  }, []);

  React.useEffect(() => {
    void load();
  }, [load]);

  const search = (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const validation = studentSearchSchema.safeParse({ name, mobile });
    if (!validation.success) {
      setErrors(zodFieldErrors(validation.error));
      return;
    }
    setErrors({});
    void load({ name: validation.data.name || undefined, mobile: validation.data.mobile || undefined });
  };

  return (
    <div className="flex flex-col gap-4">
      <div>
        <h1 className="text-2xl font-semibold">Students</h1>
        <p className="text-muted-foreground text-sm">Search admissions and review balances.</p>
      </div>
      <Card>
        <CardHeader>
          <CardTitle>Search students</CardTitle>
        </CardHeader>
        <CardContent>
          <form className="flex flex-wrap items-end gap-3" onSubmit={search}>
            <div className="grid min-w-48 flex-1 gap-2">
              <FormLabel htmlFor="student-name-search">Name</FormLabel>
              <Input
                id="student-name-search"
                value={name}
                onChange={(event) => setName(event.target.value)}
                aria-invalid={!!errors.name}
                aria-describedby={errors.name ? "student-name-search-error" : undefined}
              />
              <FieldError id="student-name-search-error" message={errors.name} />
            </div>
            <div className="grid min-w-48 flex-1 gap-2">
              <FormLabel htmlFor="student-mobile-search">Mobile</FormLabel>
              <Input
                id="student-mobile-search"
                value={mobile}
                onChange={(event) => setMobile(event.target.value)}
                aria-invalid={!!errors.mobile}
                aria-describedby={errors.mobile ? "student-mobile-search-error" : undefined}
              />
              <FieldError id="student-mobile-search-error" message={errors.mobile} />
            </div>
            <Button type="submit" disabled={loading}>
              {loading ? "Searching…" : "Search"}
            </Button>
            <Button
              type="button"
              variant="outline"
              onClick={() => {
                setName("");
                setMobile("");
                void load();
              }}
            >
              Clear
            </Button>
          </form>
        </CardContent>
      </Card>
      <Card>
        <CardHeader>
          <CardTitle>{loading ? "Loading…" : `Students (${students.length})`}</CardTitle>
        </CardHeader>
        <CardContent>
          {students.length === 0 && !loading ? (
            <p className="text-muted-foreground text-sm">No matching students.</p>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full min-w-[700px] text-sm">
                <thead>
                  <tr className="text-muted-foreground border-b text-left">
                    <th className="py-2 pr-3">Student</th>
                    <th className="py-2 pr-3">Program</th>
                    <th className="py-2 pr-3 text-right">Payable</th>
                    <th className="py-2 pr-3 text-right">Paid</th>
                    <th className="py-2 pr-3 text-right">Due</th>
                    <th className="py-2" />
                  </tr>
                </thead>
                <tbody>
                  {students.map((student) => (
                    <tr key={student.enrollmentId} className="border-b last:border-0">
                      <td className="py-3 pr-3">
                        <strong className="block">{student.studentName}</strong>
                        <span className="text-muted-foreground">{student.mobile}</span>
                      </td>
                      <td className="py-3 pr-3">{student.programName}</td>
                      <td className="py-3 pr-3 text-right">{formatBdt(student.totalPayable)}</td>
                      <td className="py-3 pr-3 text-right">{formatBdt(student.totalPaid)}</td>
                      <td className="py-3 pr-3 text-right font-medium">{formatBdt(student.currentDue)}</td>
                      <td className="py-3 text-right">
                        <Button asChild size="sm" variant="outline">
                          <Link href={`/dashboard/students/${student.studentId}`}>Details</Link>
                        </Button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </CardContent>
      </Card>
    </div>
  );
}
