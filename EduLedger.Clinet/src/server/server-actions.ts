"use server";

import { cookies } from "next/headers";

import { parsePreference, type PreferenceKey, type PreferenceValueMap } from "@/lib/preferences/preferences-config";

export async function setValueToCookie(key: string, value: string): Promise<void> {
  const cookieStore = await cookies();
  cookieStore.set(key, value, {
    path: "/",
    sameSite: "lax",
  });
}

export async function getPreference<K extends PreferenceKey>(key: K): Promise<PreferenceValueMap[K]> {
  const cookieStore = await cookies();
  return parsePreference(key, cookieStore.get(key)?.value);
}
