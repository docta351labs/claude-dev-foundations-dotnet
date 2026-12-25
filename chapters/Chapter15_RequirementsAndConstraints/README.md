# Capítulo 15: Las restricciones que nadie menciona deciden el diseño

- **Dominio 1 — Agents and Workflows (17%)** · Skill `1.1 Architecture and Runtime Selection (supporting)`

## Conceptos clave
1. **Standing Constraints**: propiedades previas del entorno (multi-tenant, auditoría, invalidación) que no aparecen en el ticket pero deciden el diseño.
2. **Requisitos comprobables (pass/fail)**: si ninguna observación podría demostrar que falló, es una preferencia, no un requisito.
3. **Filtro binario vs ponderación**: HIPAA, ZDR y residencia de datos eliminan candidatos **antes** de comparar latencia o costo.
4. **Geografía en dos ajustes independientes**: `inference_geo` (por petición o workspace, `1.1x` en US) y ubicación del workspace (fija al crearse).

## Qué hace `Chapter15Example.cs`
- Implementa `FilterByHardConstraints` descartando despliegues incompatibles antes de ordenar por latencia.
- Usa `AnthropicClient` para convertir metas vagas de negocio en criterios observables pass/fail con origen de restricción.
