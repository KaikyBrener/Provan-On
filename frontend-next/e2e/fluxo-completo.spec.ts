import { expect, test, type Browser, type Page } from "@playwright/test";

/**
 * Fluxo completo, como na sala de aula:
 * admin cadastra o professor → professor cria a prova → aluno entra pelo link,
 * responde e entrega → a nota fica bloqueada até o fim → depois do fim, a nota aparece.
 *
 * A prova termina cerca de 2 minutos depois de criada, então o teste espera esse tempo.
 */

const ADMIN_EMAIL = process.env.Seed__AdminEmail ?? "admin@e2e.local";
const ADMIN_SENHA = process.env.Seed__AdminPassword ?? "senha-e2e-123";

/** Valor de um <input type="datetime-local"> (o navegador do teste está em UTC). */
function datetimeLocal(data: Date): string {
  return data.toISOString().slice(0, 16);
}

async function novaPagina(browser: Browser): Promise<Page> {
  // Contexto novo = sessionStorage vazio, como outro navegador.
  const contexto = await browser.newContext();
  return contexto.newPage();
}

async function entrar(page: Page, email: string, senha: string) {
  await page.goto("/login");
  await page.locator('input[name="email"]').fill(email);
  await page.locator('input[name="senha"]').fill(senha);
  await page.locator('button[type="submit"]').click();
}

test("professor cria a prova, aluno responde e a nota aparece depois do fim", async ({ browser }) => {
  test.setTimeout(6 * 60_000);

  const sufixo = Date.now().toString(36);
  const professor = { nome: `Professor E2E ${sufixo}`, email: `prof-${sufixo}@e2e.local`, senha: "senha-prof-123" };
  const tituloProva = `Prova E2E ${sufixo}`;

  // 1. Admin cadastra o professor.
  const admin = await novaPagina(browser);
  await entrar(admin, ADMIN_EMAIL, ADMIN_SENHA);
  await expect(admin).toHaveURL(/\/admin\/dashboard/);

  await admin.goto("/admin/professores/cadastrar");
  await admin.locator('input[name="nome"]').fill(professor.nome);
  await admin.locator('input[name="email"]').fill(professor.email);
  await admin.locator('input[name="senha"]').fill(professor.senha);
  await admin.locator('button[type="submit"]').click();
  await expect(admin).toHaveURL(/\/admin\/professores$/);
  await expect(admin.getByText(professor.email)).toBeVisible();

  // 2. Professor cria a prova: uma objetiva (gabarito B) e uma discursiva.
  const prof = await novaPagina(browser);
  await entrar(prof, professor.email, professor.senha);
  await expect(prof).toHaveURL(/\/professor\/dashboard/);

  // Início no minuto passado; fim 2 minutos à frente (o campo tem precisão de minuto).
  const agora = new Date();
  const inicio = new Date(agora.getTime() - 60_000);
  const fim = new Date(agora.getTime() + 2 * 60_000);
  fim.setUTCSeconds(0, 0);
  if (fim.getTime() - agora.getTime() < 90_000) fim.setUTCMinutes(fim.getUTCMinutes() + 1);

  await prof.goto("/professor/provas/cadastrar");
  await prof.locator('input[name="titulo"]').fill(tituloProva);
  await prof.locator("#dataHoraInicio").fill(datetimeLocal(inicio));
  await prof.locator("#dataHoraFim").fill(datetimeLocal(fim));

  await prof.getByRole("button", { name: "Adicionar Objetiva" }).click();
  await prof.locator('textarea[name="questoes.0.enunciado"]').fill("Quanto é 1 + 1?");
  for (const [letra, texto] of [["A", "1"], ["B", "2"], ["C", "3"], ["D", "4"]]) {
    await prof.locator(`input[name="questoes.0.opcao${letra}"]`).fill(texto);
  }
  await prof.locator("#q0_optB").check();

  await prof.getByRole("button", { name: "Adicionar Discursiva" }).click();
  await prof.locator('textarea[name="questoes.1.enunciado"]').fill("Explique a soma.");

  const criacao = prof.waitForResponse(
    (r) => r.url().endsWith("/api/Prova") && r.request().method() === "POST",
  );
  await prof.getByRole("button", { name: "Salvar Prova" }).click();
  const prova = (await (await criacao).json()) as { id: number; codigo: string };
  expect(prova.codigo).toMatch(/^[A-Z0-9]{6}$/);
  await expect(prof).toHaveURL(/\/professor\/provas$/);
  await expect(prof.getByText(tituloProva)).toBeVisible();

  // 3. Aluno entra pelo link copiado pelo professor e responde.
  const aluno = await novaPagina(browser);
  await aluno.goto(`/aluno?codigo=${prova.codigo}`);
  await expect(aluno.locator('input[name="codigoProva"]')).toHaveValue(prova.codigo);
  await aluno.locator('input[name="nome"]').fill(`Aluno E2E ${sufixo}`);
  await aluno.locator('input[name="dataNascimento"]').fill("2008-03-15");
  await aluno.getByRole("button", { name: "Acessar Prova" }).click();
  await expect(aluno).toHaveURL(/\/aluno\/prova\//);

  await expect(aluno.getByText("Quanto é 1 + 1?")).toBeVisible();
  await aluno.getByRole("radio").nth(1).check();
  await aluno.getByPlaceholder("Digite sua resposta aqui...").fill("1 + 1 = 2 porque junta uma unidade com outra.");

  await aluno.getByRole("button", { name: "Finalizar Prova" }).click();
  await aluno.getByRole("button", { name: "Entregar Definitivamente" }).click();
  await expect(aluno).toHaveURL(/\/aluno\/resultado/);

  // 4. Antes do fim: nota bloqueada.
  await expect(aluno.getByText(/A nota fica disponível depois que a prova encerrar/)).toBeVisible();
  await expect(aluno.getByText("Sua Nota", { exact: true })).toHaveCount(0);

  // 5. Depois do fim: nota liberada (objetiva certa = 1.0; discursiva pendente).
  const espera = fim.getTime() - Date.now() + 3_000;
  if (espera > 0) await aluno.waitForTimeout(espera);
  await aluno.getByRole("button", { name: "Ver nota novamente" }).click();

  await expect(aluno.getByText("Sua Nota", { exact: true })).toBeVisible();
  await expect(aluno.getByText("1.0", { exact: true })).toBeVisible();
  await expect(aluno.getByText("Acertos", { exact: true })).toBeVisible();

  // 6. Painel do professor mostra a prova encerrada com o aluno avaliado.
  await prof.goto("/professor/provas");
  await expect(prof.getByRole("row", { name: new RegExp(tituloProva) })).toContainText("Encerrada");
});
