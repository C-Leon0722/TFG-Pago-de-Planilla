-- Script de Validación y Limpieza de Roles
-- Este script asegura que solo existan los 4 roles autorizados en el sistema

USE [TFGDb];
GO

-- =========================================
-- PASO 1: Verificar roles existentes
-- =========================================
PRINT '=== Roles actuales en el sistema ===';
SELECT 
    Uuid,
    Name,
    Level,
    Status,
    CreatedAt
FROM [Role]
WHERE DeletedAt IS NULL
ORDER BY Level;
GO

-- =========================================
-- PASO 2: Roles que NO son los autorizados
-- =========================================
PRINT '';
PRINT '=== Roles NO autorizados (si existen) ===';
SELECT 
    Uuid,
    Name,
    Level
FROM [Role]
WHERE DeletedAt IS NULL
AND Name NOT IN ('Admin', 'RRHH', 'Director de Departamento', 'Colaborador')
AND Uuid NOT IN (
    '019B6CCB-71F7-7CD3-9FF7-8A77B68682E7',  -- Admin
    '019B6CD2-D134-765F-BE73-0102B05D4686',  -- RRHH
    '019B6CCB-2AE4-79FE-AFBF-7EDD58A906CD',  -- Director de Departamento
    '019B6CD4-8D9B-7909-8343-E435B624624C'   -- Colaborador
);
GO

-- =========================================
-- PASO 3: LIMPIEZA (OPCIONAL - COMENTADO)
-- =========================================
-- ⚠️ ADVERTENCIA: Esto eliminará roles no autorizados
-- ⚠️ Solo descomentar si estás seguro

/*
BEGIN TRANSACTION;

-- Marcar roles no autorizados como eliminados
UPDATE [Role]
SET 
    DeletedAt = GETUTCDATE(),
    DeletedBy = 'SYSTEM_CLEANUP',
    Status = 'DELETED'
WHERE DeletedAt IS NULL
AND Name NOT IN ('Admin', 'RRHH', 'Director de Departamento', 'Colaborador')
AND Uuid NOT IN (
    '019B6CCB-71F7-7CD3-9FF7-8A77B68682E7',
    '019B6CD2-D134-765F-BE73-0102B05D4686',
    '019B6CCB-2AE4-79FE-AFBF-7EDD58A906CD',
    '019B6CD4-8D9B-7909-8343-E435B624624C'
);

PRINT 'Roles eliminados: ' + CAST(@@ROWCOUNT AS VARCHAR);

COMMIT TRANSACTION;
*/

-- =========================================
-- PASO 4: Insertar/Actualizar roles autorizados
-- =========================================
PRINT '';
PRINT '=== Asegurando que existan los 4 roles autorizados ===';

-- Admin (Level 0)
IF NOT EXISTS (SELECT 1 FROM [Role] WHERE Uuid = '019B6CCB-71F7-7CD3-9FF7-8A77B68682E7')
BEGIN
    INSERT INTO [Role] (Uuid, Name, Level, Status, CreatedAt)
    VALUES ('019B6CCB-71F7-7CD3-9FF7-8A77B68682E7', 'Admin', 0, 'ACTIVE', GETUTCDATE());
    PRINT '✓ Rol Admin creado';
END
ELSE
BEGIN
    UPDATE [Role]
    SET Name = 'Admin', Level = 0, Status = 'ACTIVE', DeletedAt = NULL, DeletedBy = NULL
    WHERE Uuid = '019B6CCB-71F7-7CD3-9FF7-8A77B68682E7';
    PRINT '✓ Rol Admin verificado/actualizado';
END

-- RRHH (Level 1)
IF NOT EXISTS (SELECT 1 FROM [Role] WHERE Uuid = '019B6CD2-D134-765F-BE73-0102B05D4686')
BEGIN
    INSERT INTO [Role] (Uuid, Name, Level, Status, CreatedAt)
    VALUES ('019B6CD2-D134-765F-BE73-0102B05D4686', 'RRHH', 1, 'ACTIVE', GETUTCDATE());
    PRINT '✓ Rol RRHH creado';
END
ELSE
BEGIN
    UPDATE [Role]
    SET Name = 'RRHH', Level = 1, Status = 'ACTIVE', DeletedAt = NULL, DeletedBy = NULL
    WHERE Uuid = '019B6CD2-D134-765F-BE73-0102B05D4686';
    PRINT '✓ Rol RRHH verificado/actualizado';
