---
paths:
  - "frontend-next/**"
---

# Regras do frontend (frontend-next)

O `frontend-next/CLAUDE.md` (gerado pelo `next dev`) vale junto com estas regras: o Next 16 mudou APIs, e a documentação da versão instalada fica em `node_modules/next/dist/docs/`.

## Organização

- Uma pasta por papel em `src/app/`: `admin`, `professor`, `aluno`. Layout de cada papel cuida da checagem de sessão.
- Chamadas à API só em `src/services/`, usando o cliente de `src/lib/`. Tela não chama `fetch` nem o cliente direto.
- Componentes reutilizáveis em `src/components/ui`; layouts em `src/components/layout`.
- Hooks de navegador (`sessionStorage`, montagem) em `src/lib/hooks.ts`, com `useSyncExternalStore`. Não usar `setState` dentro de `useEffect` para isso.

## Contrato com a API

- O nome do campo é o que a API devolve em camelCase (`codigo`, `dataHoraRegistro`, `pontuacaoFinal`). Não adivinhar com `a || b || c`.
- Toda chamada declara o tipo da resposta.
- Datas trafegam em ISO 8601 com `Z`. Para enviar um `datetime-local`, usar `new Date(valor).toISOString()`. Para exibir, `toLocaleString("pt-BR")`. Data sem hora (`dataNascimento`) usa só os 10 primeiros caracteres.
- Erro da API vem em `response.data.message`; mostrar com `mensagemDeErro` (`src/lib/erros.ts`).
- 403 com `disponivelEm` em `PontuacaoAluno` significa "nota ainda não liberada", não erro.

## Formulários

- React Hook Form + `zodResolver` + Zod, com mensagens em português e tipo via `z.infer`.
- Importar o Zod sempre como `import * as z from "zod"`. `import { z } from "zod"` leva o pacote inteiro (traduções e JSON Schema) para o navegador.

## Interface

- Cores, raios e espaços pelos tokens do Tailwind (`@theme` em `globals.css`): `bg-primary`, `text-text-main`, `border-border` etc. Sem cor fixa nova sem motivo.
- Ícones só do `lucide-react`, importados por nome.
- Toda tela que busca dados tem estado de carregando, vazio e erro.
- Nenhum framework visual novo (Fluent UI, MUI, kits de componentes): crescer os componentes de `components/ui`.
- Bibliotecas pesadas que só aparecem em parte da tela (gráficos) entram com `next/dynamic`.

## Antes do PR

`npm run typecheck`, `npm run lint` e `npm run build` sem erros.
