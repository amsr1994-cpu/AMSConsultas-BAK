<template>
  <div :class="['app-container', isDarkMode ? 'dark-theme' : 'light-theme']">
    
    <header class="top-header">
      <div class="header-left">
        <img src="./assets/logo_amsystem.png" alt="Logo" class="main-logo" />
      </div>
      <div class="header-center">
        <h1>Monitorización SQL Server</h1>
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
          <div v-for="([key, value], index) in todasLasKpis" :key="index" class="graph-card">
            <div class="card-icon">{{ getIcon(key) }}</div>
            <h2 class="card-label">{{ formatLabel(key) }}</h2>
            <div class="big-number" :style="{ color: getDynamicColor(key, value) }">
              {{ formatValue(value) }}<span class="unit">{{ getUnit(key) }}</span>
            </div>
          </div>
        </div>

        <div v-if="loading" class="loading">Sincronizando con SQL Server...</div>

        <section v-if="consultas.length > 0" class="table-section">
          <h2>Detalle de Procesos y Esperas</h2>
          <div class="table-container">
            <table>
              <thead>
                <tr>
                  <th v-for="(val, col) in consultas[0]" :key="col">{{ formatLabel(col.toString()) }}</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="(fila, idx) in consultas" :key="idx">
                  <td v-for="(val, col) in fila" :key="col">{{ formatValue(val) }}</td>
                </tr>
              </tbody>
            </table>
          </div>
        </section>
      </main>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue';

const isDarkMode = ref(false);
const isCollapsed = ref(false);
const loading = ref(true);
const todasLasKpis = ref<[string, any][]>([]);
const consultas = ref<any[]>([]);

const formatLabel = (key: string) => {
  if (!key) return '';
  // Limpia los nombres que vienen del SQL como [Nombre_Columna]
  return key
    .replace(/[\[\]]/g, '')
    .replace(/_/g, ' ')
    .trim();
};

const getUnit = (key: string) => {
  const k = key.toLowerCase();
  if (k.includes('%') || k.includes('ratio')) return '%';
  if (k.includes('mb')) return ' MB';
  if (k.includes('segundos') || k.includes('ms')) return ' ms';
  return '';
};

const getIcon = (key: string) => {
  const k = key.toLowerCase();
  if (k.includes('cpu')) return '💻';
  if (k.includes('memoria') || k.includes('ram')) return '🧠';
  if (k.includes('deadlock') || k.includes('bloqueo')) return '⚠️';
  if (k.includes('login') || k.includes('seguridad')) return '🛡️';
  return '📊';
};

const getDynamicColor = (key: string, val: any) => {
  if (typeof val !== 'number') return '#1c2143';
  if (key.toLowerCase().includes('cpu') && val > 80) return '#e74c3c';
  return '#1c2143';
};

const formatValue = (val: any) => {
  if (typeof val === 'number') return val % 1 === 0 ? val : val.toFixed(2);
  if (val === null || val === undefined) return '0';
  return val;
};

const cargarTodo = async () => {
  loading.value = true;
  try {
    const endpoints = [
      'UsoDeRecursosDelServidor',
      'Seguridad',
      'MantenimientoYSaludDeLaBaseDeDatos',
      'ConcurrenciaYBloqueos',
      'Disponibilidad',
      'QueryStore',
      'RendimientoConsultas',
      'RendimientoDiscoIO'
    ];

    const promesas = endpoints.map(e => 
      fetch(`http://localhost:5080/api/kpi/${e}`).then(r => {
        if (!r.ok) throw new Error(`Error en ${e}`);
        return r.json();
      })
    );

    const resultados = await Promise.all(promesas);
    const listaKpis: [string, any][] = [];
    const listaConsultas: any[] = [];

    resultados.forEach(data => {
      if (!data) return;

      // Si es un objeto simple (una sola fila)
      if (!Array.isArray(data)) {
        Object.entries(data).forEach(([k, v]) => listaKpis.push([k, v]));
      } 
      // Si es una lista (varias filas de SQL)
      else if (data.length > 0) {
        // La primera fila va a las viñetas (KPIs)
        Object.entries(data[0]).forEach(([k, v]) => {
          if (typeof v === 'number' || (typeof v === 'string' && v.length < 15)) {
            listaKpis.push([k, v]);
          }
        });
        // Todas las filas van a la tabla de abajo
        listaConsultas.push(...data);
      }
    });

    todasLasKpis.value = listaKpis;
    consultas.value = listaConsultas.slice(0, 15); // Limitamos para no saturar

  } catch (e) {
    console.error("Error cargando Dashboard:", e);
  } finally {
    loading.value = false;
  }
};

onMounted(cargarTodo);
</script>

<style scoped>
/* Estilos recuperados de tu versión original para fidelidad total */
.app-container { display: flex; flex-direction: column; height: 100vh; overflow: hidden; font-family: 'Segoe UI', sans-serif; }
.light-theme { background-color: #f5fbf9; color: #1c2143; }
.dark-theme { background-color: #1c2143; color: #ffffff; }

.top-header { height: 65px; display: flex; align-items: center; justify-content: space-between; padding: 0 25px; background-color: #348ddb; color: white; }
.main-logo { height: 40px; background: white; border-radius: 50%; padding: 5px; }

.main-layout { display: flex; flex: 1; overflow: hidden; }
.sidebar { width: 230px; background-color: #348ddb; color: white; transition: 0.3s; }
.sidebar.collapsed { width: 70px; }

.main-content { flex: 1; padding: 25px; overflow-y: auto; }
.dynamic-layout { display: grid; grid-template-columns: repeat(auto-fill, minmax(280px, 1fr)); gap: 20px; margin-bottom: 30px; }

.graph-card { background-color: #a6b6f8; padding: 20px; border-radius: 12px; color: #1c2143; text-align: center; box-shadow: 0 4px 10px rgba(0,0,0,0.1); }
.card-label { font-size: 0.85rem; font-weight: bold; text-transform: uppercase; margin-bottom: 8px; color: #2c3e50; }
.big-number { font-size: 2rem; font-weight: bold; }
.unit { font-size: 0.9rem; margin-left: 3px; }

.table-section { background: white; padding: 20px; border-radius: 12px; box-shadow: 0 2px 10px rgba(0,0,0,0.05); }
.dark-theme .table-section { background: #2c3e50; color: white; }
.table-container { overflow-x: auto; }
table { width: 100%; border-collapse: collapse; margin-top: 10px; }
th { text-align: left; padding: 12px; border-bottom: 2px solid #348ddb; color: #348ddb; font-size: 0.9rem; }
td { padding: 10px; border-bottom: 1px solid #eee; font-size: 0.85rem; }

.loading { text-align: center; padding: 40px; font-style: italic; color: #7f8c8d; }
.theme-btn { padding: 6px 14px; border-radius: 20px; border: none; cursor: pointer; font-weight: bold; }
</style>