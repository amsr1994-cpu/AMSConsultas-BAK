<template>
  <div :class="['app-container', isDarkMode ? 'dark-theme' : 'light-theme']">
    <header class="top-header">
      <div class="header-left">
        <div class="logo-container">
          <img src="./assets/logo_amsystem.png" alt="Logo" class="main-logo" />
        </div>
      </div>
      <div class="header-center">
        <h1 class="nav-title">{{ tituloVista }}</h1>
      </div>
      <div class="header-right">
        <button @click="isDarkMode = !isDarkMode" class="theme-toggle">
          {{ isDarkMode ? '☀️ Modo Claro' : '🌙 Modo Oscuro' }}
        </button>
        <div class="user-profile">
          <span class="user-icon">👤</span>
          <span class="logout-icon">📤</span>
        </div>
      </div>
    </header>

    <div class="main-layout">
      <aside :class="['sidebar', isCollapsed ? 'collapsed' : 'expanded']">
        <div class="toggle-container">
          <button @click="isCollapsed = !isCollapsed" class="sidebar-toggle-btn">
            {{ isCollapsed ? '☰' : '✕' }}
          </button>
        </div>
        
        <nav class="nav-links">
          <div v-for="item in menuItems" :key="item.id" 
               :class="['nav-item', vistaActual === item.id ? 'active' : '']" 
               @click="vistaActual = item.id">
            <span class="nav-icon" v-html="item.icon"></span>
            <span v-if="!isCollapsed" class="nav-text">{{ item.label }}</span>
          </div>
        </nav>
      </aside>

      <main class="main-content">
        <div v-if="vistaActual === 'panel'" class="fade-in">
          <div v-if="loading" class="loading-state">Conectando...</div>
          <div v-else class="workspace-grid">
            <div v-for="kpi in kpisSimples" :key="kpi.titulo" class="canva-card kpi-card">
              <div class="kpi-header" :style="{ backgroundColor: kpi.color }"></div>
              <div class="kpi-body">
                <span class="kpi-icon-large">{{ kpi.icono }}</span>
                <h3>{{ kpi.titulo }}</h3>
                <p class="kpi-value">{{ kpi.valor }}</p>
              </div>
            </div>
          </div>
          <div class="tables-grid">
             <div v-for="tabla in kpisTabulares" :key="tabla.titulo" class="canva-card table-card">
                <div class="card-header" @click="toggleTabla(tabla.titulo)">
                   <span>{{ tabla.icono }} {{ tabla.titulo }}</span>
                   <small>{{ tabla.datos.length }} reg.</small>
                </div>
                <div v-show="tablasExpandidas[tabla.titulo]" class="table-container">
                  <table class="canva-table">
                    <thead>
                      <tr>
                        <th v-for="(val, col) in (tabla.datos[0] || {})" :key="col">{{ col.toString().toUpperCase() }}</th>
                      </tr>
                    </thead>
                    <tbody>
                      <tr v-for="(fila, idx) in tabla.datos" :key="idx">
                        <td v-for="(val, col) in fila" :key="col">{{ formatearDato(val) }}</td>
                      </tr>
                    </tbody>
                  </table>
                </div>
             </div>
          </div>
        </div>

        <div v-if="vistaActual === 'stats'" class="fade-in">
          <div class="content-header-box">
            <div class="selector-wrapper">
              <label>Selecciona Base de Datos:</label>
              <select v-model="dbSeleccionada" @change="cargarTablasPorDB" class="canva-select">
                <option v-for="db in basesDeDatos" :key="db" :value="db">{{ db }}</option>
              </select>
            </div>
          </div>
          <div class="canva-card table-full">
            <table class="canva-table">
              <thead>
                <tr>
                  <th @click="ordenarPor('TABLA')">TABLA ↕</th>
                  <th @click="ordenarPor('FILAS')">TOTAL FILAS ↕</th>
                  <th @click="ordenarPor('ACTIVOS')">ACTIVOS ↕</th>
                  <th @click="ordenarPor('ELIMINADOS')">ELIMINADOS ↕</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="item in estadisticasOrdenadas" :key="item.tabla">
                  <td class="font-bold">{{ item.tabla }}</td>
                  <td>{{ formatearNumero(item.totalFilas) }}</td>
                  <td class="text-success">{{ formatearNumero(item.activos) }} <small>({{ calcularPorcentaje(item.activos, item.totalFilas) }})</small></td>
                  <td class="text-danger">{{ formatearNumero(item.eliminados) }} <small>({{ calcularPorcentaje(item.eliminados, item.totalFilas) }})</small></td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

        <div v-if="vistaActual === 'empresas'" class="fade-in">
          <div class="content-header-box row">
            <div class="form-group flex-1">
              <input type="text" v-model="textoBusqueda" placeholder="🔍 Filtrar por nombre..." class="canva-input" />
            </div>
            <div class="form-group flex-2">
              <select v-model="empresaSeleccionada" @change="ejecutarAnalisis" class="canva-select">
                <option :value="null">-- Selecciona Empresa --</option>
                <option v-for="emp in empresasFiltradas" :key="emp.idEmpresa" :value="emp.idEmpresa">
                  {{ emp.nombreEmpresa }} (ID: {{ emp.idEmpresa }})
                </option>
              </select>
            </div>
          </div>
          <div class="canva-card table-full">
            <table class="canva-table">
              <thead>
                <tr>
                  <th @click="ordenarPor('TABLA')">TABLA ↕</th>
                  <th @click="ordenarPor('ACTIVOS')">ACTIVOS ↕</th>
                  <th @click="ordenarPor('ELIMINADOS')">ELIMINADOS ↕</th>
                  <th @click="ordenarPor('TOTAL')">TOTAL ↕</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="res in analisisOrdenado" :key="res.tabla">
                  <td>{{ res.tabla }}</td>
                  <td class="text-success">{{ formatearNumero(res.activos) }} <small>({{ calcularPorcentaje(res.activos, res.totalEmpresa) }})</small></td>
                  <td class="text-danger">{{ formatearNumero(res.eliminados) }} <small>({{ calcularPorcentaje(res.eliminados, res.totalEmpresa) }})</small></td>
                  <td class="text-primary font-bold">{{ formatearNumero(res.totalEmpresa) }}</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

        <div v-if="vistaActual === 'size'" class="fade-in">
          <div class="content-header-box justify-between">
            <h2 class="section-title">Peso Físico de las Bases de Datos</h2>
            <button @click="cargarPesoDatabases" class="btn-refresh">Actualizar 🔄</button>
          </div>
          <div class="canva-card table-full">
            <table class="canva-table">
              <thead>
                <tr>
                  <th>BASE DE DATOS</th>
                  <th>DATOS (MB)</th>
                  <th>LOG (MB)</th>
                  <th>TOTAL (MB)</th>
                  <th>TOTAL (GB)</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="db in listaPesos" :key="db.baseDeDatos">
                  <td class="font-bold">{{ db.baseDeDatos }}</td>
                  <td>{{ formatearNumero(Math.floor(db.datos_MB || 0)) }}</td>
                  <td>{{ formatearNumero(Math.floor(db.log_MB || 0)) }}</td>
                  <td class="text-primary">{{ formatearNumero(Math.floor((db.datos_MB || 0) + (db.log_MB || 0))) }}</td>
                  <td class="font-bold highlight-gb">{{ (((db.datos_MB || 0) + (db.log_MB || 0)) / 1024).toLocaleString('es-ES', { minimumFractionDigits: 2, maximumFractionDigits: 2 }) }} GB</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </main>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, computed } from 'vue';

