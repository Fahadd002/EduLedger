import { APP_CONFIG } from "@/config/app-config";

export default function sitemap() {
  const now = new Date();
  return [{ url: APP_CONFIG.url, lastModified: now }];
}
