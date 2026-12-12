import axios, { AxiosError, type AxiosRequestConfig } from "axios";
import Swal from "sweetalert2";

import { API_BASE_URL } from "@/lib/api/config";
import type { ApiErrorResponse, ApiResponse, ApiSuccessResponse } from "@/types/eduledger";

let connectionAlertVisible = false;
function showConnectionError(message: string) {
  if (typeof window === "undefined" || connectionAlertVisible) return;
  connectionAlertVisible = true;
  void Swal.fire({
    icon: "error",
    title: "Connection error",
    text: message,
    confirmButtonText: "OK",
  }).finally(() => {
    connectionAlertVisible = false;
  });
}

export class ApiRequestError extends Error {
  constructor(
    message: string,
    readonly responseCode: number,
    readonly meta: unknown | null = null,
  ) {
    super(message);
    this.name = "ApiRequestError";
  }
}

export const apiClient = axios.create({
  baseURL: API_BASE_URL,
  timeout: 30000,
  withCredentials: false,
  headers: { Accept: "application/json" },
});

export async function apiRequest<T>(
  method: "get" | "post" | "patch",
  path: string,
  body?: unknown,
  config?: AxiosRequestConfig,
): Promise<T> {
  try {
    const response = await apiClient.request<ApiResponse<T>>({
      ...config,
      method,
      url: path,
      data: body,
    });
    if (!response.data.isSuccess) {
      throw new ApiRequestError(response.data.message, response.data.responseCode, response.data.meta);
    }
    return response.data.data;
  } catch (error) {
    if (error instanceof ApiRequestError) throw error;
    if (error instanceof AxiosError) {
      const payload = error.response?.data as Partial<ApiErrorResponse> | undefined;
      if (payload?.isSuccess === false && typeof payload.message === "string") {
        throw new ApiRequestError(
          payload.message,
          typeof payload.responseCode === "number" ? payload.responseCode : (error.response?.status ?? 0),
          payload.meta ?? null,
        );
      }
      if (!error.response) {
        const message = "Unable to connect to the server. Please make sure the backend is running.";
        showConnectionError(message);
        throw new ApiRequestError(message, 0);
      }
      const status = error.response.status;
      const message =
        status >= 500
          ? "Something went wrong on the server. Please try again."
          : "The request could not be completed. Please try again.";
      throw new ApiRequestError(message, status);
    }
    throw error;
  }
}

export async function apiRequestRaw<T>(
  method: "get" | "post" | "patch",
  path: string,
  body?: unknown,
  config?: AxiosRequestConfig,
): Promise<ApiSuccessResponse<T>> {
  try {
    const response = await apiClient.request<ApiResponse<T>>({
      ...config,
      method,
      url: path,
      data: body,
    });
    if (!response.data.isSuccess) {
      throw new ApiRequestError(response.data.message, response.data.responseCode, response.data.meta);
    }
    return response.data as ApiSuccessResponse<T>;
  } catch (error) {
    if (error instanceof ApiRequestError) throw error;
    if (error instanceof AxiosError) {
      const payload = error.response?.data as Partial<ApiErrorResponse> | undefined;
      if (payload?.isSuccess === false && typeof payload.message === "string") {
        throw new ApiRequestError(
          payload.message,
          typeof payload.responseCode === "number" ? payload.responseCode : (error.response?.status ?? 0),
          payload.meta ?? null,
        );
      }
      if (!error.response) {
        const message = "Unable to connect to the server. Please make sure the backend is running.";
        showConnectionError(message);
        throw new ApiRequestError(message, 0);
      }
      const status = error.response.status;
      const message =
        status >= 500
          ? "Something went wrong on the server. Please try again."
          : "The request could not be completed. Please try again.";
      throw new ApiRequestError(message, status);
    }
    throw error;
  }
}

export async function apiGet<T>(path: string): Promise<T> {
  return apiRequest<T>("get", path);
}