END

-- Director de Departamento (Level 2)
IF NOT EXISTS (SELECT 1 FROM [Role] WHERE Uuid = '019B6CCB-2AE4-79FE-AFBF-7EDD58A906CD')
BEGIN
    INSERT INTO [Role] (Uuid, Name, Level, Status, CreatedAt)
    VALUES ('019B6CCB-2AE4-79FE-AFBF-7EDD58A906CD', 'Director de Departamento', 2, 'ACTIVE', GETUTCDATE());
    PRINT '✓ Rol Director de Departamento creado';
END
ELSE
BEGIN
    UPDATE [Role]
    SET Name = 'Director de Departamento', Level = 2, Status = 'ACTIVE', DeletedAt = NULL, DeletedBy = NULL
    WHERE Uuid = '019B6CCB-2AE4-79FE-AFBF-7EDD58A906CD';
    PRINT '✓ Rol Director de Departamento verificado/actualizado';
END

-- Colaborador (Level 3)
IF NOT EXISTS (SELECT 1 FROM [Role] WHERE Uuid = '019B6CD4-8D9B-7909-8343-E435B624624C')
BEGIN
    INSERT INTO [Role] (Uuid, Name, Level, Status, CreatedAt)
    VALUES ('019B6CD4-8D9B-7909-8343-E435B624624C', 'Colaborador', 3, 'ACTIVE', GETUTCDATE());
    PRINT '✓ Rol Colaborador creado';
END
ELSE
BEGIN
    UPDATE [Role]
    SET Name = 'Colaborador', Level = 3, Status = 'ACTIVE', DeletedAt = NULL, DeletedBy = NULL
    WHERE Uuid = '019B6CD4-8D9B-7909-8343-E435B624624C';
    PRINT '✓ Rol Colaborador verificado/actualizado';
END

GO

PRINT '';
PRINT '=== Paso 5: Verificación final ===';

DECLARE @TotalRoles INT;
DECLARE @RolesAutorizados INT;

SELECT @TotalRoles = COUNT(*) FROM [Role] WHERE DeletedAt IS NULL;
SELECT @RolesAutorizados = COUNT(*) 
FROM [Role] 
WHERE DeletedAt IS NULL 
AND Uuid IN (
    '019B6CCB-71F7-7CD3-9FF7-8A77B68682E7',
    '019B6CD2-D134-765F-BE73-0102B05D4686',
    '019B6CCB-2AE4-79FE-AFBF-7EDD58A906CD',
    '019B6CD4-8D9B-7909-8343-E435B624624C'
);

IF @TotalRoles = 4 AND @RolesAutorizados = 4
    PRINT '✅ VALIDACIÓN EXITOSA: Exactamente 4 roles autorizados en el sistema';
ELSE
    PRINT '❌ ADVERTENCIA: Se encontraron ' + CAST(@TotalRoles AS VARCHAR) + ' roles totales, pero solo ' + CAST(@RolesAutorizados AS VARCHAR) + ' son autorizados';

-- Mostrar roles finales
SELECT 
    Uuid,
    Name,
    Level,
    Status,
    CASE 
        WHEN Uuid IN (
            '019B6CCB-71F7-7CD3-9FF7-8A77B68682E7',
            '019B6CD2-D134-765F-BE73-0102B05D4686',
            '019B6CCB-2AE4-79FE-AFBF-7EDD58A906CD',
            '019B6CD4-8D9B-7909-8343-E435B624624C'
        ) THEN '✅ Autorizado'
        ELSE '❌ NO autorizado'
    END AS Validacion
FROM [Role]
WHERE DeletedAt IS NULL
ORDER BY Level;

PRINT '';
PRINT '=== Cuentas de usuarios ===';
SELECT 
    p.Email,
    p.FirstName + ' ' + p.LastName AS NombreCompleto,
    r.Name AS Rol,
    r.Level AS Nivel
FROM [Account] AS a
INNER JOIN [Person] AS p ON a.PersonUuid = p.Uuid
INNER JOIN [Role] AS r ON a.RoleUuid = r.Uuid
WHERE a.DeletedAt IS NULL
ORDER BY r.Level;
GO
