# Plan de Acción Actualizado (`FrontendTFG` + `ApiBackend`)

## 1. Contexto y decisiones vigentes

- Frontend: `Blazor WebAssembly` en `.NET 10`.
- Autenticación: `JWT + Refresh Token`.
- **No se usan cookies** para autenticación en frontend.
- Arquitectura base migrada y adaptada a `FrontendTFG.*`.
- Roles del sistema:
  - `RRHH`
  - `Director`
  - `Admin`
  - `Colaborador`

---

## 2. Trabajo realizado (completado)

## ? Fase 0 – Base técnica y correcciones iniciales

- [x] Eliminadas dependencias rotas a `DatabaseDTOs` en frontend.
- [x] Creación de DTOs locales en frontend:
  - `DTOs/Auth/LoginDTO.cs`
  - `DTOs/Auth/LoginResponse.cs`
  - `DTOs/Auth/RefreshResponseDTO.cs`
  - `DTOs/Auth/RefreshRequestDTO.cs`
  - `DTOs/User/UserBasicInformation.cs`
- [x] Actualizada interfaz `IAccessTokenService` para incluir refresh token.
- [x] Actualizado `AccessTokenService` para refresh por body (sin cookies).
- [x] Actualizado `ApiService` para flujo JWT real (`login`, `refresh`, `logout`, `me`).
- [x] Actualizado `CustomAuthStateProvider` para:
  - persistir usuario autenticado,
  - restaurar sesión por token,
  - limpiar sesión correctamente.
- [x] Ajustes en `_Imports.razor` para auth/components.
- [x] Build exitoso.

## ? Backend de autenticación alineado

- [x] Corregido `ApiBackend/Endpoints/Security/AuthEndpoints.cs`:
  - Login async limpio (`await`).
  - Refresh recibe `RefreshRequestDTO` en body.
- [x] Creado `Aplicacion/DTOs/Login/RefreshRequestDTO.cs`.
- [x] Actualizado `Aplicacion/DTOs/User/UserBasicInformation.cs` con `RoleUuid`.
- [x] Actualizado `Aplicacion/Services/AuthService.cs` para devolver `RoleUuid` en `/me`.
- [x] Build exitoso.

## ? Fase 1 – Login real funcional

- [x] Configuración completa de `FrontendTFG/Program.cs`:
  - `Blazored.SessionStorage`
  - `AuthorizationCore` con policies (`IsEmployee`, `IsDirector`, `IsHR`, `IsAdmin`)
  - `AuthenticationStateProvider` custom
  - `ApiService`, `AccessTokenService`, `ToastService`
  - `HttpClient` con `ConnectionApi`
- [x] `App.razor` con:
  - `CascadingAuthenticationState`
  - rutas protegidas
  - redirección a login
  - `ToastContainer`
- [x] Implementación de:
  - `Pages/Login.razor`
  - `Pages/Dashboard.razor`
  - `Pages/Index.razor` (redirección inicial)
  - `RedirectToLogin.razor`
- [x] Login/logout/refresh funcionando con JWT real.
- [x] Build exitoso.

## ? Fase 2 – Navegación base por roles (avance actual)

- [x] `Layout/NavMenu.razor` alineado a roles.
- [x] `Layout/MainLayout.razor` con topbar y cierre de sesión.
- [x] Ajustes visuales en:
  - `Layout/MainLayout.razor.css`
  - `Layout/NavMenu.razor.css`
- [x] Mejora UX móvil:
  - menú colapsa al seleccionar opción,
  - mejor estado activo/hover.
- [x] Creación de páginas placeholder por módulo:
  - Colaborador: `MisSolicitudes`, `MisColillas`, `Asistencia`
  - Director: `Aprobaciones`
  - RRHH/Admin: `Nomina`, `Aguinaldo`, `Liquidacion`, `Mantenimientos`, `Reportes`, `Seguridad`
  - Compartida: `Notificaciones`
- [x] Restricciones por política/roles aplicadas en páginas.
- [x] Build exitoso.

## ? Fase 3 – `Mis Solicitudes` (Colaborador) con backend real

- [x] Integrar `GET /api/leave-requests/mine`.
- [x] Usar `DataTable` con filtros (tipo, estado, fechas).
- [x] Crear modal `Nueva Solicitud`.
- [x] Integrar creación por tipo de solicitud.
- [x] Integrar eliminación para solicitudes pendientes.
- [x] Manejo de carga y errores with `ToastService`.
- [x] Validación frontend de cutoff de 24 horas antes del cierre de período.
- [x] Confirmación visual antes de eliminar solicitudes.

