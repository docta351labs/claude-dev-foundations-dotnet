import { existsSync, readFileSync, statSync } from "node:fs";
import { extname, resolve, sep } from "node:path";
import { fileURLToPath } from "node:url";
import { defineConfig, type Plugin } from "vite";
import react from "@vitejs/plugin-react";

const MIME: Record<string, string> = {
  ".html": "text/html; charset=utf-8",
  ".js": "text/javascript; charset=utf-8",
  ".css": "text/css; charset=utf-8"
};

const MOCK_EXAM_DIR = fileURLToPath(new URL("../mock-exam", import.meta.url));

/** Serves the standalone ../mock-exam folder at /mock-exam/. Dev server only: it is not part of the build. */
function mockExam(): Plugin {
  return {
    name: "mock-exam",
    configureServer(server) {
      server.middlewares.use("/mock-exam", (req, res, next) => {
        const { pathname } = new URL(req.originalUrl ?? "/", "http://localhost");
        if (pathname === "/mock-exam") {
          res.writeHead(302, { Location: "/mock-exam/" }).end();
          return;
        }
        const file = resolve(MOCK_EXAM_DIR, pathname.slice("/mock-exam/".length) || "index.html");
        const type = MIME[extname(file)];
        if (!type || !file.startsWith(MOCK_EXAM_DIR + sep) || !existsSync(file) || !statSync(file).isFile()) return next();
        res.writeHead(200, { "Content-Type": type, "Cache-Control": "no-cache" }).end(readFileSync(file));
      });
    }
  };
}

export default defineConfig(({ command }) => ({
  plugins: [react(), mockExam()],
  define: {
    // The sidebar links to the mock exam only where it is actually served.
    __HAS_MOCK_EXAM__: command === "serve" && existsSync(resolve(MOCK_EXAM_DIR, "index.html"))
  },
  build: {
    rollupOptions: {
      input: { main: "index.html", exam: "exam.html" }
    }
  },
  server: {
    port: 5173,
    proxy: {
      "/api": {
        target: "http://localhost:5050",
        changeOrigin: true
      }
    }
  }
}));
