import { api, dados, type Esquemas } from '@/lib/api/client';

/** Pergunta objetiva como o aluno vê na prova: sem a alternativa correta. */
export type PerguntaObjetivaDaProva = Esquemas['ListarPerguntarProvaDTO'];
/** Pergunta objetiva completa (admin e professor), com a alternativa correta. */
export type PerguntaObjetiva = Esquemas['PerguntaObjetivaDTO'];
export type PerguntaObjetivaRequest = Esquemas['PerguntaObjetivaRequest'];

export const perguntaObjetivaService = {
  listarPorProva: (provaId: number) =>
    dados(api.GET('/api/PerguntaObjetiva/Prova/{provaId}', { params: { path: { provaId } } })),

  criar: (body: PerguntaObjetivaRequest) => dados(api.POST('/api/PerguntaObjetiva', { body })),

  remover: (id: number) => dados(api.DELETE('/api/PerguntaObjetiva/{id}', { params: { path: { id } } })),
};