const isDarkMode = ref(false);
const isCollapsed = ref(false);
const loading = ref(false);
const vistaActual = ref('panel');
const sortKey = ref('');
const sortOrder = ref<'asc' | 'desc'>('asc');

// Nombres y Iconos actualizados
const menuItems = [
  { id: 'panel', label: 'Panel', icon: '📊' },
  { id: 'stats', label: 'Estadísticas', icon: '📈' },
  { id: 'empresas', label: 'Análisis Empresa', icon: '🏢' },
  { id: 'size', label: 'Estadísticas por BD', icon: '💾' }
];

const tituloVista = computed(() => {
  return menuItems.find(m => m.id === vistaActual.value)?.label || 'Monitorización';
});

// --- LÓGICA DE DATOS (Mantenemos lo que ya funciona) ---
const kpisSimples = ref<any[]>([]);
const kpisTabulares = ref<any[]>([]);
const tablasExpandidas = ref<Record<string, boolean>>({});
const basesDeDatos = ref<string[]>([]);
const dbSeleccionada = ref('');
const tablasEstadisticas = ref<any[]>([]);
const empresasCloud = ref<any[]>([]);
const empresaSeleccionada = ref<number | null>(null);
const textoBusqueda = ref('');
const analisisResultados = ref<any[]>([]);
const cargandoAnalisis = ref(false);
const dbActivaEmpresa = ref('');
const listaPesos = ref<any[]>([]);

const unwrap = (data: any): any[] => {
  if (!data) return [];
  if (data.$values) return data.$values;
  return Array.isArray(data) ? data : [];
};

