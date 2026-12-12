import { apiRequest, apiRequestRaw } from "@/lib/api";
import { API_ENDPOINTS } from "@/lib/api/config";
import type {
  Branch,
  BranchId,
  DailyCollectionReport,
  PaymentResult,
  PaymentReversalResult,
  Program,
  ProgramCourse,
  StudentDetails,
  StudentListItem,
} from "@/types/eduledger";

export const eduLedgerApi = {
  getBranches: () => apiRequest<Branch[]>("get", API_ENDPOINTS.branches),
  createBranch: (payload: { name: string; address: string | null; isActive: boolean }) =>
    apiRequest<BranchId>("post", API_ENDPOINTS.branches, payload),
  getPrograms: () => apiRequest<Program[]>("get", API_ENDPOINTS.programs),
  getCourses: () => apiRequest<ProgramCourse[]>("get", API_ENDPOINTS.courses),
  createCourse: (payload: { courseName: string; description: string | null; fee: number }) =>
    apiRequest<ProgramCourse>("post", API_ENDPOINTS.courses, payload),
  createProgram: (payload: {
    name: string;
    description: string | null;
    isActive: boolean;
    courses: { courseName: string; description: string | null; fee: number }[];
  }) => apiRequest<Program>("post", API_ENDPOINTS.programs, payload),
  updateCourseFee: (courseId: string, fee: number) =>
    apiRequest<ProgramCourse>("patch", API_ENDPOINTS.courseById.replace(":courseId", courseId), { fee }),
  getStudents: (params?: { name?: string; mobile?: string }) =>
    apiRequest<StudentListItem[]>("get", API_ENDPOINTS.students, undefined, { params }),
  getStudentsPaged: async (params?: { name?: string; mobile?: string; pageIndex?: number; pageSize?: number }) => {
    const res = await apiRequestRaw<StudentListItem[]>("get", API_ENDPOINTS.students, undefined, { params });
    const meta = (res.meta ?? {}) as { total?: number; totalDisplay?: number; pageIndex?: number; pageSize?: number };
    const items = res.data ?? []; return { items, total: meta.total ?? items.length, pageIndex: meta.pageIndex ?? 1, pageSize: meta.pageSize ?? 10 };
  },
  createAdmission: (payload: {
    fullName: string;
    mobile: string;
    branchId: string;
    programId: string;
    courseIds: string[];
    discountPercent: number;
  }) => apiRequest<StudentDetails>("post", API_ENDPOINTS.students, payload),
  getStudent: (studentId: string) =>
    apiRequest<StudentDetails>("get", API_ENDPOINTS.studentById.replace(":studentId", studentId)),
  createPayment: (
    studentId: string,
    payload: { receivingBranchId: string; amount: number; receivedAt: string | null },
    idempotencyKey: string,
  ) =>
    apiRequest<PaymentResult>("post", API_ENDPOINTS.studentPayments.replace(":studentId", studentId), payload, {
      headers: { "Idempotency-Key": idempotencyKey },
    }),
  reversePayment: (paymentId: string, reason: string, idempotencyKey: string) =>
    apiRequest<PaymentReversalResult>(
      "post",
      API_ENDPOINTS.paymentReversal.replace(":paymentId", paymentId),
      { reason },
      { headers: { "Idempotency-Key": idempotencyKey } },
    ),
  getDailyCollection: (branchId: string, date: string) =>
    apiRequest<DailyCollectionReport>(
      "get",
      API_ENDPOINTS.branchCollections.replace(":branchId", branchId),
      undefined,
      { params: { date } },
    ),
};

export const formatBdt = (amount: number) => "৳" + new Intl.NumberFormat("en-BD", { maximumFractionDigits: 0 }).format(amount);

export const formatDhakaDateTime = (value: string) =>
  new Intl.DateTimeFormat("en-BD", {
    dateStyle: "medium",
    timeStyle: "short",
    timeZone: "Asia/Dhaka",
  }).format(new Date(value));

export const getDhakaDate = () => {
  const parts = new Intl.DateTimeFormat("en-CA", {
    timeZone: "Asia/Dhaka",
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
  }).formatToParts(new Date());
  const fields = Object.fromEntries(parts.map(({ type, value }) => [type, value]));
  return `${fields.year}-${fields.month}-${fields.day}`;
};

export const dhakaDateTimeToIso = (value: string) => {
  const match = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})$/.exec(value);
  if (!match) return null;
  const [, year, month, day, hour, minute] = match;
  return new Date(
    Date.UTC(Number(year), Number(month) - 1, Number(day), Number(hour) - 6, Number(minute)),
  ).toISOString();
};
