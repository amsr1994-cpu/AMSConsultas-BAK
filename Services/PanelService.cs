using ALOControlEstadistica.Models;
using System.Data;
using Dapper;

namespace ALOControlEstadistica.Services {
    public class PanelService : IPanelService {
        private readonly IDbConnection _db;

        public PanelService(IDbConnection db) {
            _db = db;
        }

        // ==========================================
        // 🏢 SECCIÓN DE EMPRESAS (Mantenida intacta)
        // ==========================================

        public async Task<IEnumerable<object>> ObtenerListaEmpresasPaginadaAsync(int pagina, int registrosPorPagina) {
            int skip = (pagina - 1) * registrosPorPagina;
            string sql = @"
        SELECT 
            emp.Id AS id, 
            emp.Nombre AS nombre, 
            emp.NIF AS nif, 
            emp.RazonSocial AS razonSocial,
            ee.Estado AS estado, 
            ee.FechaInicio AS inicio, 
            ee.FechaCaducidad AS caducidad,
            ee.FechaCreacion AS fechaCreacion
        FROM dbo.Empresas emp
        OUTER APPLY (
            SELECT TOP 1 
                Estado, 
                FechaInicio, 
                FechaCaducidad, 
                FechaCreacion
            FROM dbo.EstadosEmpresa
            WHERE Id_Empresa = emp.Id
            ORDER BY FechaCreacion DESC
        ) ee
        ORDER BY emp.Nombre ASC
        OFFSET @skip ROWS FETCH NEXT @registros ROWS ONLY";

            return await _db.QueryAsync<object>(sql, new { skip, registros = registrosPorPagina }, commandTimeout: 60);
        }

        public async Task<IEnumerable<object>> ObtenerDistribucionEstadosAsync() {
            string sql = @"
        SELECT 
            Estado AS EstadoNombre, 
            COUNT(*) AS Cantidad
        FROM (
            SELECT Estado, 
                   ROW_NUMBER() OVER (PARTITION BY Id_Empresa ORDER BY FechaCreacion DESC) as rn
            FROM dbo.EstadosEmpresa
        ) t
        WHERE rn = 1
        GROUP BY Estado";

            return await _db.QueryAsync<object>(sql);
        }

        public async Task<object> ObtenerKpisTemporalesAsync() {
            // 🟢 CÓDIGO AUDITADO: Filtramos el origen exacto del alta para evitar duplicados por estados
            string sql = @"
        WITH BornThisYear AS (
            SELECT 
                Id_Empresa,
                MIN(FechaCreacion) AS FechaAltaReal
            FROM dbo.EstadosEmpresa
            GROUP BY Id_Empresa
        )
        SELECT 
            SUM(CASE WHEN CAST(FechaAltaReal AS DATE) = CAST(GETDATE() AS DATE) THEN 1 ELSE 0 END) AS hoy,
            SUM(CASE WHEN DATEPART(WEEK, FechaAltaReal) = DATEPART(WEEK, GETDATE()) AND YEAR(FechaAltaReal) = YEAR(GETDATE()) THEN 1 ELSE 0 END) AS estaSemana,
            SUM(CASE WHEN DATEPART(WEEK, FechaAltaReal) = DATEPART(WEEK, GETDATE()) - 1 AND YEAR(FechaAltaReal) = YEAR(GETDATE()) THEN 1 ELSE 0 END) AS semanaPasada,
            SUM(CASE WHEN MONTH(FechaAltaReal) = MONTH(GETDATE()) AND YEAR(FechaAltaReal) = YEAR(GETDATE()) THEN 1 ELSE 0 END) AS esteMes,
            SUM(CASE WHEN MONTH(FechaAltaReal) = MONTH(DATEADD(MONTH, -1, GETDATE())) AND YEAR(FechaAltaReal) = YEAR(DATEADD(MONTH, -1, GETDATE())) THEN 1 ELSE 0 END) AS mesAnterior,
            SUM(CASE WHEN YEAR(FechaAltaReal) = YEAR(GETDATE()) THEN 1 ELSE 0 END) AS esteAno
        FROM BornThisYear";

            return await _db.QueryFirstOrDefaultAsync<object>(sql);
        }