const formatearDato = (valor: any) => {
  if (valor === null || valor === undefined) return "-";
  if (typeof valor === 'string' && valor.includes('T')) return new Date(valor).toLocaleDateString();
  return valor;
};

const formatearNumero = (valor: any) => {
  if (valor === null || valor === undefined) return "0";
  return Number(valor).toLocaleString('es-ES');
};

const calcularPorcentaje = (parcial: number, total: number) => {
  if (!total || total === 0) return '0,00%';
  return ((parcial / total) * 100).toLocaleString('es-ES', { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + '%';
};

const toggleTabla = (titulo: string) => { tablasExpandidas.value[titulo] = !tablasExpandidas.value[titulo]; };

const ordenarPor = (columna: string) => {
  if (sortKey.value === columna) { sortOrder.value = sortOrder.value === 'asc' ? 'desc' : 'asc'; } 
  else { sortKey.value = columna; sortOrder.value = 'asc'; }
};

const estadisticasOrdenadas = computed(() => {
  const datos = [...tablasEstadisticas.value];
  if (!sortKey.value) return datos;
  return datos.sort((a, b) => {
    let valA = a[sortKey.value.toLowerCase()] || 0;
    let valB = b[sortKey.value.toLowerCase()] || 0;
    return sortOrder.value === 'asc' ? (valA > valB ? 1 : -1) : (valA < valB ? 1 : -1);
  });
});

const analisisOrdenado = computed(() => {
  const datos = [...analisisResultados.value];
  if (!sortKey.value) return datos;
  return datos.sort((a, b) => {
    let valA = a[sortKey.value.toLowerCase()] || 0;
    let valB = b[sortKey.value.toLowerCase()] || 0;
    return sortOrder.value === 'asc' ? (valA > valB ? 1 : -1) : (valA < valB ? 1 : -1);
  });
});

const empresasFiltradas = computed(() => {
  if (!textoBusqueda.value) return empresasCloud.value;
  const search = textoBusqueda.value.toLowerCase();
  return empresasCloud.value.filter(e => e.nombreEmpresa.toLowerCase().includes(search));
});

// API CALLS
const cargarDashboard = async () => {
  loading.value = true;
  try {
    const res = await fetch('http://localhost:5080/api/kpi/todo-configurado');
    const paquetes = await res.json();
    kpisSimples.value = []; kpisTabulares.value = [];
    unwrap(paquetes).forEach((p: any) => {
      const datos = unwrap(p.datos);
      if (datos.length === 1 && Object.keys(datos[0]).length === 1) {
        kpisSimples.value.push({ ...p.configuracion, valor: Object.values(datos[0])[0] });
      } else { kpisTabulares.value.push({ ...p.configuracion, datos }); }
    });
  } catch (e) { console.error(e); } finally { loading.value = false; }
};

const cargarListaDB = async () => {
  try {
    const res = await fetch('http://localhost:5080/api/database/list');
    basesDeDatos.value = await res.json();
    if (basesDeDatos.value.length > 0) dbSeleccionada.value = basesDeDatos.value[0];
  } catch (e) { console.error(e); }
};

const cargarTablasPorDB = async () => {
  try {
    const res = await fetch(`http://localhost:5080/api/database/stats/${dbSeleccionada.value}`);
    tablasEstadisticas.value = unwrap(await res.json());
  } catch (e) { console.error(e); }
};

const cargarEmpresasCloud = async () => {
  try {
    const res = await fetch('http://localhost:5080/api/empresa/listado-cloud');
    empresasCloud.value = unwrap(await res.json());
  } catch (e) { console.error(e); }
};

const ejecutarAnalisis = async () => {
  if (!empresaSeleccionada.value) return;
  cargandoAnalisis.value = true;
  try {
    const res = await fetch(`http://localhost:5080/api/empresa/analisis/${empresaSeleccionada.value}`);
    const data = await res.json();
    dbActivaEmpresa.value = data.baseDatos;
    analisisResultados.value = unwrap(data.datos);
  } catch (e) { console.error(e); } finally { cargandoAnalisis.value = false; }
};

const cargarPesoDatabases = async () => {
  try {
    const res = await fetch('http://localhost:5080/api/database/size-stats');
    listaPesos.value = unwrap(await res.json());
  } catch (e) { console.error(e); }
};

onMounted(() => {
  cargarDashboard();
  cargarListaDB();
  cargarEmpresasCloud();
  cargarPesoDatabases();
});
</script>

<style scoped>
/* PALETA DE COLORES CANVA */
.light-theme {
  --bg-main: #f5fbf9;
  --bg-sidebar: #348ddb;
  --text-main: #2c3e50;
  --accent-cyan: #5dcad1;
  --table-header: #a6b6f8;
  --card-bg: #ffffff;
  --shadow: 0 4px 15px rgba(0,0,0,0.05);
}

.dark-theme {
  --bg-main: #1c2143;
  --bg-sidebar: #2f5972;
  --text-main: #ffffff;
  --accent-cyan: #5dcad1;
  --table-header: #a6b6f8;
  --card-bg: #2d345a;
  --shadow: 0 4px 15px rgba(0,0,0,0.3);
}

.app-container {
  display: flex;
  flex-direction: column;
  height: 100vh;
  background-color: var(--bg-main);
  color: var(--text-main);
  font-family: 'Open Sans', 'Segoe UI', sans-serif;
}

/* HEADER */
.top-header {
  height: 70px;
  background-color: var(--bg-sidebar);
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 20px;
  color: white;
}
.logo-container { background: white; padding: 5px 15px; border-radius: 50px; }
.main-logo { height: 35px; }
.nav-title { font-size: 1.5rem; font-weight: 300; }
.user-profile { display: flex; gap: 15px; font-size: 1.4rem; }

/* LAYOUT */
.main-layout { display: flex; flex: 1; overflow: hidden; }

/* SIDEBAR REFORMADO */
.sidebar {
  background-color: var(--bg-sidebar);
  transition: width 0.3s cubic-bezier(0.4, 0, 0.2, 1);
  display: flex;
  flex-direction: column;
  border-right: 1px solid rgba(255,255,255,0.1);
}
.sidebar.expanded { width: 240px; }
.sidebar.collapsed { width: 70px; }

.toggle-container { padding: 15px; display: flex; justify-content: center; }
.sidebar-toggle-btn { background: var(--accent-cyan); border: none; color: white; border-radius: 8px; width: 40px; height: 40px; cursor: pointer; }

.nav-item {
  display: flex;
  align-items: center;
  padding: 15px 20px;
  cursor: pointer;
  color: rgba(255,255,255,0.8);
  transition: 0.2s;
  gap: 15px;
}
.nav-item:hover { background: rgba(255,255,255,0.1); color: white; }
.nav-item.active { background: rgba(255,255,255,0.2); border-left: 4px solid var(--accent-cyan); color: white; }
.nav-icon { color: var(--accent-cyan); font-size: 1.2rem; }

/* MAIN CONTENT */
.main-content { flex: 1; padding: 30px; overflow-y: auto; }

/* CARDS ESTILO CANVA */
.canva-card {
  background: var(--card-bg);
  border-radius: 20px;
  box-shadow: var(--shadow);
  overflow: hidden;
  margin-bottom: 25px;
}

.workspace-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(200px, 1fr)); gap: 20px; margin-bottom: 30px; }
.kpi-card { text-align: center; padding-bottom: 20px; }
.kpi-header { height: 8px; margin-bottom: 15px; }
.kpi-value { font-size: 2rem; font-weight: bold; margin-top: 10px; }

