"use client";

import * as React from "react";

import { toast } from "sonner";

import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { eduLedgerApi, formatBdt } from "@/services/eduledger";
import type { Program } from "@/types/eduledger";

export default function ProgramsPage() {
  const [programs, setPrograms] = React.useState<Program[]>([]);
  const [error, setError] = React.useState("");

  React.useEffect(() => {
    eduLedgerApi
      .getPrograms()
      .then(setPrograms)
      .catch((reason: unknown) => {
        const message = reason instanceof Error ? reason.message : "Could not load programs.";
        setError(message);
        toast.error(message);
      });
  }, []);

  return (
    <div className="flex flex-col gap-4">
      <div>
        <h1 className="text-2xl font-semibold">Programs</h1>
        <p className="text-sm text-muted-foreground">Current course fees and program totals.</p>
      </div>
      {error ? (
        <Card>
          <CardContent className="pt-6 text-sm text-destructive">{error}</CardContent>
        </Card>
      ) : null}
      <div className="grid gap-4 xl:grid-cols-2">
        {programs.map((program) => (
          <Card key={program.id}>
            <CardHeader>
              <CardTitle>{program.name}</CardTitle>
            </CardHeader>
            <CardContent className="space-y-3">
              {program.description ? <p className="text-sm text-muted-foreground">{program.description}</p> : null}
              {program.courses.map((course) => (
                <div key={course.courseId} className="flex justify-between border-b pb-2 text-sm last:border-0">
                  <span>{course.courseName}</span>
                  <strong>{formatBdt(course.fee)}</strong>
                </div>
              ))}
              <div className="flex justify-between border-t pt-3 text-sm">
                <span>Total current fee</span>
                <strong>{formatBdt(program.totalFee)}</strong>
              </div>
            </CardContent>
          </Card>
        ))}
      </div>
      {!error && programs.length === 0 ? <p className="text-sm text-muted-foreground">No programs found.</p> : null}
    </div>
  );
}
