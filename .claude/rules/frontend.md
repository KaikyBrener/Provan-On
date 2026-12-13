---
paths:
  - "frontend-next/**"
---

# Regras do frontend (frontend-next)

O `frontend-next/CLAUDE.md` (gerado pelo `next dev`) vale junto com estas regras: o Next 16 mudou APIs, e a documentação da versão instalada fica em `node_modules/next/dist/docs/`.

## Organização

- Uma pasta por papel em `src/app/`: `admin`, `professor`, `aluno`. Layout de cada papel cuida da checagem de sessão.
- Chamadas à API só em `src/services/`, com o cliente tipado de `src/lib/api/client.ts` (`api.GET("/api/...")` dentro de `dados(...)`). Tela não chama `fetch` nem o cliente direto.
- Componentes reutilizáveis em `src/components/ui`; layouts em `src/components/layout`.
- Hooks de navegador (`sessionStorage`, montagem) em `src/lib/hooks.ts`, com `useSyncExternalStore`. Não usar `setState` dentro de `useEffect` para isso.

## Contrato com a API

- Os tipos gerados em `src/lib/api/schema.d.ts` são a fonte da verdade. Não editar esse arquivo nem escrever interface à mão para DTO da API: usar `Esquemas["NomeDoDTO"]` de `src/lib/api/client.ts`.
- Mudou rota ou DTO na API? Rodar `./scripts/gerar-openapi.ps1` na raiz e versionar `ApiProvaOnline/openapi.json` e `schema.d.ts`. A CI falha se estiverem desatualizados.
- Não adivinhar nome de campo com `a || b || c`: se o tipo não tem o campo, a API não manda.
- Datas trafegam em ISO 8601 com `Z`. Para enviar um `datetime-local`, usar `new Date(valor).toISOString()`. Para exibir, `toLocaleString("pt-BR")`. Data sem hora (`dataNascimento`) usa só os 10 primeiros caracteres.
- Erro da API chega como `ErroApi` (status e corpo); mostrar com `mensagemDeErro` (`src/lib/erros.ts`).
- `ErroApi` com status 403 em `pontuacaoAluno` e corpo `NotaIndisponivelResponse` significa "nota ainda não liberada", não erro.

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