/* TABLAS ESTILO CANVA */
.canva-table { width: 100%; border-collapse: collapse; }
.canva-table th {
  background-color: var(--table-header);
  color: white;
  padding: 15px;
  text-align: left;
  font-weight: 600;
  text-transform: uppercase;
  font-size: 0.85rem;
}
.canva-table td { padding: 15px; border-bottom: 1px solid rgba(0,0,0,0.05); }
.dark-theme .canva-table td { border-bottom: 1px solid rgba(255,255,255,0.05); }

/* SELECTS E INPUTS */
.content-header-box { display: flex; gap: 20px; margin-bottom: 20px; align-items: center; }
.canva-select, .canva-input {
  padding: 12px 20px;
  border-radius: 50px;
  border: 1px solid #ddd;
  width: 100%;
  font-size: 1rem;
}
.dark-theme .canva-select, .dark-theme .canva-input { background: #2d345a; color: white; border-color: #4a5568; }

.highlight-gb { color: var(--accent-cyan); font-size: 1.1rem; }
.text-success { color: #10b981; }
.text-danger { color: #ef4444; }
.btn-refresh { background: var(--bg-sidebar); color: white; border: none; padding: 10px 20px; border-radius: 50px; cursor: pointer; }

/* ANIMACIÓN */
.fade-in { animation: fadeIn 0.4s ease-in; }
@keyframes fadeIn { from { opacity: 0; transform: translateY(10px); } to { opacity: 1; transform: translateY(0); } }
</style>