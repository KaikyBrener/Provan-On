"use client";

import { useEffect } from "react";
import { useHidratado } from "@/lib/hooks";
import { authService } from "@/services/auth.service";
import DashboardLayout from "@/components/layout/DashboardLayout";
import { useRouter } from "next/navigation";

export default function ProfessorLayout({ children }: { children: React.ReactNode }) {
  const router = useRouter();
  // Só renderiza no navegador: a sessão fica no sessionStorage.
  const mounted = useHidratado();

  useEffect(() => {
    if (!authService.isAuthenticated()) {
      router.push("/login");
    } else {
      const user = authService.getUser();
      if (user?.role !== "professor") {
        router.push("/login");
      }
    }
  }, [router]);

  if (!mounted) return null;

  return <DashboardLayout>{children}</DashboardLayout>;
}
