/**
 * Exportar como Iconify JSON (issue #125): el documento como un icono de Iconify, es decir, el
 * contenido de su raíz (`body`) y su caja (`left`, `top`, `width`, `height`).
 *
 * El `body` queda limpio y compacto: sin título, descripción ni metadatos, sin comentarios, sin
 * datos de editores (los `data-winvector-*` y los atributos de Inkscape o Sodipodi) y sin espacios
 * entre etiquetas (salvo dentro de los textos). Los estilos escritos en la raíz se pasan a un `<g>`
 * que lo envuelve, para que el icono se vea igual.
 */

const SVG_NS = "http://www.w3.org/2000/svg";
const XLINK_NS = "http://www.w3.org/1999/xlink";
const XML_NS = "http://www.w3.org/XML/1998/namespace";

/** Icono de Iconify (`IconifyIcon`). */
export interface IconifyIcon {
  readonly body: string;
  readonly left: number;
  readonly top: number;
  readonly width: number;
  readonly height: number;
}

/** Elementos que no forman parte del dibujo. */
const DROPPED = new Set(["title", "desc", "metadata"]);

/** Elementos cuyo texto se dibuja: sus espacios cuentan. */
const TEXT_CONTENT = new Set(["text", "tspan", "textPath"]);

/** Atributos de la raíz que son del propio `<svg>`, no estilos que heredan sus hijos. */
const ROOT_ONLY = new Set([
  "width",
  "height",
  "viewBox",
  "preserveAspectRatio",
  "x",
  "y",
  "version",
  "baseProfile",
  "id",
  "zoomAndPan",
  "contentScriptType",
  "contentStyleType",
]);

/** True si el atributo es de un editor o un espacio de nombres ajeno (no de SVG, XLink ni XML). */
const isForeign = (attribute: Attr) =>
  attribute.name.startsWith("data-winvector-") ||
  attribute.name.startsWith("xmlns") ||
  (attribute.namespaceURI !== null &&
    attribute.namespaceURI !== XLINK_NS &&
    attribute.namespaceURI !== XML_NS);

/** Deja el elemento (y sus descendientes) como va en el icono. */
function clean(element: Element): void {
  for (const attribute of [...element.attributes]) {
    if (attribute.namespaceURI === XLINK_NS && attribute.localName === "href") {
      // SVG 2: `href` sin espacio de nombres, que no necesita declarar xlink en el icono.
      element.removeAttributeNode(attribute);
      if (!element.hasAttribute("href")) element.setAttribute("href", attribute.value);
    } else if (isForeign(attribute)) {
      element.removeAttributeNode(attribute);
    }
  }
  const keepsSpaces = TEXT_CONTENT.has(element.localName);
  for (const child of [...element.childNodes]) {
    if (child.nodeType === child.ELEMENT_NODE) {
      const inner = child as Element;
      if (inner.namespaceURI !== SVG_NS || DROPPED.has(inner.localName)) inner.remove();
      else clean(inner);
    } else if (child.nodeType === child.TEXT_NODE || child.nodeType === child.CDATA_SECTION_NODE) {
      if (
        !keepsSpaces &&
        element.localName !== "style" &&
        (child.textContent ?? "").trim() === ""
      ) {
        child.remove();
      }
    } else {
      // Comentarios e instrucciones de procesamiento.
      child.remove();
    }
  }
}

/** Número de un atributo de longitud de la raíz (sin unidades relativas), o `null`. */
function length(root: Element, name: string): number | null {
  const text = root.getAttribute(name);
  if (text === null || text.trim().endsWith("%")) return null;
  const value = Number.parseFloat(text);
  return Number.isFinite(value) && value > 0 ? value : null;
}

/** Caja del icono: el `viewBox`, o el ancho y alto de la raíz, o 16 × 16. */
function box(root: Element): Omit<IconifyIcon, "body"> {
  const values = (root.getAttribute("viewBox") ?? "")
    .trim()
    .split(/[\s,]+/)
    .map(Number);
  const [left, top, width, height] = values;
  if (
    values.length === 4 &&
    values.every(Number.isFinite) &&
    width !== undefined &&
    height !== undefined &&
    width > 0 &&
    height > 0
  ) {
    return { left: left ?? 0, top: top ?? 0, width, height };
  }
  return {
    left: 0,
    top: 0,
    width: length(root, "width") ?? 16,
    height: length(root, "height") ?? 16,
  };
}

/**
 * Convierte el texto de un documento SVG en un icono de Iconify. No toca el documento: trabaja
 * sobre una copia.
 */
export function iconifyIcon(svg: string): IconifyIcon {
  const parsed = new DOMParser().parseFromString(svg.replace(/^\uFEFF/, ""), "image/svg+xml");
  const root = parsed.documentElement;
  if (root.namespaceURI !== SVG_NS || root.localName !== "svg") {
    throw new Error("El documento no es un SVG");
  }
  const icon = box(root);
  clean(root);

  // Los estilos de la raíz (relleno, trazo, clases…) los hereda el dibujo: van a un <g>.
  const inherited = [...root.attributes].filter(
    (attribute) => attribute.namespaceURI === null && !ROOT_ONLY.has(attribute.name),
  );
  const serializer = new XMLSerializer();
  const declaration = new RegExp(` xmlns(:\\w+)?="[^"]*"`, "g");
  let body = [...root.childNodes]
    .map((node) => serializer.serializeToString(node).replace(declaration, ""))
    .join("");
  if (inherited.length > 0 && body !== "") {
    const group = parsed.createElementNS(SVG_NS, "g");
    for (const attribute of inherited) group.setAttribute(attribute.name, attribute.value);
    body = serializer
      .serializeToString(group)
      .replace(declaration, "")
      .replace(/\/>$/, `>${body}</g>`);
  }
  return { body, ...icon };
}