        public async Task<object> ObtenerResumenEstadosAsync() {
            string sql = "SELECT Estado, COUNT(*) as Total FROM dbo.EstadosEmpresa GROUP BY Estado";
            return await _db.QueryAsync<object>(sql);
        }

        // ==========================================
        // 👤 SECCIÓN DE USUARIOS (Nuevos métodos Dapper)
        // ==========================================

        // 5. Listado de usuarios con paginación usando OFFSET/FETCH y mapeo de booleanos
        public async Task<object> ObtenerListaUsuariosPaginadaAsync(int pagina, int size) {
            int skip = (pagina - 1) * size;

            // Contamos el total en una consulta ligera
            string sqlCount = "SELECT COUNT(*) FROM [Usuarios]";
            int totalCount = await _db.ExecuteScalarAsync<int>(sqlCount);

            // Traemos los campos mapeados más la auditoría de seguridad integrada de webpages_Membership
            string sqlData = @"
        SELECT 
            u.[Usuario] as usuario,
            u.[Nombre] as nombre,
            u.[Apellidos] as apellidos,
            u.[EMail] as email,
            u.[FechaCreacion] as fechaCreacion,
            
            -- Subconsulta para contar empresas
            (SELECT COUNT(*) 
             FROM [dbo].[EmpresasUsuarios] eu 
             WHERE eu.[Id_Usuario] = u.[Id]) as numEmpresas,
            
            CAST(ISNULL(u.[Confirmado], 0) AS BIT) as confirmado,
            CAST(ISNULL(u.[Desactivar], 0) AS BIT) as desactivado,
            CAST(0 AS BIT) as borrado,

            -- 🟢 NUEVOS CAMPOS DE AUDITORÍA INTEGRADOS DIRECTAMENTE
            ISNULL(m.[PasswordFailuresSinceLastSuccess], 0) as intentosFallidos,
            m.[LastPasswordFailureDate] as ultimoFallo,
            m.[PasswordChangedDate] as passwordChangedDate

        FROM [dbo].[Usuarios] u
        -- 💡 Cruzamos limpiamente el alias String/Varchar con el UserId Entero
        LEFT JOIN [dbo].[webpages_Membership] m ON TRY_CAST(RTRIM(u.[Usuario]) AS INT) = m.[UserId]
        
        ORDER BY u.[FechaCreacion] DESC
        OFFSET @skip ROWS FETCH NEXT @size ROWS ONLY";

            var items = await _db.QueryAsync<object>(sqlData, new { skip, size });

            // Devolvemos el formato exacto de objeto que espera tu Front (con PascalCase/camelCase unificado)
            return new { Items = items, TotalCount = totalCount };
        }

        // 6. Conteo de los 4 estados para el gráfico de Dónut de usuarios
        public async Task<object> ObtenerDistribucionUsuariosEstadosAsync() {
            string sql = @"
                SELECT 
                    SUM(CASE WHEN [Desactivar] = 1 THEN 1 ELSE 0 END) as Desactivados,
                    SUM(CASE WHEN ([Desactivar] = 0 OR [Desactivar] IS NULL) AND [Confirmado] = 1 THEN 1 ELSE 0 END) as Confirmados,
                    SUM(CASE WHEN ([Desactivar] = 0 OR [Desactivar] IS NULL) AND ([Confirmado] = 0 OR [Confirmado] IS NULL) THEN 1 ELSE 0 END) as NoConfirmados
                FROM [Usuarios]";

            var counts = await _db.QueryFirstOrDefaultAsync<dynamic>(sql);

            int desact = counts?.Desactivados ?? 0;
            int conf = counts?.Confirmados ?? 0;
            int noConf = counts?.NoConfirmados ?? 0;

            // Retornamos la estructura con los literales de texto para que Vue dibuje el dónut de 4 porciones
            return new List<object>
            {
                new { EstadoNombre = "Confirmado", Cantidad = conf },
                new { EstadoNombre = "No Confirmado", Cantidad = noConf },
                new { EstadoNombre = "Borrado", Cantidad = 0 }, // Integrado con 0 para mantener la simetría exigida
                new { EstadoNombre = "Desactivado", Cantidad = desact }
            };
        }

