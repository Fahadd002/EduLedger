"use client";

import * as React from "react";
import { toast } from "sonner";
import { Plus, X } from "lucide-react";

import { FieldError, FormLabel } from "@/components/forms/form-field";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import {
  Drawer, DrawerClose, DrawerContent, DrawerDescription, DrawerFooter, DrawerHeader, DrawerTitle, DrawerTrigger,
} from "@/components/ui/drawer";
import { ExpandableRowTable } from "@/components/expandable-row-table";
import { courseFeeSchema, programSchema, zodFieldErrors } from "@/lib/validation";
import { eduLedgerApi, formatBdt } from "@/services/eduledger";
import type { Program, ProgramCourse } from "@/types/eduledger";

export default function ProgramsPage() {
  const [programs, setPrograms] = React.useState<Program[]>([]);
  const [allCourses, setAllCourses] = React.useState<ProgramCourse[]>([]);
  const [programName, setProgramName] = React.useState("");
  const [description, setDescription] = React.useState("");
  const [selectedCourseIds, setSelectedCourseIds] = React.useState<string[]>([]);
  const [coursePick, setCoursePick] = React.useState("");
  const [busy, setBusy] = React.useState(false);
  const [updatingCourse, setUpdatingCourse] = React.useState("");
  const [programErrors, setProgramErrors] = React.useState<Record<string, string>>({});
  const [courseFeeErrors, setCourseFeeErrors] = React.useState<Record<string, string>>({});

  const [courseDrawerOpen, setCourseDrawerOpen] = React.useState(false);
  const [courseName, setCourseName] = React.useState("");
  const [courseDescription, setCourseDescription] = React.useState("");
  const [courseFee, setCourseFee] = React.useState("");
  const [courseBusy, setCourseBusy] = React.useState(false);
  const [courseErrors, setCourseErrors] = React.useState<Record<string, string>>({});

  const load = React.useCallback(async () => {
    try {
      const [programList, courseList] = await Promise.all([eduLedgerApi.getPrograms(), eduLedgerApi.getCourses()]);
      setPrograms(programList);
      setAllCourses(courseList);
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not load programs/courses.");
    }
  }, []);

  React.useEffect(() => { void load(); }, [load]);

  const resetCourseForm = () => { setCourseName(""); setCourseDescription(""); setCourseFee(""); setCourseErrors({}); };

  const createCourse = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const name = courseName.trim();
    if (!name) { setCourseErrors({ courseName: "Course name is required." }); return; }
    const feeValidation = courseFeeSchema.safeParse({ fee: courseFee });
    if (!feeValidation.success) { setCourseErrors({ fee: feeValidation.error.issues[0]?.message ?? "Invalid fee." }); return; }
    setCourseErrors({});
    setCourseBusy(true);
    try {
      const created = await eduLedgerApi.createCourse({ courseName: name, description: courseDescription.trim() || null, fee: Number(feeValidation.data.fee) });
      toast.success("Course created.");
      resetCourseForm();
      setCourseDrawerOpen(false);
      const courses = await eduLedgerApi.getCourses();
      setAllCourses(courses);
      setSelectedCourseIds((prev) => (prev.includes(created.courseId) ? prev : [...prev, created.courseId]));
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not create course.");
    } finally { setCourseBusy(false); }
  };

  const createProgram = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const selected = allCourses.filter((c) => selectedCourseIds.includes(c.courseId));
    const validation = programSchema.safeParse({
      name: programName,
      description,
      courses: selected.map((c) => ({ courseName: c.courseName, description: c.description ?? "", fee: String(c.fee) })),
    });
    if (!validation.success) { setProgramErrors(zodFieldErrors(validation.error)); return; }
    setProgramErrors({});
    setBusy(true);
    try {
      await eduLedgerApi.createProgram({
        name: validation.data.name,
        description: validation.data.description || null,
        isActive: true,
        courses: selected.map((c) => ({ courseName: c.courseName, description: c.description ?? null, fee: c.fee })),
      });
      setProgramName(""); setDescription(""); setSelectedCourseIds([]); setCoursePick(""); setProgramErrors({});
      toast.success("Program created.");
      await load();
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not create program.");
    } finally { setBusy(false); }
  };

  const updateFee = async (courseId: string, value: string) => {
    const validation = courseFeeSchema.safeParse({ fee: value });
    if (!validation.success) { setCourseFeeErrors((c) => ({ ...c, [courseId]: validation.error.issues[0]?.message ?? "Invalid fee." })); return; }
    setCourseFeeErrors((c) => ({ ...c, [courseId]: "" }));
    setUpdatingCourse(courseId);
    try {
      await eduLedgerApi.updateCourseFee(courseId, Number(validation.data.fee));
      toast.success("Course fee updated.");
      await load();
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not update course fee.");
    } finally { setUpdatingCourse(""); }
  };

  const availableCourses = allCourses.filter((c) => !selectedCourseIds.includes(c.courseId));
  const selectedCourses = allCourses.filter((c) => selectedCourseIds.includes(c.courseId));

  return (
    <div className="flex flex-col gap-5">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">Programs</h1>
          <p className="text-muted-foreground text-sm">Create courses, then create programs by selecting courses.</p>
        </div>

        <Drawer direction="right" open={courseDrawerOpen} onOpenChange={(v) => { setCourseDrawerOpen(v); if (!v) resetCourseForm(); }}>
          <DrawerTrigger asChild>
            <Button><Plus className="size-4" /> Create course</Button>
          </DrawerTrigger>
          <DrawerContent className="!w-[90vw] sm:!max-w-3xl">
            <DrawerHeader className="border-b">
              <DrawerTitle>Create course</DrawerTitle>
              <DrawerDescription>Create a course first. Then select it in the program form.</DrawerDescription>
            </DrawerHeader>
            <div className="min-h-0 flex-1 space-y-6 overflow-y-auto p-4">
              <form className="grid gap-4 rounded-lg border p-4" onSubmit={createCourse}>
                <div className="grid gap-4 md:grid-cols-3">
                  <div className="grid gap-2">
                    <FormLabel htmlFor="course-name" required>Course name</FormLabel>
                    <Input id="course-name" value={courseName} onChange={(e) => setCourseName(e.target.value)} aria-invalid={!!courseErrors.courseName} aria-describedby={courseErrors.courseName ? "course-name-error" : undefined} placeholder="e.g. HTML Basics" />
                    <FieldError id="course-name-error" message={courseErrors.courseName} />
                  </div>
                  <div className="grid gap-2">
                    <FormLabel htmlFor="course-fee" required>Fee (৳)</FormLabel>
                    <Input id="course-fee" type="number" min="0" step="1" value={courseFee} onChange={(e) => setCourseFee(e.target.value)} aria-invalid={!!courseErrors.fee} aria-describedby={courseErrors.fee ? "course-fee-error" : undefined} placeholder="0" />
                    <FieldError id="course-fee-error" message={courseErrors.fee} />
                  </div>
                  <div className="grid gap-2">
                    <FormLabel htmlFor="course-desc">Description</FormLabel>
                    <Input id="course-desc" value={courseDescription} onChange={(e) => setCourseDescription(e.target.value)} placeholder="Optional" />
                  </div>
                </div>
                <div className="flex gap-2">
                  <Button type="submit" disabled={courseBusy}>{courseBusy ? "Saving..." : "Create course"}</Button>
                  <DrawerClose asChild><Button type="button" variant="outline">Close</Button></DrawerClose>
                </div>
              </form>

              <div>
                <div className="mb-3 flex items-center justify-between gap-2">
                  <div>
                    <h3 className="font-medium">Existing courses</h3>
                    <p className="text-muted-foreground text-sm">Created courses appear here and in the program dropdown.</p>
                  </div>
                  <Badge variant="secondary">{allCourses.length}</Badge>
                </div>
                <div className="overflow-x-auto rounded-lg border">
                  <table className="w-full min-w-[640px] text-sm">
                    <thead>
                      <tr className="text-muted-foreground border-b bg-muted/30 text-left">
                        <th className="px-3 py-2 font-medium">Course</th>
                        <th className="px-3 py-2 font-medium">Description</th>
                        <th className="px-3 py-2 font-medium">Fee</th>
                        <th className="px-3 py-2 font-medium">Status</th>
                      </tr>
                    </thead>
                    <tbody>
                      {allCourses.length === 0 ? (
                        <tr><td colSpan={4} className="text-muted-foreground px-3 py-8 text-center">No courses yet.</td></tr>
                      ) : allCourses.map((course) => (
                        <tr key={course.courseId} className="border-b last:border-0">
                          <td className="px-3 py-2 font-medium">{course.courseName}</td>
                          <td className="px-3 py-2 text-muted-foreground">{course.description || "—"}</td>
                          <td className="px-3 py-2">{formatBdt(course.fee)}</td>
                          <td className="px-3 py-2"><Badge variant={course.isActive ? "secondary" : "outline"}>{course.isActive ? "Active" : "Inactive"}</Badge></td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>
            </div>
          </DrawerContent>
        </Drawer>
      </div>

      <div className="grid gap-5 xl:grid-cols-[420px_minmax(0,1fr)]">
        <Card className="h-fit">
          <CardHeader>
            <CardTitle>Create program</CardTitle>
            <CardDescription>Select courses for this program. If a course is missing, create it first.</CardDescription>
          </CardHeader>
          <CardContent>
            <form className="grid gap-4" onSubmit={createProgram}>
              <div className="grid gap-2">
                <FormLabel htmlFor="program-name" required>Program name</FormLabel>
                <Input id="program-name" value={programName} onChange={(e) => setProgramName(e.target.value)} aria-invalid={!!programErrors.name} aria-describedby={programErrors.name ? "program-name-error" : undefined} placeholder="e.g. Web Development" />
                <FieldError id="program-name-error" message={programErrors.name} />
              </div>
              <div className="grid gap-2">
                <FormLabel htmlFor="program-description">Description</FormLabel>
                <Input id="program-description" value={description} onChange={(e) => setDescription(e.target.value)} placeholder="Optional" />
              </div>

              <div className="grid gap-2">
                <div className="flex items-center justify-between gap-2">
                  <FormLabel required>Courses</FormLabel>
                  <Button type="button" variant="ghost" size="sm" className="h-auto px-0 text-primary" onClick={() => setCourseDrawerOpen(true)}>+ New course</Button>
                </div>
                <Select value={coursePick} onValueChange={(value) => { if (!value) return; setSelectedCourseIds((ids) => ids.includes(value) ? ids : [...ids, value]); setCoursePick(""); setProgramErrors((c) => ({ ...c, courses: "" })); }}>
                  <SelectTrigger className="w-full">
                    <SelectValue placeholder="Select a course" />
                  </SelectTrigger>
                  <SelectContent>
                    {availableCourses.length === 0 ? <div className="text-muted-foreground px-3 py-2 text-sm">No more courses available</div> : null}
                    {availableCourses.map((course) => (
                      <SelectItem key={course.courseId} value={course.courseId}>{course.courseName} ({formatBdt(course.fee)})</SelectItem>
                    ))}
                  </SelectContent>
                </Select>
                <FieldError id="program-courses-error" message={programErrors.courses} />

                {selectedCourses.length > 0 ? (
                  <div className="space-y-2 rounded-lg border p-3">
                    {selectedCourses.map((course) => (
                      <div key={course.courseId} className="flex items-center justify-between gap-2 rounded-md bg-muted/30 px-3 py-2 text-sm">
                        <div className="min-w-0">
                          <div className="truncate font-medium">{course.courseName}</div>
                          <div className="text-muted-foreground text-xs">{formatBdt(course.fee)}</div>
                        </div>
                        <Button type="button" variant="ghost" size="icon" className="size-8 shrink-0" onClick={() => setSelectedCourseIds((ids) => ids.filter((id) => id !== course.courseId))}>
                          <X className="size-4" />
                          <span className="sr-only">Remove {course.courseName}</span>
                        </Button>
                      </div>
                    ))}
                  </div>
                ) : <p className="text-muted-foreground text-xs">No courses selected.</p>}
              </div>

              <Button type="submit" disabled={busy} className="w-full">{busy ? "Saving..." : "Create program"}</Button>
            </form>
          </CardContent>
        </Card>

        <div className="min-w-0">
          <ExpandableRowTable
            title="Programs & courses"
            subtitle="Click a program row to view courses and update course fees."
            programs={programs.map((p) => ({
              id: p.id,
              name: p.name,
              description: p.description,
              totalFee: p.totalFee,
              isActive: p.isActive,
              courses: p.courses.map((c) => ({ courseId: c.courseId, name: c.courseName, description: c.description, fee: c.fee, isActive: c.isActive })),
            }))}
            formatMoney={formatBdt}
            renderCourseAction={(course) => (
              <CourseFeeAction courseId={course.courseId} fee={course.fee} error={courseFeeErrors[course.courseId]} busy={updatingCourse === course.courseId} onSave={updateFee} />
            )}
          />
        </div>
      </div>
    </div>
  );
}

function CourseFeeAction({ courseId, fee, error, busy, onSave }: { courseId: string; fee: number; error?: string; busy: boolean; onSave: (courseId: string, fee: string) => Promise<void>; }) {
  const [value, setValue] = React.useState(String(fee));
  React.useEffect(() => setValue(String(fee)), [fee]);
  return (
    <div className="flex items-start justify-end gap-2">
      <div className="grid gap-1">
        <Input id={`${courseId}-fee`} type="number" min="0" step="1" value={value} className="h-9 w-32"
          aria-invalid={!!error} aria-describedby={error ? `${courseId}-fee-error` : undefined}
          onChange={(e) => setValue(e.target.value)} />
        <FieldError id={`${courseId}-fee-error`} message={error} />
      </div>
      <Button type="button" size="sm" variant="outline" disabled={busy} onClick={() => void onSave(courseId, value)}>{busy ? "Saving..." : "Save"}</Button>
    </div>
  );
}
