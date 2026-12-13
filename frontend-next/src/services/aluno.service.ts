import { api, dados, type Esquemas } from '@/lib/api/client';

export type Aluno = Esquemas['AlunoDTO'];
export type AlunoRequest = Esquemas['AlunoRequest'];

export const alunoService = {
  listar: () => dados(api.GET('/api/Aluno')),

  buscar: (id: number) => dados(api.GET('/api/Aluno/{id}', { params: { path: { id } } })),

  criar: (body: AlunoRequest) => dados(api.POST('/api/Aluno', { body })),

  atualizar: (id: number, body: AlunoRequest) =>
    dados(api.PUT('/api/Aluno/{id}', { params: { path: { id } }, body })),

  remover: (id: number) => dados(api.DELETE('/api/Aluno/{id}', { params: { path: { id } } })),
};
