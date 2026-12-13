import { api, dados, type Esquemas } from '@/lib/api/client';

export type CadastrarRespostaDiscursiva = Esquemas['CadastrarRespostaDiscursivaRequest'];

export const alunoRespostaService = {
  cadastrar: (body: CadastrarRespostaDiscursiva) =>
    dados(api.POST('/api/AlunoResposta/CadastrarAlunoResposta', { body })),
};
