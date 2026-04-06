import type { UsoRecursosServidor, ConsultaLenta } from '../interfaces/Kpis';

const API_URL = 'https://localhost:7135/api/Kpi';

export const kpiService = {
    async getUsoRecursos(): Promise<UsoRecursosServidor> {
        const response = await fetch(`${API_URL}/UsoRecursos`);
        if (!response.ok) throw new Error('Error en Recursos');
        const resultado = await response.json();
        return resultado.datos; 
    },

    async getConsultasLentas(): Promise<ConsultaLenta[]> {
        const response = await fetch(`${API_URL}/RendimientoConsultas`);
        if (!response.ok) throw new Error('Error en Consultas');
        const resultado = await response.json();
        return resultado.datos;
    }
};