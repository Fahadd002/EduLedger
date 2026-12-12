"use client";

import * as React from "react";
import Link from "next/link";
import { usePathname } from "next/navigation";

import { ChevronRight } from "lucide-react";

import {
  SidebarGroup,
  SidebarGroupContent,
  SidebarGroupLabel,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
} from "@/components/ui/sidebar";
import type { NavGroup, NavItem } from "@/navigation/sidebar/sidebar-items";

function isActive(path: string, item: NavItem) {
  return path === item.url || (item.url !== "/dashboard" && path.startsWith(item.url));
}

type AppRole = "admin" | "cashier";
const ROLE_ITEMS: Record<AppRole, string[]> = {
  admin: ["overview", "branches", "programs"],
  cashier: ["overview", "admission", "students", "collections"],
};

export function NavMain({ items }: { readonly items: readonly NavGroup[] }) {
  const path = usePathname();
  const [role, setRole] = React.useState<AppRole>("cashier");

  React.useEffect(() => {
    const read = () => setRole(window.sessionStorage.getItem("eduledger.role") === "admin" ? "admin" : "cashier");
    read();
    window.addEventListener("eduledger:role-change", read);
    return () => window.removeEventListener("eduledger:role-change", read);
  }, []);

  const allowed = new Set(ROLE_ITEMS[role]);

  return (
    <>
      {items.map((group) => {
        const visible = group.items.filter((item) => allowed.has(item.id));
        if (visible.length === 0) return null;
        return (
        <SidebarGroup key={group.id}>
          {group.label && <SidebarGroupLabel>{group.label} ({role === "admin" ? "Admin" : "Cashier"})</SidebarGroupLabel>}
          <SidebarGroupContent>
            <SidebarMenu>
              {visible.map((item) => (
                <SidebarMenuItem key={item.id}>
                  <SidebarMenuButton asChild tooltip={item.title} isActive={isActive(path, item)}>
                    <Link prefetch={false} href={item.url}>
                      {item.icon ? <item.icon /> : null}
                      <span>{item.title}</span>
                    </Link>
                  </SidebarMenuButton>
                </SidebarMenuItem>
              ))}
            </SidebarMenu>
          </SidebarGroupContent>
        </SidebarGroup>
      );})}
    </>
  );
}
