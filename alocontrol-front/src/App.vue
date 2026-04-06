<template>
  <div :class="['app-container', isDarkMode ? 'dark-theme' : 'light-theme']">
    
    <header class="top-header">
      <div class="header-left">
        <img src="./assets/logo_amsystem.png" alt="Logo" class="main-logo" />
      </div>
      <div class="header-center">
        <h1>{{ isDarkMode ? 'Estadísticas Empresas' : 'Estadísticas BD' }}</h1>
      </div>
      <div class="header-right">
        <button @click="isDarkMode = !isDarkMode" class="theme-btn">
          {{ isDarkMode ? '☀️ Claro' : '🌙 Oscuro' }}
        </button>
      </div>
    </header>

    <div class="main-layout">
      <aside :class="['sidebar', isCollapsed ? 'collapsed' : 'expanded']">
        <button @click="isCollapsed = !isCollapsed" class="toggle-btn">
          {{ isCollapsed ? '▶' : '◀' }}
        </button>
        <nav class="nav-links">
          <div class="nav-item active">
            <span class="icon">📊</span>
            <span v-if="!isCollapsed">Dashboard</span>
          </div>
        </nav>
      </aside>

      <main class="main-content">
       <div class="workspace-grid dynamic-layout">
  <div v-for="([key, value], index) in Object.entries(recursos || {})" 
       :key="key" 
       class="graph-card">
    
    <h2 class="card-label">{{ formatLabel(key) }}</h2>
    
    <div class="big-number" :style="{ color: getDynamicColor(key, value) }">
      {{ value }}{{ getUnit(key) }}
    </div>
  </div>
  
  <div v-if="!recursos" class="loading">Conectando con SQL Server...</div>
</div>

        <section class="table-section">
          <h2>Top Consultas más Lentas</h2>
          <div class="table-container">
            <table v-if="consultas && consultas.length > 0">
              <thead>
                <tr>
                  <th>Query</th>
                  <th>Ejecuciones</th>
                  <th>Tiempo (s)</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="(q, index) in consultas" :key="index">
                  <td class="sql-text">
                    <code>{{ q.query_text ? (q.query_text.length > 50 ? q.query_text.substring(0, 50) + '...' : q.query_text) : 'Sin datos' }}</code>
                  </td>
                  <td>{{ q.execution_count }}</td>
                  <td>{{ q.total_elapsed_time ? (q.total_elapsed_time / 1000000).toFixed(2) : '0.00' }}</td>
                </tr>
              </tbody>
            </table>
            <div v-else class="loading">Esperando respuesta de SQL Server...</div>
          </div>
        </section>
      </main>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue';
import type { UsoRecursosServidor, ConsultaLenta } from './interfaces/Kpis';
// CORRECCIÓN: Sin espacios en la ruta
import { kpiService } from './services/KpiService'; 

const isDarkMode = ref(false);
const isCollapsed = ref(false);
const recursos = ref<UsoRecursosServidor | null>(null);
const consultas = ref<ConsultaLenta[]>([]);

// --- FUNCIONES DINÁMICAS QUE ARREGLAN LOS ERRORES ---

// 1. Formatea los nombres de la DTO (ej: usoDeCpu -> Uso De Cpu)
const formatLabel = (key: string) => {
  return key
    .replace(/([A-Z])/g, ' $1') 
    .replace(/^./, str => str.toUpperCase());
};

// 2. Determina la unidad según el nombre del campo
const getUnit = (key: string) => {
  const k = key.toLowerCase();
  if (k.includes('cpu')) return '%';
  if (k.includes('memoria')) return ' MB';
  if (k.includes('expectancy')) return ' seg';
  return '';
};

// 3. Color dinámico para resaltar el rendimiento
const getDynamicColor = (key: string, val: number) => {
  if (key.toLowerCase().includes('cpu')) {
    if (val > 80) return '#ff4d4d'; // Rojo
    if (val > 50) return '#ffa500'; // Naranja
    return '#2ecc71'; // Verde
  }
  return '#1c2143'; // Color corporativo por defecto
};

onMounted(async () => {
    try {
        const [resRec, resCons] = await Promise.all([
            kpiService.getUsoRecursos(),
            kpiService.getConsultasLentas()
        ]);
        recursos.value = resRec;
        consultas.value = resCons;
    } catch (e) {
        console.error("Error al conectar con el servidor:", e);
    }
});
</script>

<style scoped>
/* ESTILOS SEGÚN TUS MOCKUPS */
.app-container { display: flex; flex-direction: column; height: 100vh; overflow: hidden; font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; }

/* COLORES MODO CLARO */
.light-theme { background-color: #f5fbf9; color: #1c2143; }
.light-theme .top-header, .light-theme .sidebar { background-color: #348ddb; }

/* COLORES MODO OSCURO */
.dark-theme { background-color: #1c2143; color: #ffffff; }
.dark-theme .top-header, .dark-theme .sidebar { background-color: #2f5972; }

.top-header { height: 65px; display: flex; align-items: center; justify-content: space-between; padding: 0 25px; color: white; }
.main-logo { height: 45px; background: white; border-radius: 50%; padding: 5px; }

.main-layout { display: flex; flex: 1; overflow: hidden; }
.sidebar { transition: width 0.3s cubic-bezier(0.4, 0, 0.2, 1); color: white; display: flex; flex-direction: column; }
.expanded { width: 230px; }
.collapsed { width: 70px; }

.toggle-btn { background: rgba(0,0,0,0.15); border: none; color: white; padding: 20px; cursor: pointer; text-align: center; }
.nav-item { padding: 15px 25px; display: flex; gap: 15px; align-items: center; }
.nav-item.active { border-left: 5px solid #5dcad1; background: rgba(255,255,255,0.15); }
.icon { color: #5dcad1; font-size: 1.2rem; }

.main-content { flex: 1; padding: 30px; overflow-y: auto; }
.workspace-grid { display: flex; gap: 25px; margin-bottom: 25px; }
.graph-card { background-color: #a6b6f8; padding: 30px; border-radius: 20px; color: #1c2143; flex: 1; text-align: center; box-shadow: 0 4px 15px rgba(0,0,0,0.1); }
.principal { flex: 2; }
.big-number { font-size: 4.5rem; font-weight: bold; }

.table-section { background: white; padding: 25px; border-radius: 20px; color: #333; box-shadow: 0 4px 15px rgba(0,0,0,0.05); }
.dark-theme .table-section { background: rgba(255,255,255,0.1); color: white; }
table { width: 100%; border-collapse: collapse; margin-top: 15px; }
th { text-align: left; padding: 15px; border-bottom: 3px solid #348ddb; font-weight: bold; }
td { padding: 15px; border-bottom: 1px solid #eee; }
.sql-text code { color: #d63384; font-size: 0.9rem; background: #f8f9fa; padding: 4px 8px; border-radius: 5px; }

.theme-btn { background: white; border: none; padding: 10px 20px; border-radius: 25px; cursor: pointer; color: #348ddb; font-weight: bold; transition: transform 0.2s; }
.theme-btn:active { transform: scale(0.95); }
</style>