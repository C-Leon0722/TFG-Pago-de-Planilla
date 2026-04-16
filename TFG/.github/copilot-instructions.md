# Copilot Instructions

## General Guidelines
- First general instruction
- Second general instruction
- Antes de crear nuevos métodos, reutiliza y considera los métodos existentes (por ejemplo, usa `UpdatePassword` si está disponible).

## Code Style
- Usa reglas de formato específicas
- Sigue las convenciones de nomenclatura

## Project-Specific Rules
- Al crear un empleado en este proyecto debe capturarse contraseña de acceso y también la información inicial del contrato laboral.
- En el frontend este proyecto maneja una sola compañía; no se debe pedir selección de empresa en pantallas.
- El proyecto FrontendTFG no utiliza cookies para autenticación; el flujo de login debe basarse en JWT/token sin cookie handlers.
- No se permite modificar la estructura de la base de datos ni crear tablas nuevas ni alterar existentes; solo se permiten agregar datos seed necesarios para funcionamiento y pruebas. Además, no se deben sumar créditos fiscales de hijo/cónyuge en la implementación P0. Las nuevas reglas deben implementarse solo en código/backend/frontend.
- Deducciones porcentuales deben implementarse con convención en `DeductionType.Code` (opción A) y deben limitarse a un máximo del 50%.
- En mantenimiento de deducciones no se debe manejar scope en la UI.
- `WorkSchedule` es crítico para asistencia/puntualidad.
- Configuración del sistema en `appsettings.json`.
- Validación de porcentaje <= 100% solo en frontend.
- Horas extra se calculan automáticamente y solo se incluyen en nómina si están aprobadas antes del corte de 24 horas; aprobaciones posteriores pasan al siguiente período. Cambios de contrato en runtime deben afectar solo nóminas futuras, no históricas.
- Incluir reporte de entradas tardías por colaborador y reporte de asistencia general dentro de los reportes del sistema.
- Para planilla, no redondear cálculos intermedios; redondear únicamente a 2 decimales en el monto final.
- Para fase 6, evitar agregar muchas configuraciones en `PayrollRuntimeSettings`; agregar solo las estrictamente necesarias.
- Validaciones requeridas por el usuario: nombres/puestos/departamentos solo letras, cédula entre 9 y 12 y numérica, campos numéricos solo números, email con formato válido, fecha de ingreso no anterior a hoy, salario base entre 250000 y 2500000, no guardar campos con espacios, y mensajes de error genéricos 'error, inténtalo más tarde'.
- En validaciones de formularios se deben resaltar visualmente los campos inválidos con borde rojo para guiar al usuario.
- Al validar fechas/horas, considerar que la base de datos guarda UTC pero el sistema opera en zona horaria de Costa Rica.
- En colaboradores, el teléfono solo debe permitir números y bloquear guardado si contiene letras.
- La jerarquía de ubicación es Province ? Canton ? District. District solo tiene CantonUuid (no ProvinceUuid). Canton tiene ProvinceUuid. Person tiene DistrictUuid. Desde District se puede navegar al Canton y de ahí a la Provincia.

## Language Preference
- Todas las respuestas en esta consola deben ser en español.