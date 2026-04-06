// En src/interfaces/Kpis.ts

export interface UsoRecursosServidor {
  usoDeCpuDelServidor: number; // Corresponde al 'int' de C#
  usoDeMemoriaMB: number;      // Corresponde al 'long' de C#
  pageLifeExpectancy: number;  // <-- ESTE ES EL QUE DEBES AÑADIR
}

export interface ConsultaLenta {
  query_text: string;
  execution_count: number;
  total_worker_time: number;
  total_elapsed_time: number;
  last_execution_time: string;
}