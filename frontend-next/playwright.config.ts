import { defineConfig, devices } from "@playwright/test";

/**
 * E2E do fluxo completo (e2e/). Sobe a API e o frontend em portas próprias,
 * para não brigar com o `dev.ps1`:
 *   API  http://localhost:5080 (Development: aplica as migrations e cria o admin do Seed)
 *   Web  http://localhost:3080 (build de produção apontando para a API acima)
 *
 * A API lê do ambiente: ConnectionStrings__DefaultConnection, Jwt__Key,
 * Seed__AdminEmail e Seed__AdminPassword. Use um banco só para o E2E: o teste
 * cria professor, prova e aluno a cada execução. Veja o README.
 */
const API = "http://localhost:5080";
const WEB = "http://localhost:3080";

export default defineConfig({
  testDir: "./e2e",
  fullyParallel: false,
  workers: 1,
  forbidOnly: !!process.env.CI,
  retries: 0,
  reporter: process.env.CI ? [["list"], ["html", { open: "never" }]] : "list",
  use: {
    baseURL: WEB,
    // Fuso fixo em UTC: o datetime-local do formulário fica igual ao ISO sem o "Z".
    timezoneId: "UTC",
    locale: "pt-BR",
    trace: "retain-on-failure",
    screenshot: "only-on-failure",
  },
  projects: [{ name: "chromium", use: { ...devices["Desktop Chrome"] } }],
  webServer: [
    {
      command: "dotnet run --project ../ApiProvaOnline/ApiProvaOnline --no-launch-profile",
      url: `${API}/swagger/index.html`,
      env: { ASPNETCORE_ENVIRONMENT: "Development", ASPNETCORE_URLS: API },
      reuseExistingServer: !process.env.CI,
      timeout: 180_000,
      stdout: "pipe",
    },
    {
      command: "npm run build && npm run start -- -p 3080",
      url: WEB,
      env: { NEXT_PUBLIC_API_URL: `${API}/api` },
      reuseExistingServer: !process.env.CI,
      timeout: 300_000,
    },
  ],
});
