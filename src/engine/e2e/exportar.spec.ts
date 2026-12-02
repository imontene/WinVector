import { expect, test } from "@playwright/test";
import { command, hostSend, openWithFakeHost, sample, sent } from "./host";

/** Exportar como Iconify JSON (issue #125). */

test.beforeEach(async ({ page }) => {
  await openWithFakeHost(page);
});

test("el documento se da como icono de Iconify sin cambiarlo", async ({ page }) => {
  await hostSend(page, command("c-icon", "document.exportIconify", { documentId: "d1" }));
  await expect
    .poll(async () => (await sent(page)).find((m) => m.id === "c-icon"))
    .toMatchObject({
      ok: true,
      payload: { documentId: "d1", left: 0, top: 0, width: 400, height: 300 },
    });
  const icon = (await sent(page)).find((m) => m.id === "c-icon")?.payload as { body: string };
  // Sin el título ni espacios entre etiquetas; con el degradado y el dibujo.
  expect(icon.body).not.toContain("<title>");
  expect(icon.body).not.toContain("xmlns");
  expect(icon.body).toMatch(/^<defs><linearGradient id="cielo"/);
  expect(icon.body).toContain('<text id="titulo"');

  await hostSend(page, command("c-ser", "document.serialize", { documentId: "d1" }));
  await expect
    .poll(async () => (await sent(page)).find((m) => m.id === "c-ser"))
    .toMatchObject({ payload: { svg: sample } });
});
