# Capítulo 6: Que cumpla el esquema no significa que sea correcto

- **Dominio 6 — Prompt and Context Engineering (15%)** · Skill `6.3 Structured Output and Defensive Parsing`

## Conceptos clave
1. **Forma vs Verdad**: `OutputConfig.Format` (`json_schema`) garantiza que los campos y tipos cumplan la gramática, pero **no verifica que los valores sean verdaderos**.
2. **Escapes con HTTP 200**: comprueba `stop_reason` (`refusal`, `max_tokens`) antes de parsear, y compara `enum` **sin distinguir mayúsculas/minúsculas**.
3. **Validación al recibir**: los SDKs eliminan restricciones como `minimum` o `maxLength` al enviar el esquema; tu código debe validar rangos y asignar un destino al fallo (nunca descartar en silencio).
4. **Parseo defensivo**: tolera campos nuevos registrándolos, distingue `ausente` vs `null` vs `""`, rechaza tipos incompatibles (no conviertas texto inválido en `0`).
5. **Verificación correlacionada**: puntuaciones de confianza del modelo o voto mayoritario fallan en los mismos errores. Verifica aritmética, totales y fuentes **fuera del modelo**.

## Qué hace `Chapter06Example.cs`
- Usa `OutputConfig { Format = new JsonOutputFormat { Schema = ... } }` en el SDK oficial.
- Ejecuta `ParseAndVerifyIndependently` para recomputar `subtotal + tax == reported_total` en C# y enrutar discrepancias a revisión humana.
