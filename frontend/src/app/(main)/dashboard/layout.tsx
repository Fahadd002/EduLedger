import type { ReactNode } from "react";
import { cookies } from "next/headers";
import { cn } from "cn";

import { AppSidebar } from "@/app/(main)/dashboard/_components/sidebar/app-sidebar";
import { Separator } from "@/components/ui/separator";
import { SidebarInset, SidebarProvider, SidebarTrigger } from "@/components/ui/sidebar";
import { getPreference } from "@/server/server-actions";

import { LayoutControls } from "./_components/header/layout-controls";
import { ThemeSwitcher } from "./_components/header/theme-switcher";
import { BranchSelector } from "./_components/header/branch-selector";
import { RoleSelector } from "./_components/header/role-selector";
import { DashboardProviders } from "./_components/dashboard-providers";

export default async function Layout({ children }: Readonly<{ children: ReactNode }>) {
  const cookieStore = await cookies();
  const defaultOpen = cookieStore.get("sidebar_state")?.value !== "false";
  const [variant, collapsible] = await Promise.all([
    getPreference("sidebar_variant"),
    getPreference("sidebar_collapsible"),
  ]);

  return (
    <SidebarProvider defaultOpen={defaultOpen} style={{ "--sidebar-width": "calc(var(--spacing) * 68)" } as React.CSSProperties}>
      <AppSidebar variant={variant} collapsible={collapsible} />
      <SidebarInset className={cn("peer-data-[variant=inset]:border min-w-0 overflow-x-clip")}>
        <DashboardProviders>
          <header className="flex h-12 shrink-0 items-center gap-2 border-b">
            <div className="flex w-full items-center justify-between px-4 lg:px-6">
              <div className="flex items-center gap-1 lg:gap-2">
                <SidebarTrigger className="-ml-1" />
                <Separator orientation="vertical" className="mx-2 data-[orientation=vertical]:h-4 data-[orientation=vertical]:self-center" />
                <span className="text-muted-foreground hidden text-sm md:inline">Student Fee &amp; Due Ledger</span>
              </div>
              <div className="flex items-center gap-2">
                <RoleSelector />
                <BranchSelector />
                <LayoutControls />
                <ThemeSwitcher />
              </div>
            </div>
          </header>
          <div className="min-h-0 min-w-0 flex-1 overflow-x-hidden p-4 md:p-6">{children}</div>
        </DashboardProviders>
      </SidebarInset>
    </SidebarProvider>
  );
}
