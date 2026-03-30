-- Origen: {Origen} | Destino: {Destino}
-- Este script extrae los datos básicos de los residentes y los prepara para la Gestora

-- 1. Usamos el contexto del origen para la lectura
USE [{Origen}];
GO

-- Si este script es para INSERTAR en el destino, descomenta la siguiente línea:
-- INSERT INTO {Destino}.dbo.Residentes (Columnas...) 

SELECT
    DNI AS 'Nif',
    NombreCorto AS 'Nombre',
    Apellido1 AS 'Apellido1',
    Apellido2 AS 'Apellido2',
    FechaNacimiento AS 'FechaNacimiento',
    CASE 
        WHEN Sexo = 'Mujer' THEN 'M' 
        WHEN Sexo = 'Hombre' THEN 'H'
    END AS 'Genero',
    CASE 
        WHEN EstadoCivil = 'Soltero/a' THEN 'S' 
        WHEN EstadoCivil = 'Viudo/a' THEN 'V'
        WHEN EstadoCivil = 'Casado/a' THEN 'C'
        WHEN EstadoCivil = 'Divorciado/a' THEN 'D'
        ELSE 'O'
    END AS 'EstadoCivil',
    CASE 
        WHEN Baja = 1 THEN 5 ELSE 1
    END AS 'SituacionActual',
    FechaIngreso as 'FechaIngreso',
    NumeroSeguridadSocial AS 'NumeroSeguridadSocial',
    DecesosCompania AS 'CompaniaDeDecesos',
    DecesosNumeroPoliza AS 'NumeroDePoliza',
    FechaBaja AS 'FechaBaja',
    1 AS 'TipoEstancia',
    CASE 
        WHEN cp.CaracterPlaza = 'Privada' THEN 2
        WHEN cp.CaracterPlaza = 'Concertada' THEN 1
        WHEN cp.CaracterPlaza = 'Vinculada' THEN 3
    END AS 'CaracterPlaza',
    Observaciones AS 'Observaciones',
    1 AS 'Activo'
FROM {Origen}.dbo.Residentes r
LEFT JOIN {Origen}.dbo.CaracterPlazas cp ON cp.IDCaracterPlaza = r.IDCaracterPlaza;

-- 2. Informamos a la aplicación del número de registros encontrados/procesados
SELECT @@ROWCOUNT AS FilasAfectadas;