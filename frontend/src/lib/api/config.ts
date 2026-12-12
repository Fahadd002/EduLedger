const configuredApiBaseUrl = process.env.NEXT_PUBLIC_API_BASE_URL;

export const API_BASE_URL = (configuredApiBaseUrl || "http://localhost:8080").replace(/\/$/, "");

export const API_ENDPOINTS = {
  branches: "/branches",
  programs: "/programs",
  courses: "/courses",
  courseById: "/courses/:courseId",
  students: "/students",
  studentById: "/students/:studentId",
  studentPayments: "/students/:studentId/payments",
  paymentReversal: "/payments/:paymentId/reversal",
  branchCollections: "/branches/:branchId/collections",
  branchDueReport: "/branches/:branchId/due-report",
} as const;
