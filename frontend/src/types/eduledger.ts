export interface ApiSuccessResponse<T> {
  message: string | null;
  isSuccess: true;
  responseCode: number;
  meta: unknown | null;
  data: T;
}

export interface ApiErrorResponse {
  message: string;
  isSuccess: false;
  responseCode: number;
  meta: unknown | null;
  data: null;
}

export type ApiResponse<T> = ApiSuccessResponse<T> | ApiErrorResponse;

export type Branch = {
  id: string;
  branchNumber: number;
  code: string;
  name: string;
  address?: string | null;
  isActive: boolean;
};
export type ProgramCourse = {
  courseId: string;
  courseName: string;
  description?: string | null;
  fee: number;
  isActive: boolean;
};
export type Program = {
  id: string;
  name: string;
  description?: string | null;
  startDate?: string | null;
  endDate?: string | null;
  isActive: boolean;
  totalFee: number;
  courses: ProgramCourse[];
};
export type StudentListItem = {
  studentId: string;
  enrollmentId: string;
  studentName: string;
  mobile: string;
  programName: string;
  totalPayable: number;
  totalPaid: number;
  currentDue: number;
};
export type StudentDetails = {
  studentId: string;
  fullName: string;
  mobile: string;
  enrollmentId: string;
  enrollmentBranchId: string;
  enrollmentBranchName: string;
  programId: string;
  programName: string;
  discountPercent: number;
  totalFee: number;
  totalDiscount: number;
  totalPayable: number;
  totalPayment: number;
  currentDue: number;
  enrolledAt: string;
  courses: { courseId: string; courseName: string; unitFee: number; discountAmount: number; payableAmount: number }[];
  paymentHistory: {
    paymentId: string;
    receiptNumber: string;
    amount: number;
    receivedAt: string;
    receivingBranchId: string;
    receivingBranchName: string;
    isReversed: boolean;
    reversalReason?: string | null;
    reversedAt?: string | null;
  }[];
  reversalHistory: {
    reversalId: string;
    paymentId: string;
    receiptNumber: string;
    amount: number;
    reason: string;
    reversedAt: string;
    receivingBranchId: string;
    receivingBranchName: string;
  }[];
};
export type DailyCollectionReport = {
  branchId: string;
  branchName: string;
  date: string;
  totalCollection: number;
  totalReversal: number;
  netCollection: number;
  payments: {
    paymentId: string;
    receiptNumber: string;
    studentId: string;
    studentName: string;
    amount: number;
    receivedAt: string;
    isReversed: boolean;
  }[];
  reversals: {
    reversalId: string;
    paymentId: string;
    receiptNumber: string;
    studentId: string;
    studentName: string;
    amount: number;
    reversedAt: string;
    reason: string;
  }[];
};

export type PaymentResult = {
  paymentId: string;
  enrollmentId: string;
  receivingBranchId: string;
  receiptNumber: string;
  amount: number;
  receivedAt: string;
  totalPayable: number;
  totalPaid: number;
  currentDue: number;
};

export type PaymentReversalResult = {
  reversalId: string;
  paymentId: string;
  receiptNumber: string;
  amount: number;
  reason: string;
  reversedAt: string;
  enrollmentId: string;
  totalPayable: number;
  totalPaid: number;
  currentDue: number;
};

export type BranchId = string;
