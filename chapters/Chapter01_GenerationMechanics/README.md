# Capítulo 1: What This Exam Tests That an Interview Does Not

- **Dominio 5 — Model Selection and Optimization (12%)** · Skill `5.1 Generation Mechanics and Model Options`

## Conceptos clave
1. **Un token (~3.5 caracteres en inglés)** mide la entrada facturada, la salida generada y los tokens de razonamiento oculto (`thinking`).
2. **Muestreo no determinista**: dos llamadas idénticas pueden producir redacciones distintas incluso con `temperature = 0`. No es un defecto; la aplicación lo absorbe validando salidas y reintentando si falla el contrato.
3. **Capacidad vs Selección**: `temperature` selecciona tokens; la ventana de contexto define cuánto cabe (con degradación progresiva llamada *context rot*).
4. **Diales independientes**: `Model` (capacidad), `Thinking` / `Adaptive Thinking` (razonamiento), `Effort` (profundidad de razonamiento sin cabecera beta) y `Fast Mode` (velocidad de tokens/seg a tarifa premium). Activar/desactivar `thinking` entre peticiones invalida el *prompt caching*.
5. **Zero-shot, One-shot, Multi-shot**: si ya tienes ejemplos etiquetados del formato esperado, incluirlos en el prompt es la solución más rápida y barata antes de entrenar modelos o montar infraestructura extra.

## Qué hace `Chapter01Example.cs`
- Construye un `MessageCreateParams` con el SDK oficial `Anthropic` usando `OutputConfig { Effort = ... }` y ejemplos `multi-shot` en `System`.
- Envía la **misma petición dos veces** (`CreateWithRequestIdAsync`) para comparar si los textos coinciden byte-a-byte y los valida con `ValidateClassificationJson` en la capa de aplicación.
