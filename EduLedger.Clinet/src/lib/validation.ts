import { z } from "zod";

const requiredText = (label: string, maxLength = 200) =>
  z
    .string()
    .trim()
    .min(1, `${label} is required.`)
    .max(maxLength, `${label} must be ${maxLength} characters or fewer.`);

const nonNegativeWholeAmount = (label: string) =>
  z
    .string()
    .trim()
    .regex(/^\d+$/, `${label} must be a whole number.`)
    .refine((value) => Number.isSafeInteger(Number(value)), `${label} is too large.`);

export const branchSchema = z.object({
  name: requiredText("Branch name"),
  address: z.string().trim().max(500, "Address must be 500 characters or fewer."),
});

export const programSchema = z.object({
  name: requiredText("Program name"),
  description: z.string().trim().max(1000, "Description must be 1000 characters or fewer."),
  courses: z
    .array(
      z.object({
        courseName: requiredText("Course name"),
        description: z.string().trim().max(1000, "Description must be 1000 characters or fewer."),
        fee: nonNegativeWholeAmount("Course fee"),
      }),
    )
    .min(1, "Add at least one course."),
});

export const courseFeeSchema = z.object({
  fee: nonNegativeWholeAmount("Course fee"),
});

export const admissionSchema = z.object({
  fullName: requiredText("Student name"),
  mobile: requiredText("Mobile number", 30),
  branchId: z.string().min(1, "Branch is required."),
  programId: z.string().min(1, "Program is required."),
  courseIds: z.array(z.string()).min(1, "Select at least one course."),
  discount: z
    .string()
    .trim()
    .regex(/^(?:\d{1,2})(?:\.\d{1,2})?$|^100(?:\.0{1,2})?$/, "Discount must be between 0 and 100.")
    .refine((value) => Number(value) <= 100, "Discount must be between 0 and 100."),
});

export const paymentSchema = z.object({
  receivingBranchId: z.string().min(1, "Receiving branch is required."),
  amount: z
    .string()
    .trim()
    .regex(/^[1-9]\d*$/, "Enter a positive whole-number amount.")
    .refine((value) => Number.isSafeInteger(Number(value)), "Amount is too large."),
  receivedAt: z
    .string()
    .refine((value) => !value || /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/.test(value), "Enter a valid received time.")
    .refine((value) => {
      if (!value) return true;
      const [date, time] = value.split("T");
      const [year, month, day] = date.split("-").map(Number);
      const [hour, minute] = time.split(":").map(Number);
      const parsed = new Date(Date.UTC(year, month - 1, day, hour, minute));
      return (
        parsed.getUTCFullYear() === year &&
        parsed.getUTCMonth() === month - 1 &&
        parsed.getUTCDate() === day &&
        hour <= 23 &&
        minute <= 59
      );
    }, "Enter a valid received time."),
});

export const reversalSchema = z.object({
  reason: requiredText("Reversal reason", 1000),
});

export const studentSearchSchema = z.object({
  name: z.string().trim().max(200, "Name must be 200 characters or fewer."),
  mobile: z.string().trim().max(30, "Mobile must be 30 characters or fewer."),
});

export const collectionFilterSchema = z.object({
  branchId: z.string().min(1, "Branch is required."),
  date: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, "Select a valid date."),
});

export function zodFieldErrors(error: z.ZodError): Record<string, string> {
  return Object.fromEntries(error.issues.map((issue) => [issue.path.join("."), issue.message]));
}