---

## 3. Estado actual

- Estado global: **estable** para continuar.
- Bloqueadores de compilación: **ninguno**.
- Base de auth + navegación por roles: **lista**.

---

## 4. Plan de ejecución desde este punto

## ?? Fase 4 – `Aprobaciones` (Director) con backend real

- [x] Integrar pendientes/historial desde backend.
- [x] Aprobar/Rechazar con modales.
- [x] Refrescar estado en UI tras acciones.
- [x] Agregar endpoints backend para bandejas de aprobación del director:
  - `GET /api/leave-requests/pending`
  - `GET /api/leave-requests/history`

## ?? Fase 5 – `Mis Colillas`

- [x] Integrar listado real de colillas.
- [x] Integrar descarga PDF de colilla (generado en backend con servicio genérico de PDFs).
- [x] Mejorar diseño del PDF (encabezado corporativo, datos de colaborador/período, tablas de ingresos/deducciones y formato CRC).
- [x] Modal de desglose.
- [x] Agregar endpoints backend para colillas del colaborador autenticado:
  - `GET /api/payslips/mine`
  - `GET /api/payslips/mine/{uuid}/detail`
  - `GET /api/payslips/mine/{uuid}/download`

## ?? Fase 6 – `Asistencia`

- [x] Integrar endpoints de asistencia.
- [x] Mostrar estado diario + historial.
- [x] Endpoints backend actualizados para colaborador autenticado:
  - `POST /api/attendance/check-in`
  - `POST /api/attendance/check-out`
  - `GET /api/attendance/mine`
- [x] Soporte para Director: marcar check-in/check-out de colaboradores de su área.
- [x] Endpoints backend para asistencia de equipo del Director:
  - `GET /api/attendance/team/today`
  - `POST /api/attendance/team/{employeeUuid}/check-in`
  - `POST /api/attendance/team/{employeeUuid}/check-out`
- [x] Pantalla frontend Director: `/asistencia-equipo`

## ?? Fase 7 – `Notificaciones`

- [x] Crear `NotificationService`.
- [x] Campana en topbar con contador.
- [x] Página completa con leído/no leído.
- [x] Feed backend por rol:
  - `GET /api/notifications/feed`
- [x] Estado leído persistido en `localStorage` por usuario.

## ?? Fase 8 – RRHH/Admin funcional

### ? Fase 8.1 – Base RRHH/Admin + contratos mínimos
- [x] `Nómina`: integración base con listados de calendarios, períodos y corridas.
- [x] `Aguinaldo`: consulta base por año usando compañía del usuario autenticado.
- [x] `Liquidación`: formulario base para registrar terminación + resultado calculado.
- [x] `Mantenimientos`: carga de catálogos clave (deducciones, ingresos, departamentos, roles).
- [x] `Reportes`: validación de contratos de endpoints críticos por módulo.
- [x] `Seguridad`: listado base de cuentas y roles.
- [x] Endpoints backend agregados para facilitar fase base sin requerir parámetros manuales sensibles.

### ?? Fase 8.2 en adelante
- [x] `8.2 - Nómina`: selección de período, consulta de corridas por período y ejecución de planilla.
- [x] `8.3 - Aguinaldo`: flujo completo (cálculo + pago + filtros avanzados).
- [x] `8.4 - Liquidación`: historial/consulta ampliada y validaciones de negocio.
- [ ] `8.5 - Mantenimientos`: CRUD completo por catálogo.
- [ ] `8.6 - Reportes`: paneles detallados + exportables.
- [ ] `8.7 - Seguridad`: acciones de administración (activar/desactivar, gestión ampliada de roles).

---

## 5. Recomendaciones técnicas pendientes (backend)

- [ ] Evaluar mejora en `logout` para revocación robusta (además de claim `RefreshToken`).
- [ ] Confirmar contratos finales de endpoints para solicitudes/aprobaciones/colillas.
- [ ] Mantener `RoleUuid` en `/me` como contrato obligatorio.

---

## 6. Criterios de avance

Se considera lista la base para pasar a implementación de módulos cuando:

- [x] Backend y frontend compilan.
- [x] Login/logout/refresh funcionan sin cookies.
- [x] Navegación por roles funciona.
- [ ] Primer módulo de negocio funcional completo (`Mis Solicitudes`).

---

## 7. Próximo paso recomendado inmediato

Iniciar **Fase 8** enfocada en módulos funcionales de RRHH/Admin (`Nómina`, `Aguinaldo`, `Liquidación`, `Mantenimientos`, `Reportes`, `Seguridad`).
