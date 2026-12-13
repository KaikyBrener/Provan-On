import { api, dados, type Esquemas } from '@/lib/api/client';

export type Professor = Esquemas['ProfessorDTO'];
export type CadastrarProfessor = Esquemas['CadastrarUsuarioRequest'];
/** Senha vazia ou ausente mantém a atual. */
export type AtualizarProfessor = Esquemas['AtualizarUsuarioRequest'];

export const professorService = {
  listar: () => dados(api.GET('/api/Professor')),

  buscar: (id: number) => dados(api.GET('/api/Professor/{id}', { params: { path: { id } } })),

  criar: (body: CadastrarProfessor) => dados(api.POST('/api/Professor', { body })),

  atualizar: (id: number, body: AtualizarProfessor) =>
    dados(api.PUT('/api/Professor/{id}', { params: { path: { id } }, body })),

  remover: (id: number) => dados(api.DELETE('/api/Professor/{id}', { params: { path: { id } } })),
};
