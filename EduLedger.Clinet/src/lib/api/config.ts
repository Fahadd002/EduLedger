const configuredApiBaseUrl = process.env.NEXT_PUBLIC_API_BASE_URL;

export const API_BASE_URL = (configuredApiBaseUrl || "http://localhost:8080").replace(/\/$/, "");

export const API_ENDPOINTS = {
  branches: "/api/branches",
  programs: "/api/programs",
  courseById: "/api/courses/:courseId",
  students: "/api/students",
  studentById: "/api/students/:studentId",
  studentPayments: "/api/students/:studentId/payments",
  paymentReversal: "/api/payments/:paymentId/reversal",
  branchCollections: "/api/branches/:branchId/collections",
} as const;
