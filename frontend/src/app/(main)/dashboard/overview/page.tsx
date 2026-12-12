import type { ReactNode } from "react";

import { Building2, GraduationCap, Users } from "lucide-react";

import { ProgramCollectionChart } from "@/components/report-charts";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { apiGet } from "@/lib/api";
import { formatBdt } from "@/services/eduledger";
import type { Branch, Program, StudentListItem } from "@/types/eduledger";

export const dynamic = "force-dynamic";

async function load() {
  try {
    const [branches, programs, students] = await Promise.all([
      apiGet<Branch[]>("/branches"),
      apiGet<Program[]>("/programs"),
      apiGet<StudentListItem[]>("/students"),
    ]);
    return { branches, programs, students, error: null as string | null };
  } catch (e) {
    return {
      branches: [] as Branch[],
      programs: [] as Program[],
      students: [] as StudentListItem[],
      error: e instanceof Error ? e.message : "Could not load data. Please try again.",
    };
  }
}

export default async function Page() {
  const { branches, programs, students, error } = await load();
  const totalDue = students.reduce((s, x) => s + (x.currentDue ?? 0), 0);
  const totalPaid = students.reduce((s, x) => s + (x.totalPaid ?? 0), 0);
  const programStats = new Map<string, { paid: number; due: number }>();
  for (const student of students) {
    const current = programStats.get(student.programName) ?? { paid: 0, due: 0 };
    current.paid += student.totalPaid ?? 0;
    current.due += student.currentDue ?? 0;
    programStats.set(student.programName, current);
  }
  const programRows = programs
    .map((program) => ({
      name: program.name,
      ...(programStats.get(program.name) ?? { paid: 0, due: 0 }),
    }))
    .sort((a, b) => b.due - a.due);

  return (
    <div className="flex flex-col gap-4 md:gap-6">
      <div>
        <h1 className="text-2xl font-semibold tracking-tight">Overview</h1>
        <p className="text-muted-foreground text-sm">EduLedger admissions, programs, and payment snapshot.</p>
      </div>

      {error ? (
        <Card>
          <CardContent className="pt-6 text-sm text-muted-foreground">{error}</CardContent>
        </Card>
      ) : null}

      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <MetricCard
          label="Students"
          value={String(students.length)}
          detail="Enrolled students"
          icon={<Users className="size-4" />}
        />
        <MetricCard
          label="Programs"
          value={String(programs.length)}
          detail="Available programs"
          icon={<GraduationCap className="size-4" />}
        />
        <MetricCard
          label="Branches"
          value={String(branches.length)}
          detail="Registered branches"
          icon={<Building2 className="size-4" />}
        />
        <Card size="sm" className="bg-linear-to-t from-primary/5 to-card shadow-xs">
          <CardHeader>
            <CardDescription>Collected / due</CardDescription>
            <div className="text-xl font-semibold leading-none tracking-tight tabular-nums">{formatBdt(totalPaid)}</div>
          </CardHeader>
          <CardContent>
            <p className="text-muted-foreground text-xs">Outstanding: {formatBdt(totalDue)}</p>
          </CardContent>
        </Card>
      </div>

      <div className="grid gap-4 xl:grid-cols-2">
        <Card size="sm">
          <CardHeader>
            <CardTitle>Program collection analysis</CardTitle>
            <p className="text-muted-foreground text-sm">
              Side-by-side comparison of collected and outstanding amounts.
            </p>
          </CardHeader>
          <CardContent>
            {programRows.length === 0 ? (
              <p className="text-muted-foreground text-sm">No program data found.</p>
            ) : (
              <ProgramCollectionChart
                data={programRows.slice(0, 7).map(({ name, paid, due }) => ({ name, paid, due }))}
              />
            )}
          </CardContent>
        </Card>

        <Card size="sm">
          <CardHeader>
            <CardTitle>Recent students</CardTitle>
          </CardHeader>
          <CardContent>
            {students.length === 0 ? (
              <p className="text-muted-foreground text-sm">No students found.</p>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-sm">
                  <thead>
                    <tr className="text-muted-foreground border-b text-left">
                      <th className="py-2 pr-3 font-medium">Name</th>
                      <th className="py-2 pr-3 font-medium">Mobile</th>
                      <th className="py-2 pr-3 font-medium">Program</th>
                      <th className="py-2 text-right font-medium">Due</th>
                    </tr>
                  </thead>
                  <tbody>
                    {students.slice(0, 8).map((s) => (
                      <tr key={s.enrollmentId} className="border-b last:border-0">
                        <td className="py-2 pr-3">{s.studentName}</td>
                        <td className="py-2 pr-3">{s.mobile}</td>
                        <td className="py-2 pr-3">{s.programName}</td>
                        <td className="py-2 text-right">{"\u09F3" + s.currentDue.toLocaleString("en-BD")}</td>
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
            <CardTitle>Programs</CardTitle>
          </CardHeader>
          <CardContent>
            {programs.length === 0 ? (
              <p className="text-muted-foreground text-sm">No programs found.</p>
            ) : (
              <div className="space-y-3">
                {programs.slice(0, 8).map((p) => (
                  <div
                    key={p.id}
                    className="flex items-center justify-between gap-3 border-b pb-3 last:border-0 last:pb-0"
                  >
                    <div>
                      <div className="font-medium">{p.name}</div>
                      <div className="text-muted-foreground text-xs">{p.courses?.length ?? 0} course(s)</div>
                    </div>
                    <div className="text-sm font-medium">{"\u09F3" + p.totalFee.toLocaleString("en-BD")}</div>
                  </div>
                ))}
              </div>
            )}
          </CardContent>
        </Card>
      </div>
    </div>
  );
}

function MetricCard({ label, value, detail, icon }: { label: string; value: string; detail: string; icon: ReactNode }) {
  return (
    <Card size="sm" className="bg-linear-to-t from-primary/5 to-card shadow-xs">
      <CardHeader className="flex flex-row items-center justify-between gap-2">
        <div className="min-w-0">
          <CardDescription>{label}</CardDescription>
          <div className="mt-1 text-xl font-semibold leading-none tracking-tight tabular-nums">{value}</div>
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
