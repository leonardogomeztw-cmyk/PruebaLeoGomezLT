// VITE_API_BASE_URL
const BASE_URL = (
  import.meta.env.VITE_API_BASE_URL || "http://localhost:8080"
).replace(/\/$/, "");

async function request(path, options) {
  let response;
  try {
    response = await fetch(`${BASE_URL}${path}`, options);
  } catch {
    throw new Error(
      "No se pudo conectar con el servidor. Verifica que la API esté en ejecución.",
    );
  }

  // Algunas respuestas de error pueden no traer JSON; por eso el catch -> null.
  const body = await response.json().catch(() => null);

  if (!response.ok) {
    throw new Error(
      body?.error ??
        body?.title ??
        `Error inesperado (HTTP ${response.status})`,
    );
  }
  return body;
}

/** GET /providers/available */
export const getAvailableProviders = () => request("/providers/available");

/** POST /optimize  -> { requestId, selectedProvider, candidates } */
export const optimize = (payload) =>
  request("/optimize", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(payload),
  });
