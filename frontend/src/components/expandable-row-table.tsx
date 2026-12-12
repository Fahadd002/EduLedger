"use client";

import * as React from "react";
import { ArrowUpDown } from "lucide-react";
import { cn } from "cn";

export interface CourseRow {
  courseId: string;
  name: string;
  description?: string | null;
  fee: number;
  isActive: boolean;
}

export interface ProgramRow {
  id: string;
  name: string;
  description?: string | null;
  totalFee: number;
  isActive: boolean;
  courses: CourseRow[];
}

export interface ExpandableRowTableProps extends Omit<React.ComponentPropsWithoutRef<"div">, "title"> {
  title?: string;
  subtitle?: string;
  programs?: ProgramRow[];
  defaultExpanded?: string[];
  multiple?: boolean;
  formatMoney: (amount: number) => string;
  renderCourseAction?: (course: CourseRow) => React.ReactNode;
}

type SortKey = "name" | "description" | "courses" | "totalFee" | "status";
type SortDir = "asc" | "desc";

function useWidth(ref: React.RefObject<HTMLElement | null>) {
  const [width, setWidth] = React.useState(0);
  React.useEffect(() => {
    const el = ref.current;
    if (!el) return;
    const ro = new ResizeObserver(([entry]) => setWidth(entry.contentRect.width));
    ro.observe(el);
    return () => ro.disconnect();
  }, [ref]);
  return width;
}

function Chevron({ open }: { open: boolean }) {
  return (
    <svg width="14" height="14" viewBox="0 0 14 14" fill="none" aria-hidden="true" className="transition-transform duration-300" style={{ transform: open ? "rotate(90deg)" : "none" }}>
      <path d="M5 3l4 4-4 4" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  );
}

function comparePrograms(a: ProgramRow, b: ProgramRow, key: SortKey) {
  switch (key) {
    case "name": return a.name.localeCompare(b.name, undefined, { sensitivity: "base" });
    case "description": return (a.description ?? "").localeCompare(b.description ?? "", undefined, { sensitivity: "base" });
    case "courses": return a.courses.length - b.courses.length;
    case "totalFee": return a.totalFee - b.totalFee;
    case "status": return Number(a.isActive) - Number(b.isActive);
  }
}

