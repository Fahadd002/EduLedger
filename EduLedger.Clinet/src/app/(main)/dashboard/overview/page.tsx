import { Building2, GraduationCap, Users } from "lucide-react";

import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { apiGet } from "@/lib/api";
import type { Branch, Program, StudentListItem } from "@/types/eduledger";

export const dynamic = "force-dynamic";

async function load() {
  try {
    const [branches, programs, students] = await Promise.all([
      apiGet<Branch[]>("/api/branches"),
      apiGet<Program[]>("/api/programs"),
      apiGet<StudentListItem[]>("/api/students"),
    ]);
    return { branches, programs, students, error: null as string | null };
  } catch (e) {
    return { branches: [] as Branch[], programs: [] as Program[], students: [] as StudentListItem[], error: e instanceof Error ? e.message : "Failed to load data" };
  }
}

export default async function Page() {
  const { branches, programs, students, error } = await load();
  const totalDue = students.reduce((s, x) => s + (x.currentDue ?? 0), 0);
  const totalPaid = students.reduce((s, x) => s + (x.totalPaid ?? 0), 0);

  return (
    <div className="flex flex-col gap-4 md:gap-6">
      <div>
        <h1 className="text-2xl font-semibold tracking-tight">Overview</h1>
        <p className="text-muted-foreground text-sm">EduLedger admissions, programs, and payment snapshot.</p>
      </div>

      {error ? (
        <Card>
          <CardContent className="pt-6 text-sm text-muted-foreground">
            Could not load backend data: {error}. Ensure EduLedger.Server is running and <code>NEXT_PUBLIC_API_BASE_URL</code> is set.
          </CardContent>
        </Card>
      ) : null}

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <Card>
          <CardHeader className="flex flex-row items-center justify-between pb-2">
            <CardTitle className="text-sm font-medium">Students</CardTitle>
            <Users className="text-muted-foreground size-4" />
          </CardHeader>
          <CardContent><div className="text-2xl font-bold">{students.length}</div></CardContent>
        </Card>
        <Card>
          <CardHeader className="flex flex-row items-center justify-between pb-2">
            <CardTitle className="text-sm font-medium">Programs</CardTitle>
            <GraduationCap className="text-muted-foreground size-4" />
          </CardHeader>
          <CardContent><div className="text-2xl font-bold">{programs.length}</div></CardContent>
        </Card>
        <Card>
          <CardHeader className="flex flex-row items-center justify-between pb-2">
            <CardTitle className="text-sm font-medium">Branches</CardTitle>
            <Building2 className="text-muted-foreground size-4" />
          </CardHeader>
          <CardContent><div className="text-2xl font-bold">{branches.length}</div></CardContent>
        </Card>
        <Card>
          <CardHeader className="pb-2"><CardTitle className="text-sm font-medium">Collected / Due</CardTitle></CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">{totalPaid.toLocaleString()}</div>
            <p className="text-muted-foreground text-xs">Due: {totalDue.toLocaleString()}</p>
          </CardContent>
        </Card>
      </div>

      <div className="grid gap-4 xl:grid-cols-2">
        <Card>
          <CardHeader><CardTitle>Recent Students</CardTitle></CardHeader>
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
                        <td className="py-2 text-right">{s.currentDue.toLocaleString()}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </CardContent>
        </Card>

        <Card>
          <CardHeader><CardTitle>Programs</CardTitle></CardHeader>
          <CardContent>
            {programs.length === 0 ? (
              <p className="text-muted-foreground text-sm">No programs found.</p>
            ) : (
              <div className="space-y-3">
                {programs.slice(0, 8).map((p) => (
                  <div key={p.id} className="flex items-center justify-between gap-3 border-b pb-3 last:border-0 last:pb-0">
                    <div>
                      <div className="font-medium">{p.name}</div>
                      <div className="text-muted-foreground text-xs">{p.courses?.length ?? 0} course(s)</div>
                    </div>
                    <div className="text-sm font-medium">{p.totalFee.toLocaleString()}</div>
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
