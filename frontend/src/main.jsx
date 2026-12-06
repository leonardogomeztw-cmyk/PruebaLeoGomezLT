import React, { useCallback, useEffect, useState } from "react";
import { createRoot } from "react-dom/client";
import { getAvailableProviders, optimize } from "./api";
import "./style.css";

// Tipos de asistencia soportados.
const ASSISTANCE_TYPES = [
  { value: "grua", label: "Grúa" },
  { value: "bateria", label: "Batería" },
  { value: "cerrajeria", label: "Cerrajería" },
];

function App() {
  const [type, setType] = useState("grua");
  const [lat, setLat] = useState("4.6486");
  const [lon, setLon] = useState("-74.0776");

  const [providers, setProviders] = useState([]);
  const [result, setResult] = useState(null);
  const [error, setError] = useState("");
  const [optimizing, setOptimizing] = useState(false);
  const [loadingList, setLoadingList] = useState(false);

  const loadProviders = useCallback(async () => {
    setLoadingList(true);
    try {
      setProviders(await getAvailableProviders());
    } catch (e) {
      setError(e.message);
    } finally {
      setLoadingList(false);
    }
  }, []);

  // Carga inicial
  useEffect(() => {
    loadProviders();
  }, [loadProviders]);

  async function handleSubmit(e) {
    e.preventDefault();
    setError("");
    setResult(null);
    setOptimizing(true); // deshabilita el botón

    try {
      const data = await optimize({
        assistanceType: type,
        latitude: Number(lat),
        longitude: Number(lon),
      });
      setResult(data);
      await loadProviders();
    } catch (e) {
      setError(e.message);
    } finally {
      setOptimizing(false);
    }
  }

  return (
    <main>
      <header>
        <div className="brand">Prueba LT</div>
        <span>Leonardo Gómez Torres</span>
      </header>

      <section className="panel">
        <h1>Solicitar</h1>
        <form onSubmit={handleSubmit}>
          <label>
            Tipo
            <select value={type} onChange={(e) => setType(e.target.value)}>
              {ASSISTANCE_TYPES.map((t) => (
                <option key={t.value} value={t.value}>
                  {t.label}
                </option>
              ))}
            </select>
          </label>

          <div className="grid">
            <label>
              Latitud
              <input
                value={lat}
                onChange={(e) => setLat(e.target.value)}
                type="number"
                step="any"
                min="-90"
                max="90"
                required
              />
            </label>
            <label>
              Longitud
              <input
                value={lon}
                onChange={(e) => setLon(e.target.value)}
                type="number"
                step="any"
                min="-180"
                max="180"
                required
              />
            </label>
          </div>

          <button type="submit" disabled={optimizing}>
            {optimizing ? "Buscando..." : "Encontrar mejor proveedor"}
          </button>
        </form>

        {error && (
          <p className="error" role="alert">
            {error}
          </p>
        )}

        {result && (
          <div className="winner">
            <h2>Proveedor recomendado</h2>
            <strong>{result.selectedProvider.name}</strong>
            <p>
              ETA: {result.selectedProvider.etaMinutes} min · Distancia:{" "}
              {result.selectedProvider.distanceKm} km · Score:{" "}
              {result.selectedProvider.score}
            </p>

            {/* El backend devuelve el ranking completo; se muestra para transparentar la decisión. */}
            {result.candidates.length > 1 && (
              <details>
                <summary>
                  Ver ranking de candidatos ({result.candidates.length})
                </summary>
                <table>
                  <thead>
                    <tr>
                      <th>Proveedor</th>
                      <th>ETA (min)</th>
                      <th>Km</th>
                      <th>Score</th>
                    </tr>
                  </thead>
                  <tbody>
                    {result.candidates.map((c) => (
                      <tr key={c.id}>
                        <td>{c.name}</td>
                        <td>{c.etaMinutes}</td>
                        <td>{c.distanceKm}</td>
                        <td>{c.score}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </details>
            )}
          </div>
        )}
      </section>

      <section className="panel">
        <div className="heading">
          <h2>Proveedores disponibles</h2>
          <button
            type="button"
            className="secondary"
            onClick={loadProviders}
            disabled={loadingList}
          >
            {loadingList ? "Cargando..." : "Actualizar"}
          </button>
        </div>

        {providers.length === 0 ? (
          <p>
            {loadingList
              ? "Consultando proveedores..."
              : "No hay proveedores disponibles en este momento."}
          </p>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Proveedor</th>
                <th>Servicios</th>
                <th>Rating</th>
                <th>Capacidad</th>
              </tr>
            </thead>
            <tbody>
              {providers.map((p) => (
                <tr key={p.id}>
                  <td>{p.name}</td>
                  <td>{p.assistanceTypes.join(", ")}</td>
                  <td>{p.rating}</td>
                  <td>{p.capacity}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>

      <footer>
        Demo técnica · Datos y ETA simulados · No usar para asignación
        productiva
      </footer>
    </main>
  );
}

createRoot(document.getElementById("root")).render(<App />);
