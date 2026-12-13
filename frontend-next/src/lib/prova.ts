import type { Esquemas } from "@/lib/api/client";

export type StatusDaProva = "agendada" | "em-andamento" | "encerrada";

/** Situação da prova agora, a partir das datas de início e fim (que vêm em UTC). */
export function statusDaProva(prova: Pick<Esquemas["ProvaDTO"], "dataHoraInicio" | "dataHoraFim">, agora = new Date()): StatusDaProva {
  if (agora < new Date(prova.dataHoraInicio)) return "agendada";
  if (agora > new Date(prova.dataHoraFim)) return "encerrada";
  return "em-andamento";
}

export const rotuloDoStatus: Record<StatusDaProva, string> = {
  "agendada": "Agendada",
  "em-andamento": "Em andamento",
  "encerrada": "Encerrada",
};

/** Classes de cor do selo de status, com os tokens do Tailwind. */
export const corDoStatus: Record<StatusDaProva, string> = {
  "agendada": "bg-blue-50 text-blue-700 border-blue-200",
  "em-andamento": "bg-green-50 text-green-700 border-green-200",
  "encerrada": "bg-slate-100 text-slate-600 border-slate-200",
};
