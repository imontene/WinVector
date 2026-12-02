import { describe, expect, it } from "vitest";
import { iconifyIcon } from "./iconify";

describe("exportar como Iconify (issue #125)", () => {
  it("toma la caja del viewBox y deja el dibujo sin espacios entre etiquetas", () => {
    const icon =
      iconifyIcon(`<svg xmlns="http://www.w3.org/2000/svg" width="48" height="48" viewBox="2 4 24 24">
      <path d="M0 0H10V10Z" fill="#123456"/>
      <circle cx="5" cy="5" r="2"/>
    </svg>`);
    expect(icon).toEqual({
      body: '<path d="M0 0H10V10Z" fill="#123456"/><circle cx="5" cy="5" r="2"/>',
      left: 2,
      top: 4,
      width: 24,
      height: 24,
    });
  });

  it("sin viewBox usa el ancho y el alto; sin nada, 16 × 16", () => {
    expect(
      iconifyIcon(`<svg xmlns="http://www.w3.org/2000/svg" width="32px" height="20"/>`),
    ).toMatchObject({ left: 0, top: 0, width: 32, height: 20, body: "" });
    expect(iconifyIcon(`<svg xmlns="http://www.w3.org/2000/svg" width="100%"/>`)).toMatchObject({
      width: 16,
      height: 16,
    });
  });

  it("quita metadatos, comentarios y datos de editores; xlink:href pasa a href", () => {
    const icon = iconifyIcon(`<?xml version="1.0"?>
<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink"
     xmlns:inkscape="http://www.inkscape.org/namespaces/inkscape"
     xmlns:sodipodi="http://sodipodi.sourceforge.net/DTD/sodipodi-0.dtd" viewBox="0 0 10 10">
  <title>Logo</title><desc>Algo</desc><metadata><x/></metadata>
  <!-- un comentario -->
  <sodipodi:namedview id="vista"/>
  <defs><linearGradient id="g"><stop offset="0" stop-color="#000"/></linearGradient></defs>
  <g inkscape:label="Capa 1" inkscape:groupmode="layer" data-winvector-collect="always">
    <path d="M0 0H1" fill="url(#g)" data-winvector-unrounded="M0 0H1"><title>Pista</title></path>
    <use xlink:href="#g"/>
  </g>
</svg>`);
    expect(icon.body).toBe(
      '<defs><linearGradient id="g"><stop offset="0" stop-color="#000"/></linearGradient></defs>' +
        '<g><path d="M0 0H1" fill="url(#g)"/><use href="#g"/></g>',
    );
  });

  it("los estilos de la raíz se pasan a un grupo; los espacios de los textos se conservan", () => {
    const icon =
      iconifyIcon(`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" class="icono" id="raiz">
  <text x="1" y="10" xml:space="preserve">  Hola  <tspan> mundo</tspan></text>
</svg>`);
    expect(icon.body).toBe(
      '<g fill="none" stroke="currentColor" stroke-width="2" class="icono">' +
        '<text x="1" y="10" xml:space="preserve">  Hola  <tspan> mundo</tspan></text></g>',
    );
  });

  it("un documento que no es SVG da un error", () => {
    expect(() => iconifyIcon("<html/>")).toThrow();
  });
});
