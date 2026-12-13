import createClient, { type Middleware } from "openapi-fetch";
import type { components, paths } from "./schema";

/** Tipos dos DTOs da API, gerados de ApiProvaOnline/openapi.json (npm run api:tipos). */
export type Esquemas = components["schemas"];

// NEXT_PUBLIC_API_URL termina em /api (ex.: http://localhost:5150/api), como
// sempre foi configurado. As rotas do schema já começam com /api, então a base
// do cliente é o endereço sem esse sufixo.
const API_URL = process.env.NEXT_PUBLIC_API_URL || "http://localhost:5150/api";
const BASE_URL = API_URL.replace(/\/+$/, "").replace(/\/api$/, "");

const autenticacao: Middleware = {
  onRequest({ request }) {
    if (typeof window !== "undefined") {
      const token = sessionStorage.getItem("token") || sessionStorage.getItem("alunoToken");
      if (token) request.headers.set("Authorization", `Bearer ${token}`);
    }
    return request;
  },
  onResponse({ response }) {
    if (typeof window === "undefined") return response;

    if (response.status === 401) {
      // Sessão expirada ou inválida: limpa e volta para a entrada certa.
      sessionStorage.removeItem("token");
      sessionStorage.removeItem("user");
      sessionStorage.removeItem("alunoToken");
      window.location.href = window.location.pathname.startsWith("/aluno") ? "/aluno" : "/login";
    } else if (response.status === 403) {
      console.error("Acesso negado (403).");
    } else if (response.status === 429) {
      console.error("Muitas requisições (429). Tente novamente mais tarde.");
    }
    return response;
  },
};

export const api = createClient<paths>({ baseUrl: BASE_URL });
api.use(autenticacao);

/** Erro de uma chamada à API: status HTTP e o corpo devolvido (normalmente { message }). */
export class ErroApi extends Error {
  readonly status: number;
  readonly corpo: unknown;

  constructor(status: number, corpo: unknown) {
    const mensagem =
      corpo && typeof corpo === "object" && "message" in corpo && typeof corpo.message === "string"
        ? corpo.message
        : "";
    super(mensagem || `Erro ${status} na API`);
    this.name = "ErroApi";
    this.status = status;
    this.corpo = corpo;
  }

  /** A mensagem que a API mandou em { message }, se houver. */
  get mensagemDaApi(): string | undefined {
    const c = this.corpo;
    return c && typeof c === "object" && "message" in c && typeof c.message === "string" ? c.message : undefined;
  }
}

/**
 * Devolve os dados de uma chamada do openapi-fetch ou lança ErroApi.
 * Os services usam isto para manter o contrato de "lança em erro" que o
 * React Query e as telas já esperam.
 */
export async function dados<T>(chamada: Promise<{ data?: T; error?: unknown; response: Response }>): Promise<T> {
  const { data, error, response } = await chamada;
  if (!response.ok) throw new ErroApi(response.status, error);
  return data as T;
}
