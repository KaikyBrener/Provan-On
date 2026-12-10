import { isAxiosError } from "axios";

/**
 * Mensagem para mostrar ao usuário: a "message" devolvida pela API, se houver;
 * senão a mensagem de um Error lançado pelo próprio frontend; senão o texto padrão.
 */
export function mensagemDeErro(error: unknown, padrao: string): string {
  if (isAxiosError<{ message?: string }>(error)) {
    return error.response?.data?.message || padrao;
  }
  if (error instanceof Error && error.message) {
    return error.message;
  }
  return padrao;
}
