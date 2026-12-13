import { api, dados, ErroApi, type Esquemas } from '@/lib/api/client';

export type Prova = Esquemas['ProvaDTO'];
export type ProvaRequest = Esquemas['ProvaRequest'];
export type EntrarProvaRequest = Esquemas['EntrarProvaRequest'];
export type EntrarProvaResponse = Esquemas['EntrarProvaResponse'];

export const provaService = {
  listar: () => dados(api.GET('/api/Prova')),

  buscar: (id: number) => dados(api.GET('/api/Prova/{id}', { params: { path: { id } } })),

  criar: (body: ProvaRequest) => dados(api.POST('/api/Prova', { body })),

  atualizar: (id: number, body: ProvaRequest) =>
    dados(api.PUT('/api/Prova/{id}', { params: { path: { id } }, body })),

  remover: (id: number) => dados(api.DELETE('/api/Prova/{id}', { params: { path: { id } } })),

  listarPorProfessor: (professorId: number) =>
    dados(api.GET('/api/Prova/Professor/{professorId}', { params: { path: { professorId } } })),

  async verificarCodigo(codigo: string): Promise<Prova | null> {
    try {
      return await dados(api.GET('/api/Prova/Codigo/{codigo}', { params: { path: { codigo } } }));
    } catch (e) {
      if (e instanceof ErroApi && e.status === 404) return null;
      throw e;
    }
  },

  entrar: (body: EntrarProvaRequest) => dados(api.POST('/api/Prova/Entrar', { body })),
};
