import { api } from '@/lib/axios';

export interface CadastrarRespostaDiscursiva {
  idAluno: number;
  idPergunta: number;
  resposta: string;
}

export const alunoRespostaService = {
  async cadastrar(data: CadastrarRespostaDiscursiva) {
    const response = await api.post('/AlunoResposta/CadastrarAlunoResposta', data);
    return response.data;
  }
};
