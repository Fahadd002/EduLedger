import http from "k6/http";
import { check, sleep } from "k6";

export const options = {
  vus: 20,
  duration: "20s",
};

const BASE_URL = __ENV.BASE_URL || "http://localhost:8080";
const STUDENT_ID = __ENV.STUDENT_ID;
const BRANCH_ID = __ENV.BRANCH_ID;

export default function () {
  if (!STUDENT_ID || !BRANCH_ID) {
    throw new Error("Set STUDENT_ID and BRANCH_ID environment variables.");
  }

  const payload = JSON.stringify({
    receivingBranchId: BRANCH_ID,
    amount: 1,
    receivedAt: null,
  });

  const params = {
    headers: {
      "Content-Type": "application/json",
      "Idempotency-Key": crypto.randomUUID(),
    },
  };

  const res = http.post(`${BASE_URL}/students/${STUDENT_ID}/payments`, payload, params);
  check(res, {
    "status is 201 or 422": (r) => r.status === 201 || r.status === 422,
  });

  sleep(0.1);
}
