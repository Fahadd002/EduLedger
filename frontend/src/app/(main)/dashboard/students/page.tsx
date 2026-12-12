"use client";

import * as React from "react";
import Link from "next/link";
import { toast } from "sonner";
import { ArrowUpDown, ChevronLeft, ChevronRight } from "lucide-react";

import { FieldError, FormLabel } from "@/components/forms/form-field";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { studentSearchSchema, zodFieldErrors } from "@/lib/validation";
import { eduLedgerApi, formatBdt } from "@/services/eduledger";
import type { StudentListItem } from "@/types/eduledger";

type SortKey = "studentName" | "mobile" | "programName" | "totalPayable" | "totalPaid" | "currentDue";
type SortDir = "asc" | "desc";

function compare(a: StudentListItem, b: StudentListItem, key: SortKey) {
  const va = a[key];
  const vb = b[key];
  if (typeof va === "number" && typeof vb === "number") return va - vb;
  return String(va).localeCompare(String(vb), undefined, { numeric: true, sensitivity: "base" });
}

export default function StudentsPage() {
  const [students, setStudents] = React.useState<StudentListItem[]>([]);
  const [name, setName] = React.useState("");
  const [mobile, setMobile] = React.useState("");
  const [loading, setLoading] = React.useState(false);
  const [errors, setErrors] = React.useState<Record<string, string>>({});
  const [sortKey, setSortKey] = React.useState<SortKey>("studentName");
  const [sortDir, setSortDir] = React.useState<SortDir>("asc");
  const [page, setPage] = React.useState(1);
  const [total, setTotal] = React.useState(0);
  const pageSize = 10;
  const [filters, setFilters] = React.useState<{ name?: string; mobile?: string }>({});

  const load = React.useCallback(async (nextFilters: { name?: string; mobile?: string }, nextPage: number) => {
    setLoading(true);
    try {
      const res = await eduLedgerApi.getStudentsPaged({ ...nextFilters, pageIndex: nextPage, pageSize });
      setStudents(res.items);
      setTotal(res.total);
      setPage(nextPage);
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not load students.");
    } finally {
      setLoading(false);
    }
  }, []);

  React.useEffect(() => { void load({}, 1); }, [load]);

  const search = (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const q = name.trim();
    const isMobile = /^[0-9+\-\s]+$/.test(q) && q.length > 0;
    const next = q ? (isMobile ? { mobile: q } : { name: q }) : {};
    setErrors({});
    setFilters(next);
    void load(next, 1);
  };

  const toggleSort = (key: SortKey) => {
    if (sortKey === key) setSortDir((d) => (d === "asc" ? "desc" : "asc"));
    else { setSortKey(key); setSortDir(key === "studentName" || key === "programName" || key === "mobile" ? "asc" : "desc"); }
  };

  const sorted = React.useMemo(() => {
    const copy = [...students];
    copy.sort((a, b) => {
      const r = compare(a, b, sortKey);
      return sortDir === "asc" ? r : -r;
    });
    return copy;
  }, [students, sortKey, sortDir]);

  const totalPages = Math.max(1, Math.ceil(total / pageSize));
  const paged = sorted;

  const SortHead = ({ label, k, align }: { label: string; k: SortKey; align?: "right" }) => (
    <th className={`py-3 pr-3 ${align === "right" ? "text-right" : "text-left"}`}>
      <button type="button" className="inline-flex cursor-pointer items-center gap-1 font-medium hover:text-foreground" onClick={() => toggleSort(k)}>
        {label}
        <ArrowUpDown className={`size-3.5 ${sortKey === k ? "text-foreground" : "text-muted-foreground/60"}`} />
      </button>
    </th>
  );

  return (
    <div className="flex flex-col gap-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">Students</h1>
          <p className="text-muted-foreground text-sm">Search admissions, review balances, and collect payments.</p>
        </div>
        <form className="flex w-full max-w-sm items-center gap-2" onSubmit={search}>
          <Input id="student-search" value={name} onChange={(e) => setName(e.target.value)} placeholder="Search name or mobile..." className="h-9" />
          <Button type="submit" size="sm" disabled={loading}>{loading ? "..." : "Search"}</Button>
          {(name || mobile) ? <Button type="button" variant="ghost" size="sm" onClick={() => { setName(""); setMobile(""); setErrors({}); setFilters({}); void load({}, 1); }}>Clear</Button> : null}
        </form>
      </div>

      <Card>
        <CardHeader className="flex flex-row items-center justify-between gap-3">
          <CardTitle>Student list</CardTitle>
          <p className="text-muted-foreground text-sm">{loading ? "Loading..." : `Total students: ${total}`}</p>
        </CardHeader>
        <CardContent>
          {students.length === 0 && !loading ? (
            <div className="rounded-md border border-dashed p-8 text-center text-sm text-muted-foreground">No matching students found.</div>
          ) : (
            <>
              <div className="overflow-x-auto">
                <table className="w-full min-w-[760px] text-sm">
                  <thead>
                    <tr className="text-muted-foreground border-b">
                      <SortHead label="Student" k="studentName" />
                      <SortHead label="Mobile" k="mobile" />
                      <SortHead label="Program" k="programName" />
                      <SortHead label="Payable" k="totalPayable" align="right" />
                      <SortHead label="Paid" k="totalPaid" align="right" />
                      <SortHead label="Due" k="currentDue" align="right" />
                      <th className="py-3 text-right font-medium">Action</th>
                    </tr>
                  </thead>
                  <tbody>
                    {paged.map((student) => (
                      <tr key={student.enrollmentId} className="border-b last:border-0 hover:bg-muted/30">
                        <td className="py-3 pr-3 font-medium">{student.studentName}</td>
                        <td className="py-3 pr-3 text-muted-foreground">{student.mobile}</td>
                        <td className="py-3 pr-3">{student.programName}</td>
                        <td className="py-3 pr-3 text-right">{formatBdt(student.totalPayable)}</td>
                        <td className="py-3 pr-3 text-right">{formatBdt(student.totalPaid)}</td>
                        <td className="py-3 pr-3 text-right font-semibold">{formatBdt(student.currentDue)}</td>
                        <td className="py-3 text-right">
                          <Button asChild size="sm"><Link href={`/dashboard/students/${student.studentId}`}>Collect Payment</Link></Button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <div className="mt-4 flex items-center justify-between gap-3 text-sm">
                <p className="text-muted-foreground">Page {page} of {totalPages}</p>
                <div className="flex gap-2">
                  <Button type="button" variant="outline" size="sm" disabled={page <= 1} onClick={() => void load(filters, page - 1)}><ChevronLeft className="size-4" />Prev</Button>
                  <Button type="button" variant="outline" size="sm" disabled={page >= totalPages} onClick={() => void load(filters, page + 1)}>Next<ChevronRight className="size-4" /></Button>
                </div>
              </div>
            </>
          )}
        </CardContent>
      </Card>
    </div>
  );
}