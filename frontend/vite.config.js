import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

// Puerto 5173 = origen permitido por defecto en el CORS de la API.
export default defineConfig({
  plugins: [react()],
  server: { host: true, port: 5173 },
});
