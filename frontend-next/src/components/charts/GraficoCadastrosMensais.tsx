"use client";

import { AreaChart, Area, XAxis, YAxis, CartesianGrid, Tooltip, ResponsiveContainer, Legend } from "recharts";

export interface CadastrosDoMes {
  name: string;
  provas: number;
  alunos: number;
}

// Fica num arquivo próprio para o painel carregar o Recharts (~108 KB gzip)
// sob demanda, com next/dynamic, em vez de no carregamento inicial da página.
export default function GraficoCadastrosMensais({ dados }: { dados: CadastrosDoMes[] }) {
  return (
    <ResponsiveContainer width="100%" height="100%">
      <AreaChart data={dados} margin={{ top: 10, right: 30, left: 0, bottom: 0 }}>
        <defs>
          <linearGradient id="colorProvas" x1="0" y1="0" x2="0" y2="1">
            <stop offset="5%" stopColor="#3b82f6" stopOpacity={0.8}/>
            <stop offset="95%" stopColor="#3b82f6" stopOpacity={0}/>
          </linearGradient>
          <linearGradient id="colorAlunos" x1="0" y1="0" x2="0" y2="1">
            <stop offset="5%" stopColor="#10b981" stopOpacity={0.8}/>
            <stop offset="95%" stopColor="#10b981" stopOpacity={0}/>
          </linearGradient>
        </defs>
        <XAxis dataKey="name" stroke="#94a3b8" fontSize={12} tickLine={false} axisLine={false} />
        <YAxis stroke="#94a3b8" fontSize={12} tickLine={false} axisLine={false} />
        <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#e2e8f0" />
        <Tooltip
          contentStyle={{ borderRadius: '8px', border: '1px solid #e2e8f0', boxShadow: '0 4px 6px -1px rgb(0 0 0 / 0.1)' }}
        />
        <Legend />
        <Area type="monotone" dataKey="provas" name="Provas Criadas" stroke="#3b82f6" fillOpacity={1} fill="url(#colorProvas)" />
        <Area type="monotone" dataKey="alunos" name="Alunos Cadastrados" stroke="#10b981" fillOpacity={1} fill="url(#colorAlunos)" />
      </AreaChart>
    </ResponsiveContainer>
  );
}
