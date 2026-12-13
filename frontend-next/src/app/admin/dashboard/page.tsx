"use client";

import { useQuery } from "@tanstack/react-query";
import { professorService } from "@/services/professor.service";
import { alunoService } from "@/services/aluno.service";
import { provaService } from "@/services/prova.service";
import { DashboardCard } from "@/components/ui/DashboardCard";
import { Users, UsersRound, FileText } from "lucide-react";
import dynamic from "next/dynamic";

// Recharts só carrega quando o gráfico aparece, fora do JS inicial da página.
const GraficoCadastrosMensais = dynamic(() => import("@/components/charts/GraficoCadastrosMensais"), {
  ssr: false,
  loading: () => <div className="h-full w-full animate-pulse rounded-lg bg-slate-100" />,
});

export default function AdminDashboardPage() {
  const { data: professores, isLoading: loadingProfessores } = useQuery({
    queryKey: ["professores"],
    queryFn: professorService.listar,
  });

  const { data: alunos, isLoading: loadingAlunos } = useQuery({
    queryKey: ["alunos"],
    queryFn: alunoService.listar,
  });

  const { data: provas, isLoading: loadingProvas } = useQuery({
    queryKey: ["provas"],
    queryFn: provaService.listar,
  });

  const isLoading = loadingProfessores || loadingAlunos || loadingProvas;

  // Cadastros por mês, contados a partir das listas carregadas acima
  const chartData = [
    { name: 'Jan', provas: 0, alunos: 0 },
    { name: 'Fev', provas: 0, alunos: 0 },
    { name: 'Mar', provas: 0, alunos: 0 },
    { name: 'Abr', provas: 0, alunos: 0 },
    { name: 'Mai', provas: 0, alunos: 0 },
    { name: 'Jun', provas: 0, alunos: 0 },
    { name: 'Jul', provas: 0, alunos: 0 },
    { name: 'Ago', provas: 0, alunos: 0 },
    { name: 'Set', provas: 0, alunos: 0 },
    { name: 'Out', provas: 0, alunos: 0 },
    { name: 'Nov', provas: 0, alunos: 0 },
    { name: 'Dez', provas: 0, alunos: 0 },
  ];

  if (provas && alunos) {
    provas.forEach(p => {
      const d = new Date(p.dataHoraInicio || "");
      if (!isNaN(d.getTime())) chartData[d.getMonth()].provas++;
    });
    alunos.forEach(a => {
      const d = new Date(a.dataHoraRegistro || "");
      if (!isNaN(d.getTime())) chartData[d.getMonth()].alunos++;
    });
  }

  if (isLoading) {
    return (
      <div className="flex justify-center items-center h-64">
        <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-primary"></div>
      </div>
    );
  }

  return (
    <div className="max-w-6xl mx-auto space-y-6">
      <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
        <DashboardCard
          label="Total de Alunos"
          value={alunos?.length || 0}
          icon={<UsersRound size={28} />}
          variant="primary"
        />
        <DashboardCard
          label="Total de Professores"
          value={professores?.length || 0}
          icon={<Users size={28} />}
          variant="success"
        />
        <DashboardCard
          label="Total de Provas"
          value={provas?.length || 0}
          icon={<FileText size={28} />}
          variant="info"
        />
      </div>

      <div className="bg-surface border border-border rounded-xl p-6 shadow-sm">
        <h3 className="text-lg font-semibold text-text-main mb-6">Cadastros por Mês</h3>
        <div className="h-[300px] w-full">
          <GraficoCadastrosMensais dados={chartData} />
        </div>
      </div>
    </div>
  );
}
