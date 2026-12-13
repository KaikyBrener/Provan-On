import { api, dados, type Esquemas } from '@/lib/api/client';

export type LoginRequest = Esquemas['LoginRequest'];
export type LoginResponse = Esquemas['LoginResponse'];
export type UsuarioLogado = Esquemas['UsuarioLogadoDTO'];

export const authService = {
  async login(body: LoginRequest): Promise<LoginResponse> {
    const resposta = await dados(api.POST('/api/Auth/login', { body }));

    if (resposta.token && typeof window !== 'undefined') {
      sessionStorage.setItem('token', resposta.token);
      sessionStorage.setItem('user', JSON.stringify(resposta.usuario));
    }

    return resposta;
  },

  logout() {
    if (typeof window !== 'undefined') {
      sessionStorage.removeItem('token');
      sessionStorage.removeItem('user');
      window.location.href = '/login';
    }
  },

  getUser(): UsuarioLogado | null {
    if (typeof window !== 'undefined') {
      const userStr = sessionStorage.getItem('user');
      if (userStr) {
        try {
          return JSON.parse(userStr) as UsuarioLogado;
        } catch {
          return null;
        }
      }
    }
    return null;
  },

  isAuthenticated() {
    if (typeof window !== 'undefined') {
      return !!sessionStorage.getItem('token');
    }
    return false;
  }
};
