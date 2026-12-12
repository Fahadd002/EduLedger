"use client";

import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Label,
  Legend,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";

import { formatBdt } from "@/services/eduledger";

type CollectionActivityPoint = {
  label: string;
  collection: number;
  reversal: number;
};

type ProgramCollectionPoint = {
  name: string;
  paid: number;
  due: number;
};

type StudentCourseFeePoint = {
  courseId: string;
  courseName: string;
  payableAmount: number;
};

const courseColors = ["var(--chart-1)", "var(--chart-2)", "var(--chart-3)", "var(--chart-4)", "var(--chart-5)"];

export function CollectionActivityChart({ data }: { data: CollectionActivityPoint[] }) {
  return (
    <div className="h-56 w-full">
      <ResponsiveContainer width="100%" height="100%">
        <BarChart data={data} margin={{ top: 4, right: 4, left: 0, bottom: 0 }}>
          <CartesianGrid vertical={false} stroke="var(--border)" strokeDasharray="3 3" />
          <XAxis dataKey="label" axisLine={false} tickLine={false} tick={{ fontSize: 10 }} />
          <YAxis
            axisLine={false}
            tickLine={false}
            tick={{ fontSize: 10 }}
            tickFormatter={(value: number) => value.toLocaleString("en-BD")}
            width={52}
          />
          <Tooltip
            cursor={{ fill: "var(--muted)", opacity: 0.35 }}
            formatter={(value) => formatBdt(Number(value ?? 0))}
            contentStyle={{
              backgroundColor: "var(--background)",
              borderColor: "var(--border)",
              borderRadius: "var(--radius)",
              fontSize: 12,
            }}
          />
          <Legend verticalAlign="top" align="right" height={30} wrapperStyle={{ fontSize: 11 }} />
          <Bar dataKey="collection" name="Payments" fill="var(--chart-1)" radius={[3, 3, 0, 0]} maxBarSize={24} />
          <Bar dataKey="reversal" name="Reversals" fill="var(--chart-2)" radius={[3, 3, 0, 0]} maxBarSize={24} />
        </BarChart>
      </ResponsiveContainer>
    </div>
  );
}

export function StudentCourseFeeChart({ courses }: { courses: StudentCourseFeePoint[] }) {
  const totalPayable = courses.reduce((total, course) => total + course.payableAmount, 0);
  const data = courses.map((course, index) => ({
    ...course,
    fill: courseColors[index % courseColors.length],
  }));

  return (
    <div className="grid items-center gap-3 sm:grid-cols-[160px_minmax(0,1fr)]">
      <div className="mx-auto h-40 w-full max-w-40">
        <ResponsiveContainer width="100%" height="100%">
          <PieChart>
            <Tooltip
              formatter={(value) => formatBdt(Number(value ?? 0))}
              contentStyle={{
                backgroundColor: "var(--background)",
                borderColor: "var(--border)",
                borderRadius: "var(--radius)",
                fontSize: 12,
              }}
            />
            <Pie
              data={data}
              dataKey="payableAmount"
              nameKey="courseName"
              innerRadius={44}
              outerRadius={66}
              paddingAngle={2}
              strokeWidth={3}
            >
              {data.map((course) => (
                <Cell key={course.courseId} fill={course.fill} />
              ))}
              <Label
                content={({ viewBox }) => {
                  if (!(viewBox && "cx" in viewBox && "cy" in viewBox)) return null;
                  return (
                    <text dominantBaseline="middle" textAnchor="middle" x={viewBox.cx} y={viewBox.cy}>
                      <tspan className="fill-muted-foreground text-[10px]" x={viewBox.cx} y={(viewBox.cy ?? 0) - 7}>
                        Payable
                      </tspan>
                      <tspan
                        className="fill-foreground text-xs font-medium tabular-nums"
                        x={viewBox.cx}
                        y={(viewBox.cy ?? 0) + 10}
                      >
                        {formatBdt(totalPayable)}
                      </tspan>
                    </text>
                  );
                }}
              />
            </Pie>
          </PieChart>
        </ResponsiveContainer>
      </div>
      <div className="grid gap-2 sm:grid-cols-2">
        {data.map((course) => (
          <div className="min-w-0" key={course.courseId}>
            <div className="flex items-center gap-1.5">
              <span
                aria-hidden="true"
                className="size-2 shrink-0 rounded-full"
                style={{ backgroundColor: course.fill }}
              />
              <p className="truncate text-xs text-muted-foreground">{course.courseName}</p>
            </div>
            <p className="pl-3.5 text-sm font-medium tabular-nums">{formatBdt(course.payableAmount)}</p>
          </div>
        ))}
      </div>
    </div>
  );
}

export function ProgramCollectionChart({ data }: { data: ProgramCollectionPoint[] }) {
  const hasBalances = data.some((program) => program.paid > 0 || program.due > 0);

  if (!hasBalances) {
    return (
      <p className="text-muted-foreground py-8 text-center text-sm">No collection or outstanding balances to chart.</p>
    );
  }

  return (
    <div className="h-64 w-full">
      <ResponsiveContainer width="100%" height="100%">
        <BarChart
          data={data}
          layout="vertical"
          margin={{ top: 4, right: 12, left: 4, bottom: 0 }}
          barGap={5}
          barCategoryGap="18%"
        >
          <CartesianGrid horizontal={false} stroke="var(--border)" strokeDasharray="3 3" />
          <XAxis
            type="number"
            axisLine={false}
            tickLine={false}
            tick={{ fontSize: 10 }}
            tickFormatter={(value: number) =>
              `৳${new Intl.NumberFormat("en-BD", { notation: "compact", maximumFractionDigits: 1 }).format(value)}`
            }
          />
          <YAxis
            type="category"
            dataKey="name"
            axisLine={false}
            tickLine={false}
            tick={{ fontSize: 10 }}
            width={145}
            interval={0}
          />
          <Tooltip
            cursor={{ fill: "var(--muted)", opacity: 0.35 }}
            formatter={(value) => formatBdt(Number(value ?? 0))}
            contentStyle={{
              backgroundColor: "var(--background)",
              borderColor: "var(--border)",
              borderRadius: "var(--radius)",
              fontSize: 12,
            }}
          />
          <Legend verticalAlign="top" align="right" height={30} wrapperStyle={{ fontSize: 11 }} />
          <Bar dataKey="paid" name="Collected" fill="var(--primary)" radius={[0, 3, 3, 0]} maxBarSize={18} />
          <Bar dataKey="due" name="Due" fill="var(--chart-3)" radius={[0, 3, 3, 0]} maxBarSize={18} />
        </BarChart>
      </ResponsiveContainer>
    </div>
  );
}
