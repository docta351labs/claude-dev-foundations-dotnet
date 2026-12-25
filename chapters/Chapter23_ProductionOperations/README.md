# Capítulo 23: Operarlo después del lanzamiento (`2.3` apoyo)

- **Dominio 2**: Applications and Integration (`20%`)
- **Soporte para Skill**: `2.3 Configuration and SDLC Integration`

## Qué demuestra el código (`Chapter23Example.cs`)
1. **Gates capaces de decir "No"**: producción es una fase continua tras el lanzamiento.
2. **Telemetría Día 1**:
   - Contraste entre coste estimado por tokens y factura real del proveedor.
   - Tracking **separado** de `stop_reason = refusal` (ya que viaja sobre HTTP 200).
3. **Ciclo de vida y retención**:
   - Aviso de retiro de 60 días (calendarios independientes en Bedrock/Vertex).
   - Incidentes convertidos en pruebas/requisitos verificables, y relojes de retención (6 años por defecto en logs/Activity Feed) que sobreviven al decomiso.