export function ExpandableRowTable({
  title = "Programs",
  subtitle = "Click a program row to view its courses",
  programs = [],
  defaultExpanded = [],
  multiple = true,
  formatMoney,
  renderCourseAction,
  className,
  ...props
}: ExpandableRowTableProps) {
  const id = React.useId();
  const boxRef = React.useRef<HTMLDivElement>(null);
  const width = useWidth(boxRef);
  const compact = width > 0 && width < 860;
  const [open, setOpen] = React.useState<Set<string>>(() => new Set(defaultExpanded));
  const [sortKey, setSortKey] = React.useState<SortKey>("name");
  const [sortDir, setSortDir] = React.useState<SortDir>("asc");
  const [page, setPage] = React.useState(1);
  const pageSize = 10;

  const toggleSort = (key: SortKey) => {
    if (sortKey === key) setSortDir((d) => (d === "asc" ? "desc" : "asc"));
    else { setSortKey(key); setSortDir(key === "name" || key === "description" ? "asc" : "desc"); }
  };

  const sorted = React.useMemo(() => {
    const copy = [...programs];
    copy.sort((a, b) => {
      const r = comparePrograms(a, b, sortKey);
      return sortDir === "asc" ? r : -r;
    });
    return copy;
  }, [programs, sortKey, sortDir]);

  const totalPages = Math.max(1, Math.ceil(sorted.length / pageSize));
  const paged = React.useMemo(() => sorted.slice((page - 1) * pageSize, page * pageSize), [sorted, page]);
  React.useEffect(() => { setPage(1); }, [programs.length, sortKey, sortDir]);
  React.useEffect(() => { if (page > totalPages) setPage(totalPages); }, [page, totalPages]);

  const allOpen = paged.length > 0 && paged.every((p) => open.has(p.id));
  const toggle = (pid: string) =>
    setOpen((prev) => {
      const next = new Set(multiple ? prev : []);
      if (prev.has(pid)) next.delete(pid);
      else next.add(pid);
      return next;
    });

  const cols = compact
    ? "grid-cols-[32px_minmax(0,1.2fr)_minmax(0,1fr)_70px_90px]"
    : "grid-cols-[32px_minmax(0,1.2fr)_minmax(0,1fr)_90px_120px_100px]";

  const SortBtn = ({ label, k, align }: { label: string; k: SortKey; align?: "right" }) => (
    <button type="button" onClick={() => toggleSort(k)} className={cn("inline-flex cursor-pointer items-center gap-1 hover:text-foreground", align === "right" && "ml-auto")}>
      <span>{label}</span>
      <ArrowUpDown className={cn("size-3.5", sortKey === k ? "text-foreground" : "text-muted-foreground/60")} />
    </button>
  );

  return (
    <div ref={boxRef} className={cn("w-full overflow-hidden rounded-xl border bg-card text-card-foreground", className)} {...props}>
      <div className="flex flex-wrap items-start justify-between gap-3 border-b px-5 py-4">
        <div className="min-w-0">
          <p className="text-base font-semibold tracking-tight">{title}</p>
          {subtitle ? <p className="text-muted-foreground mt-1 text-sm">{subtitle}</p> : null}
        </div>
        {multiple && sorted.length > 0 ? (
          <button type="button" onClick={() => setOpen(allOpen ? new Set() : new Set(paged.map((p) => p.id)))} className="bg-muted hover:bg-muted/80 inline-flex cursor-pointer items-center gap-1.5 rounded-full px-3 py-1.5 text-xs font-medium">
            {allOpen ? "Collapse all" : "Expand all"}
          </button>
        ) : null}
      </div>

      <div role="table" aria-label={title}>
        <div role="rowgroup">
          <div role="row" className={cn("text-muted-foreground grid items-center gap-3 border-b bg-muted/30 px-5 py-2.5 text-[11px] font-medium uppercase tracking-[0.04em]", cols)}>
            <span role="columnheader" aria-label="Expand" />
            <span role="columnheader"><SortBtn label="Program" k="name" /></span>
            <span role="columnheader"><SortBtn label="Description" k="description" /></span>
            <span role="columnheader" className="text-right"><SortBtn label="Courses" k="courses" align="right" /></span>
            {!compact ? <span role="columnheader" className="text-right"><SortBtn label="Total Fee" k="totalFee" align="right" /></span> : null}
            <span role="columnheader" className="text-right"><SortBtn label="Status" k="status" align="right" /></span>
          </div>
        </div>

        <div role="rowgroup">
          {paged.length === 0 ? <div className="text-muted-foreground px-5 py-10 text-center text-sm">No programs found.</div> : null}
          {paged.map((p) => {
            const isOpen = open.has(p.id);
            const panelId = `${id}-${p.id}`;
            return (
              <div key={p.id} className="border-b last:border-b-0">
                <div role="row" onClick={() => toggle(p.id)} className={cn("grid cursor-pointer items-center gap-3 px-5 py-3 text-sm transition-colors hover:bg-muted/30", cols, isOpen && "bg-muted/20")}>
                  <span role="cell">
                    <button type="button" aria-expanded={isOpen} aria-controls={panelId} aria-label={`${isOpen ? "Hide" : "Show"} courses for ${p.name}`} onClick={(e) => { e.stopPropagation(); toggle(p.id); }}
                      className={cn("grid size-7 place-items-center rounded-md", isOpen ? "bg-muted text-foreground" : "text-muted-foreground")}>
                      <Chevron open={isOpen} />
                    </button>
                  </span>
                  <span role="cell" className="truncate font-medium">{p.name}</span>
                  <span role="cell" className="text-muted-foreground truncate">{p.description || "—"}</span>
                  <span role="cell" className="text-right tabular-nums">{p.courses.length}</span>
                  {!compact ? <span role="cell" className="text-right font-semibold tabular-nums">{formatMoney(p.totalFee)}</span> : null}
                  <span role="cell" className="text-right">
                    <span className={cn("inline-flex rounded-full px-2 py-0.5 text-[11px] font-medium", p.isActive ? "bg-emerald-500/10 text-emerald-700 dark:text-emerald-400" : "bg-muted text-muted-foreground")}>
                      {p.isActive ? "Active" : "Inactive"}
                    </span>
                  </span>
                </div>

                <div id={panelId} role="region" aria-label={`${p.name} courses`} className="grid transition-[grid-template-rows] duration-300 ease-out motion-reduce:transition-none" style={{ gridTemplateRows: isOpen ? "1fr" : "0fr" }} inert={!isOpen}>
                  <div className="overflow-hidden">
                    <div className="mx-5 mb-4 mt-1 rounded-xl border bg-muted/20 p-4 sm:mx-6" style={{ opacity: isOpen ? 1 : 0, transform: isOpen ? "none" : "translateY(-6px)", transition: "opacity 300ms, transform 300ms" }}>
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <p className="text-muted-foreground text-[11px] font-medium uppercase tracking-[0.04em]">Courses</p>
                        {compact ? <p className="text-sm font-medium">Total: {formatMoney(p.totalFee)}</p> : null}
                      </div>
                      <div className="mt-3 overflow-x-auto">
                        <table className="w-full min-w-[560px] text-sm">
                          <thead>
                            <tr className="text-muted-foreground border-b text-left">
                              <th className="py-2 pr-3 font-medium">Course</th>
                              <th className="py-2 pr-3 font-medium">Description</th>
                              <th className="py-2 pr-3 font-medium">Fee</th>
                              <th className="py-2 pr-3 font-medium">Status</th>
                              {renderCourseAction ? <th className="py-2 text-right font-medium">Update fee</th> : null}
                            </tr>
                          </thead>
                          <tbody>
                            {p.courses.map((c) => (
                              <tr key={c.courseId} className="border-b last:border-0 align-top">
                                <td className="py-3 pr-3 font-medium">{c.name}</td>
                                <td className="py-3 pr-3 text-muted-foreground">{c.description || "—"}</td>
                                <td className="py-3 pr-3 tabular-nums">{formatMoney(c.fee)}</td>
                                <td className="py-3 pr-3">
                                  <span className={cn("inline-flex rounded-full px-2 py-0.5 text-[11px] font-medium", c.isActive ? "bg-emerald-500/10 text-emerald-700 dark:text-emerald-400" : "bg-muted text-muted-foreground")}>
                                    {c.isActive ? "Active" : "Inactive"}
                                  </span>
                                </td>
                                {renderCourseAction ? <td className="py-3">{renderCourseAction(c)}</td> : null}
                              </tr>
                            ))}
                          </tbody>
                        </table>
                      </div>
                    </div>
                  </div>
                </div>
              </div>
            );
          })}
        </div>
      </div>

      {sorted.length > 0 ? (
        <div className="flex items-center justify-between gap-3 border-t px-5 py-3 text-sm">
          <p className="text-muted-foreground">Page {page} of {totalPages} · {sorted.length} program(s)</p>
          <div className="flex gap-2">
            <button type="button" className="inline-flex h-8 items-center rounded-md border px-3 text-sm disabled:opacity-50" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>Prev</button>
            <button type="button" className="inline-flex h-8 items-center rounded-md border px-3 text-sm disabled:opacity-50" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)}>Next</button>
          </div>
        </div>
      ) : null}
    </div>
  );
}
