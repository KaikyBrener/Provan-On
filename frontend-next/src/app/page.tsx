import Link from "next/link";
import { ArrowRight, GraduationCap, Presentation } from "lucide-react";

// Página inicial: leva o professor/admin ao login e o aluno à entrada da prova.
export default function Home() {
  return (
    <div className="min-h-screen flex flex-col items-center justify-center px-4 py-16 bg-gradient-to-br from-[#1E2A4A] via-[#162040] to-[#0F1830] relative overflow-hidden">
      <div className="absolute w-[500px] h-[500px] bg-blue-500/15 rounded-full blur-[100px] -top-20 -right-20" />
      <div className="absolute w-[400px] h-[400px] bg-blue-600/10 rounded-full blur-[80px] -bottom-20 -left-20" />

      <div className="relative z-10 w-full max-w-3xl text-center">
        <div className="w-16 h-16 bg-gradient-to-br from-blue-400 to-blue-600 rounded-2xl flex items-center justify-center text-white shadow-[0_8px_32px_rgba(59,130,246,0.4)] mx-auto mb-6">
          <GraduationCap size={32} />
        </div>
        <h1 className="text-4xl sm:text-5xl font-extrabold text-white tracking-tight mb-3">
          Prova<span className="text-blue-400">On</span>
        </h1>
        <p className="text-white/60 mb-12">Plataforma de Provas Online</p>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 text-left">
          <Link
            href="/aluno"
            className="group flex flex-col gap-4 p-6 rounded-2xl bg-white/5 border border-white/10 hover:bg-white/10 hover:border-blue-400/50 transition-colors focus:outline-none focus-visible:ring-2 focus-visible:ring-blue-400"
          >
            <div className="w-11 h-11 rounded-xl bg-blue-500/20 text-blue-300 flex items-center justify-center">
              <GraduationCap size={22} />
            </div>
            <div>
              <h2 className="text-lg font-semibold text-white">Sou aluno</h2>
              <p className="text-sm text-white/60 mt-1">
                Entre com seu nome, data de nascimento e o código da prova.
              </p>
            </div>
            <span className="mt-auto flex items-center gap-1.5 text-sm font-medium text-blue-300">
              Fazer prova
              <ArrowRight size={16} className="transition-transform group-hover:translate-x-0.5" />
            </span>
          </Link>

          <Link
            href="/login"
            className="group flex flex-col gap-4 p-6 rounded-2xl bg-white/5 border border-white/10 hover:bg-white/10 hover:border-blue-400/50 transition-colors focus:outline-none focus-visible:ring-2 focus-visible:ring-blue-400"
          >
            <div className="w-11 h-11 rounded-xl bg-emerald-500/20 text-emerald-300 flex items-center justify-center">
              <Presentation size={22} />
            </div>
            <div>
              <h2 className="text-lg font-semibold text-white">Sou professor ou administrador</h2>
              <p className="text-sm text-white/60 mt-1">
                Crie provas, compartilhe o código de acesso e acompanhe as notas.
              </p>
            </div>
            <span className="mt-auto flex items-center gap-1.5 text-sm font-medium text-emerald-300">
              Entrar
              <ArrowRight size={16} className="transition-transform group-hover:translate-x-0.5" />
            </span>
          </Link>
        </div>
      </div>
    </div>
  );
}

// Teste do hook pre-push do QA (branch de teste, será apagada).
