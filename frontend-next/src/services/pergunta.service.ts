import { api, dados, type Esquemas } from '@/lib/api/client';

export type PerguntaDiscursiva = Esquemas['PerguntaDTO'];
export type PerguntaRequest = Esquemas['PerguntaRequest'];

export const perguntaService = {
  listarPorProva: (provaId: number) =>
    dados(api.GET('/api/Pergunta/Prova/{provaId}', { params: { path: { provaId } } })),

  criar: (body: PerguntaRequest) => dados(api.POST('/api/Pergunta', { body })),

  atualizar: (id: number, body: PerguntaRequest) =>
    dados(api.PUT('/api/Pergunta/{id}', { params: { path: { id } }, body })),

  remover: (id: number) => dados(api.DELETE('/api/Pergunta/{id}', { params: { path: { id } } })),
};
