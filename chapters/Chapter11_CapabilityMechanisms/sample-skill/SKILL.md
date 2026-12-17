---
name: month-end-reconciliation
description: Prepara el informe oficial de cierre mensual de conciliación financiera siguiendo la plantilla del equipo de finanzas. Úsalo cuando el usuario solicite cierre mensual, conciliación o partidas abiertas de fin de mes.
---

# Procedimiento de Cierre Mensual

1. **Sección I — Resumen Ejecutivo**: totales conciliados en EUR sin improvisar encabezados.
2. **Sección II — Partidas Abiertas**: consultar siempre mediante `erp-mcp:list_open_items`.
3. **Sección III — Checklist de Revisión**: leer `./templates/checklist.md` (ruta relativa con `/` para portabilidad entre sistemas).

## Dependencias declaradas
- Variable de entorno `FISCAL_CALENDAR_TZ` definida en el entorno de ejecución.
