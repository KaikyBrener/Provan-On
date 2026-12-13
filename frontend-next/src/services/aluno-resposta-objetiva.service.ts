import { api, dados, type Esquemas } from '@/lib/api/client';

export type PontuacaoDoAluno = Esquemas['AlunoPontuacaoDTO'];
export type ResultadoParcial = Esquemas['ResultadoParcialDTO'];
/** 403 de pontuacaoAluno antes do fim da prova. */
export type NotaIndisponivel = Esquemas['NotaIndisponivelResponse'];
/** alternativaSelecionada: 0=A, 1=B, 2=C, 3=D. */
export type CadastrarRespostaObjetiva = Esquemas['CadastrarRespostaObjetivaRequest'];

export const alunoRespostaObjetivaService = {
  listarPontuacoesProva: (provaId: number) =>
    dados(api.GET('/api/AlunoRespostaObjetiva/ListarPontuacoesProva/{provaId}', { params: { path: { provaId } } })),

  pontuacaoAluno: (alunoId: number, provaId: number) =>
    dados(api.GET('/api/AlunoRespostaObjetiva/PontuacaoAluno', { params: { query: { alunoId, provaId } } })),

  cadastrar: (body: CadastrarRespostaObjetiva) =>
    dados(api.POST('/api/AlunoRespostaObjetiva/CadastrarAlunoRespostaObjetiva', { body })),

  /** Recalcula a nota das objetivas (admin e professor). */
  corrigirProva: (alunoId: number, provaId: number) =>
    dados(api.POST('/api/AlunoRespostaObjetiva/CorrigirProva', { params: { query: { alunoId, provaId } } })),
};
