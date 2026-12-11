"use client";

import * as React from "react";

import { toast } from "sonner";

import { FieldError, FormLabel } from "@/components/forms/form-field";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { branchSchema, courseFeeSchema, programSchema, zodFieldErrors } from "@/lib/validation";
import { eduLedgerApi, formatBdt } from "@/services/eduledger";
import type { Branch, Program } from "@/types/eduledger";

type CourseInput = { id: string; courseName: string; description: string; fee: string };
const emptyCourse = (id: string): CourseInput => ({ id, courseName: "", description: "", fee: "" });

export default function SetupPage() {
  const [branches, setBranches] = React.useState<Branch[]>([]);
  const [programs, setPrograms] = React.useState<Program[]>([]);
  const [branchName, setBranchName] = React.useState("");
  const [address, setAddress] = React.useState("");
  const [programName, setProgramName] = React.useState("");
  const [description, setDescription] = React.useState("");
  const nextCourseId = React.useRef(1);
  const [courses, setCourses] = React.useState<CourseInput[]>([emptyCourse("course-0")]);
  const [busy, setBusy] = React.useState(false);
  const [updatingCourse, setUpdatingCourse] = React.useState("");
  const [branchErrors, setBranchErrors] = React.useState<Record<string, string>>({});
  const [programErrors, setProgramErrors] = React.useState<Record<string, string>>({});
  const [courseFeeErrors, setCourseFeeErrors] = React.useState<Record<string, string>>({});

  const load = React.useCallback(async () => {
    try {
      const [branchList, programList] = await Promise.all([eduLedgerApi.getBranches(), eduLedgerApi.getPrograms()]);
      setBranches(branchList);
      setPrograms(programList);
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not load setup data.");
    }
  }, []);

  React.useEffect(() => {
    void load();
  }, [load]);

  const createBranch = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const validation = branchSchema.safeParse({ name: branchName, address });
    if (!validation.success) {
      setBranchErrors(zodFieldErrors(validation.error));
      return;
    }
    setBranchErrors({});
    setBusy(true);
    try {
      await eduLedgerApi.createBranch({
        name: validation.data.name,
        address: validation.data.address || null,
        isActive: true,
      });
      setBranchName("");
      setAddress("");
      toast.success("Branch created.");
      await load();
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not create branch.");
    } finally {
      setBusy(false);
    }
  };

  const createProgram = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const validation = programSchema.safeParse({ name: programName, description, courses });
    if (!validation.success) {
      setProgramErrors(zodFieldErrors(validation.error));
      return;
    }
    setProgramErrors({});
    setBusy(true);
    try {
      await eduLedgerApi.createProgram({
        name: validation.data.name,
        description: validation.data.description || null,
        isActive: true,
        courses: validation.data.courses.map((course) => ({
          courseName: course.courseName,
          description: course.description || null,
          fee: Number(course.fee),
        })),
      });
      setProgramName("");
      setDescription("");
      setCourses([emptyCourse("course-0")]);
      setProgramErrors({});
      toast.success("Program created.");
      await load();
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not create program.");
    } finally {
      setBusy(false);
    }
  };

  const updateFee = async (courseId: string, value: string) => {
    const validation = courseFeeSchema.safeParse({ fee: value });
    if (!validation.success) {
      setCourseFeeErrors((current) => ({
        ...current,
        [courseId]: validation.error.issues[0]?.message ?? "Invalid fee.",
      }));
      return;
    }
    setCourseFeeErrors((current) => ({ ...current, [courseId]: "" }));
    setUpdatingCourse(courseId);
    try {
      await eduLedgerApi.updateCourseFee(courseId, Number(validation.data.fee));
      toast.success("Course fee updated.");
      await load();
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Could not update course fee.");
    } finally {
      setUpdatingCourse("");
    }
  };

  return (
    <div className="flex flex-col gap-4">
      <div>
        <h1 className="text-2xl font-semibold">Setup</h1>
        <p className="text-muted-foreground text-sm">Manage branches, programs, and current course fees.</p>
      </div>

      <div className="grid gap-4 xl:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle>Create branch</CardTitle>
          </CardHeader>
          <CardContent>
            <form className="grid gap-4" onSubmit={createBranch}>
              <div className="grid gap-2">
                <FormLabel htmlFor="branch-name" required>
                  Branch name
                </FormLabel>
                <Input
                  id="branch-name"
                  value={branchName}
                  onChange={(event) => setBranchName(event.target.value)}
                  aria-invalid={!!branchErrors.name}
                  aria-describedby={branchErrors.name ? "branch-name-error" : undefined}
                />
                <FieldError id="branch-name-error" message={branchErrors.name} />
              </div>
              <div className="grid gap-2">
                <FormLabel htmlFor="branch-address">Address</FormLabel>
                <Input id="branch-address" value={address} onChange={(event) => setAddress(event.target.value)} />
              </div>
              <Button type="submit" disabled={busy}>
                {busy ? "Saving…" : "Create branch"}
              </Button>
            </form>
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle>Create program with courses</CardTitle>
          </CardHeader>
          <CardContent>
            <form className="grid gap-4" onSubmit={createProgram}>
              <div className="grid gap-2">
                <FormLabel htmlFor="program-name" required>
                  Program name
                </FormLabel>
                <Input
                  id="program-name"
                  value={programName}
                  onChange={(event) => setProgramName(event.target.value)}
                  aria-invalid={!!programErrors.name}
                  aria-describedby={programErrors.name ? "program-name-error" : undefined}
                />
                <FieldError id="program-name-error" message={programErrors.name} />
              </div>
              <div className="grid gap-2">
                <FormLabel htmlFor="program-description">Description</FormLabel>
                <Input
                  id="program-description"
                  value={description}
                  onChange={(event) => setDescription(event.target.value)}
                />
              </div>
              {courses.map((course, index) => (
                <fieldset className="grid gap-2 rounded-md border p-3" key={course.id}>
                  <legend className="px-1 text-sm font-medium">Course {index + 1}</legend>
                  <FormLabel htmlFor={`course-${index}-name`} required>
                    Course name
                  </FormLabel>
                  <Input
                    id={`course-${index}-name`}
                    placeholder="Course name"
                    value={course.courseName}
                    onChange={(event) =>
                      setCourses((items) =>
                        items.map((item, i) => (i === index ? { ...item, courseName: event.target.value } : item)),
                      )
                    }
                    aria-invalid={!!programErrors[`courses.${index}.courseName`]}
                    aria-describedby={
                      programErrors[`courses.${index}.courseName`] ? `course-${index}-name-error` : undefined
                    }
                  />
                  <FieldError
                    id={`course-${index}-name-error`}
                    message={programErrors[`courses.${index}.courseName`]}
                  />
                  <Input
                    placeholder="Description (optional)"
                    value={course.description}
                    onChange={(event) =>
                      setCourses((items) =>
                        items.map((item, i) => (i === index ? { ...item, description: event.target.value } : item)),
                      )
                    }
                  />
                  <FormLabel htmlFor={`course-${index}-fee`} required>
                    Fee in BDT
                  </FormLabel>
                  <Input
                    id={`course-${index}-fee`}
                    type="number"
                    min="0"
                    step="1"
                    placeholder="Fee in BDT"
                    value={course.fee}
                    onChange={(event) =>
                      setCourses((items) =>
                        items.map((item, i) => (i === index ? { ...item, fee: event.target.value } : item)),
                      )
                    }
                    aria-invalid={!!programErrors[`courses.${index}.fee`]}
                    aria-describedby={programErrors[`courses.${index}.fee`] ? `course-${index}-fee-error` : undefined}
                  />
                  <FieldError id={`course-${index}-fee-error`} message={programErrors[`courses.${index}.fee`]} />
                  {index === 0 ? <FieldError id="program-courses-error" message={programErrors.courses} /> : null}
                  {courses.length > 1 ? (
                    <Button
                      type="button"
                      variant="outline"
                      onClick={() => setCourses((items) => items.filter((_, i) => i !== index))}
                    >
                      Remove course
                    </Button>
                  ) : null}
                </fieldset>
              ))}
              <div className="flex flex-wrap gap-2">
                <Button
                  type="button"
                  variant="outline"
                  onClick={() => setCourses((items) => [...items, emptyCourse(`course-${nextCourseId.current++}`)])}
                >
                  Add course
                </Button>
                <Button type="submit" disabled={busy}>
                  {busy ? "Saving…" : "Create program"}
                </Button>
              </div>
            </form>
          </CardContent>
        </Card>
      </div>

      <div className="grid gap-4 xl:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle>Branches ({branches.length})</CardTitle>
          </CardHeader>
          <CardContent className="space-y-2">
            {branches.length === 0 ? <p className="text-muted-foreground text-sm">No branches created yet.</p> : null}
            {branches.map((branch) => (
              <div key={branch.id} className="flex justify-between border-b pb-2 text-sm last:border-0">
                <span>{branch.name}</span>
                <span className="text-muted-foreground">{branch.code}</span>
              </div>
            ))}
          </CardContent>
        </Card>
        <Card>
          <CardHeader>
            <CardTitle>Current course fees</CardTitle>
          </CardHeader>
          <CardContent className="space-y-4">
            {programs.length === 0 ? (
              <p className="text-muted-foreground text-sm">Create a program to manage fees.</p>
            ) : null}
            {programs.map((program) => (
              <div key={program.id}>
                <div className="mb-2 flex justify-between text-sm font-medium">
                  <span>{program.name}</span>
                  <span>{formatBdt(program.totalFee)}</span>
                </div>
                <div className="space-y-2">
                  {program.courses.map((course) => (
                    <CourseFeeEditor
                      key={`${program.id}-${course.courseId}`}
                      courseId={course.courseId}
                      name={course.courseName}
                      fee={course.fee}
                      error={courseFeeErrors[course.courseId]}
                      busy={updatingCourse === course.courseId}
                      onSave={updateFee}
                    />
                  ))}
                </div>
              </div>
            ))}
          </CardContent>
        </Card>
      </div>
    </div>
  );
}

function CourseFeeEditor({
  courseId,
  name,
  fee,
  error,
  busy,
  onSave,
}: {
  courseId: string;
  name: string;
  fee: number;
  error?: string;
  busy: boolean;
  onSave: (courseId: string, fee: string) => Promise<void>;
}) {
  const [value, setValue] = React.useState(String(fee));
  React.useEffect(() => setValue(String(fee)), [fee]);
  return (
    <div className="grid grid-cols-[minmax(0,1fr)_auto] items-end gap-2">
      <div className="grid min-w-0 gap-1">
        <FormLabel htmlFor={`${courseId}-fee`} required>
          {name}
        </FormLabel>
        <Input
          id={`${courseId}-fee`}
          type="number"
          min="0"
          step="1"
          value={value}
          aria-invalid={!!error}
          aria-describedby={error ? `${courseId}-fee-error` : undefined}
          onChange={(event) => setValue(event.target.value)}
        />
        <FieldError id={`${courseId}-fee-error`} message={error} />
      </div>
      <Button type="button" size="sm" variant="outline" disabled={busy} onClick={() => void onSave(courseId, value)}>
        {busy ? "Saving…" : "Save"}
      </Button>
    </div>
  );
}