        public async Task<object> ObtenerKpisUsuariosTemporalesAsync() {
            string sql = @"
        SELECT 
            SUM(CASE WHEN CAST([FechaCreacion] AS DATE) = CAST(GETDATE() AS DATE) THEN 1 ELSE 0 END) AS hoy,
            SUM(CASE WHEN DATEPART(WEEK, [FechaCreacion]) = DATEPART(WEEK, GETDATE()) AND YEAR([FechaCreacion]) = YEAR(GETDATE()) THEN 1 ELSE 0 END) AS estaSemana,
            SUM(CASE WHEN DATEPART(WEEK, [FechaCreacion]) = DATEPART(WEEK, GETDATE()) - 1 AND YEAR([FechaCreacion]) = YEAR(GETDATE()) THEN 1 ELSE 0 END) AS semanaPasada,
            SUM(CASE WHEN MONTH([FechaCreacion]) = MONTH(GETDATE()) AND YEAR([FechaCreacion]) = YEAR(GETDATE()) THEN 1 ELSE 0 END) AS esteMes,
            SUM(CASE WHEN MONTH([FechaCreacion]) = MONTH(DATEADD(MONTH, -1, GETDATE())) AND YEAR([FechaCreacion]) = YEAR(DATEADD(MONTH, -1, GETDATE())) THEN 1 ELSE 0 END) AS mesAnterior,
            SUM(CASE WHEN YEAR([FechaCreacion]) = YEAR(GETDATE()) THEN 1 ELSE 0 END) AS esteAno
        FROM [Usuarios]";

            return await _db.QueryFirstOrDefaultAsync<object>(sql);
        }

        public async Task<object> ObtenerSeguridadUsuarioAsync(string aliasUsuario) {
            // 🟢 Cruce real verificado por SQL: Membership se une con el número del alias de usuario
            string sql = @"
        SELECT 
            m.[LastPasswordFailureDate] as lastPasswordFailureDate,
            ISNULL(m.[PasswordFailuresSinceLastSuccess], 0) as passwordFailuresSinceLastSuccess,
            m.[PasswordChangedDate] as passwordChangedDate
        FROM [dbo].[Usuarios] u
        LEFT JOIN [AMSYSTEMRegistroCloud].[dbo].[webpages_Membership] m 
            ON m.[UserId] = TRY_CAST(RTRIM(u.[Usuario]) AS INT)
        WHERE RTRIM(u.[Usuario]) = RTRIM(@aliasUsuario)";

            return await _db.QueryFirstOrDefaultAsync<object>(sql, new { aliasUsuario = aliasUsuario?.Trim() });
        }

        public async Task<IEnumerable<object>> ObtenerTopUsuariosFallosAsync() {
            string sql = @"
        SELECT TOP 20
            u.[Usuario] as usuario,
            u.[Nombre] + ' ' + ISNULL(u.[Apellidos], '') as nombreCompleto,
            u.[EMail] as email,
            m.[PasswordFailuresSinceLastSuccess] as intentosFallidos,
            m.[LastPasswordFailureDate] as ultimoFallo
        FROM [dbo].[webpages_Membership] m
        INNER JOIN [dbo].[Usuarios] u ON TRY_CAST(RTRIM(u.[Usuario]) AS INT) = m.[UserId]
        WHERE m.[PasswordFailuresSinceLastSuccess] > 0
        ORDER BY m.[PasswordFailuresSinceLastSuccess] DESC, m.[LastPasswordFailureDate] DESC";

            return await _db.QueryAsync<object>(sql);
        }
    }
}