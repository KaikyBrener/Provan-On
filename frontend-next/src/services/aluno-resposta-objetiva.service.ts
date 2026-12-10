import { api } from '@/lib/axios';

export interface Pontuacao {
  pontuacaoFinal?: number;
  pontuacao?: number;
  nota?: number;
}

/** alternativaSelecionada: 0=A, 1=B, 2=C, 3=D. */
export interface CadastrarRespostaObjetiva {
  alunoId: number;
  perguntaObjetivaId: number;
  alternativaSelecionada: number;
  provaId: number;
}

export const alunoRespostaObjetivaService = {
  async listarPontuacoesProva(provaId: number) {
    const response = await api.get<Pontuacao[]>(`/AlunoRespostaObjetiva/ListarPontuacoesProva/${provaId}`);
    return response.data;
  },
  async pontuacaoAluno(alunoId: number | string, provaId: number | string) {
    const response = await api.get(`/AlunoRespostaObjetiva/PontuacaoAluno?alunoId=${alunoId}&provaId=${provaId}`);
    return response.data;
  },
  async cadastrar(data: CadastrarRespostaObjetiva) {
    const response = await api.post('/AlunoRespostaObjetiva/CadastrarAlunoRespostaObjetiva', data);
    return response.data;
  },
  async corrigirProva(data: { alunoId: number | string; provaId: number | string }) {
    // A API lê alunoId e provaId da query string, não do corpo.
    const response = await api.post('/AlunoRespostaObjetiva/CorrigirProva', null, {
      params: { alunoId: data.alunoId, provaId: data.provaId },
    });
    return response.data;
  }
};
