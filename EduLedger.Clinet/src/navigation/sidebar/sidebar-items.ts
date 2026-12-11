export type NavItem = { id: string; title: string; url: string; icon?: React.ComponentType<{ className?: string }> };
export type NavGroup = { id: number; label?: string; items: NavItem[] };

import {
  Building2,
  GraduationCap,
  LayoutDashboard,
  ReceiptText,
  UserRoundPlus,
  Users,
} from "lucide-react";

export const sidebarItems: NavGroup[] = [
  {
    id: 1,
    label: "EduLedger",
    items: [
      { id: "overview", title: "Overview", url: "/dashboard/overview", icon: LayoutDashboard },
      { id: "setup", title: "Setup", url: "/dashboard/setup", icon: Building2 },
      { id: "admission", title: "Admission", url: "/dashboard/admission", icon: UserRoundPlus },
      { id: "students", title: "Students", url: "/dashboard/students", icon: Users },
      { id: "programs", title: "Programs", url: "/dashboard/programs", icon: GraduationCap },
      { id: "collections", title: "Daily Collection", url: "/dashboard/collections", icon: ReceiptText },
    ],
  },
];
