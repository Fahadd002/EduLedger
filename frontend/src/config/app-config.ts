import type { Metadata } from "next";

export const APP_CONFIG = {
  name: "EduLedger",
  url: "http://localhost:3000",
  meta: {
    title: "EduLedger Admin",
    description: "Admin dashboard for EduLedger student admissions, payments, and collections.",
  } satisfies Metadata & { title: string; description: string },
};
