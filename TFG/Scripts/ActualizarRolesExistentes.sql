-- Script URGENTE: Actualizar Roles Existentes en Base de Datos
-- Este script corrige los roles que ya existen con nombres o UUIDs incorrectos

USE [TFGDb];
GO

BEGIN TRANSACTION;

PRINT '=== Paso 1: Verificar roles ANTES de la actualización ===';
SELECT Uuid, Name, Level, Status
FROM [Role]
WHERE DeletedAt IS NULL
ORDER BY Level;

PRINT '';
PRINT '=== Paso 2: Eliminar roles con nombres o UUIDs incorrectos ===';

-- Eliminar roles que NO sean los 4 oficiales
DELETE FROM [Role]
WHERE DeletedAt IS NULL
AND Uuid NOT IN (
    '019B6CCB-71F7-7CD3-9FF7-8A77B68682E7',  -- Admin
    '019B6CD2-D134-765F-BE73-0102B05D4686',  -- RRHH
    '019B6CCB-2AE4-79FE-AFBF-7EDD58A906CD',  -- Director de Departamento
    '019B6CD4-8D9B-7909-8343-E435B624624C'   -- Colaborador
);
PRINT 'Roles incorrectos eliminados: ' + CAST(@@ROWCOUNT AS VARCHAR);

PRINT '';
PRINT '=== Paso 3: Actualizar/Insertar roles correctos ===';

-- Admin (Level 0)
IF EXISTS (SELECT 1 FROM [Role] WHERE Uuid = '019B6CCB-71F7-7CD3-9FF7-8A77B68682E7')
BEGIN
    UPDATE [Role]
    SET Name = 'Admin', Level = 0, Status = 'ACTIVE', DeletedAt = NULL
    WHERE Uuid = '019B6CCB-71F7-7CD3-9FF7-8A77B68682E7';
    PRINT '✓ Rol Admin actualizado';
END
ELSE
BEGIN
    INSERT INTO [Role] (Uuid, Name, Level, Status, CreatedAt)
    VALUES ('019B6CCB-71F7-7CD3-9FF7-8A77B68682E7', 'Admin', 0, 'ACTIVE', GETUTCDATE());
    PRINT '✓ Rol Admin creado';
END

-- RRHH (Level 1)
IF EXISTS (SELECT 1 FROM [Role] WHERE Uuid = '019B6CD2-D134-765F-BE73-0102B05D4686')
BEGIN
    UPDATE [Role]
    SET Name = 'RRHH', Level = 1, Status = 'ACTIVE', DeletedAt = NULL
    WHERE Uuid = '019B6CD2-D134-765F-BE73-0102B05D4686';
    PRINT '✓ Rol RRHH actualizado';
END
ELSE
BEGIN
    INSERT INTO [Role] (Uuid, Name, Level, Status, CreatedAt)
    VALUES ('019B6CD2-D134-765F-BE73-0102B05D4686', 'RRHH', 1, 'ACTIVE', GETUTCDATE());
    PRINT '✓ Rol RRHH creado';
END

-- Director de Departamento (Level 2)
IF EXISTS (SELECT 1 FROM [Role] WHERE Uuid = '019B6CCB-2AE4-79FE-AFBF-7EDD58A906CD')
BEGIN
    UPDATE [Role]
    SET Name = 'Director de Departamento', Level = 2, Status = 'ACTIVE', DeletedAt = NULL
    WHERE Uuid = '019B6CCB-2AE4-79FE-AFBF-7EDD58A906CD';
    PRINT '✓ Rol Director de Departamento actualizado';
END
ELSE
BEGIN
    INSERT INTO [Role] (Uuid, Name, Level, Status, CreatedAt)
    VALUES ('019B6CCB-2AE4-79FE-AFBF-7EDD58A906CD', 'Director de Departamento', 2, 'ACTIVE', GETUTCDATE());
    PRINT '✓ Rol Director de Departamento creado';
END

-- Colaborador (Level 3)
IF EXISTS (SELECT 1 FROM [Role] WHERE Uuid = '019B6CD4-8D9B-7909-8343-E435B624624C')
BEGIN
    UPDATE [Role]
    SET Name = 'Colaborador', Level = 3, Status = 'ACTIVE', DeletedAt = NULL
    WHERE Uuid = '019B6CD4-8D9B-7909-8343-E435B624624C';
    PRINT '✓ Rol Colaborador actualizado';
END
ELSE
BEGIN
    INSERT INTO [Role] (Uuid, Name, Level, Status, CreatedAt)
    VALUES ('019B6CD4-8D9B-7909-8343-E435B624624C', 'Colaborador', 3, 'ACTIVE', GETUTCDATE());
    PRINT '✓ Rol Colaborador creado';
END

PRINT '';
PRINT '=== Paso 4: Verificar roles DESPUÉS de la actualización ===';
SELECT Uuid, Name, Level, Status
FROM [Role]
WHERE DeletedAt IS NULL
ORDER BY Level;

PRINT '';
PRINT '=== Paso 5: Verificar cuentas de usuarios ===';
SELECT 
    p.Email,
    p.FirstName + ' ' + p.LastName AS NombreCompleto,
    r.Name AS Rol,
    r.Level AS Nivel,
    r.Uuid AS RoleUuid
FROM [Account] AS a
INNER JOIN [Person] AS p ON a.PersonUuid = p.Uuid
INNER JOIN [Role] AS r ON a.RoleUuid = r.Uuid
WHERE a.DeletedAt IS NULL
ORDER BY r.Level;

PRINT '';
PRINT '⚠️ REVISA LOS RESULTADOS ARRIBA';
PRINT '✅ Si todo es correcto, ejecuta: COMMIT TRANSACTION;';
PRINT '❌ Si algo está mal, ejecuta: ROLLBACK TRANSACTION;';

-- Descomentar la línea que necesites:
COMMIT TRANSACTION;
-- ROLLBACK TRANSACTION;

GO

PRINT '';
PRINT '====================================';
PRINT '✅ ROLES ACTUALIZADOS CORRECTAMENTE';
PRINT '====================================';
PRINT '';
PRINT 'Ahora debes:';
PRINT '1. Detener el backend (Ctrl+C)';
PRINT '2. Cerrar todos los navegadores';
PRINT '3. Iniciar el backend nuevamente';
PRINT '4. Abrir navegador en modo incógnito';
PRINT '5. Iniciar sesión nuevamente';
GO
