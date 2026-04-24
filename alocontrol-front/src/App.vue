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
          {{ isDarkMode ? '☀️' : '🌙' }}
        </button>
      </div>
    </header>

    <div class="main-layout">
      <aside :class="['sidebar', isCollapsed ? 'collapsed' : 'expanded']">
        <button @click="isCollapsed = !isCollapsed" class="toggle-btn">
          {{ isCollapsed ? '▶' : '◀' }}
        </button>
        <nav class="nav-links">
          <div :class="['nav-item', vistaActual === 'panel' ? 'active' : '']" @click="vistaActual = 'panel'" style="cursor:pointer">
            <span class="icon">📊</span>
            <span v-if="!isCollapsed" class="nav-text">Panel</span>
          </div>
          <div :class="['nav-item', vistaActual === 'stats' ? 'active' : '']" @click="vistaActual = 'stats'" style="cursor:pointer">
            <span class="icon">📈</span>
            <span v-if="!isCollapsed" class="nav-text">Estadísticas</span>
          </div>
          <div :class="['nav-item', vistaActual === 'empresas' ? 'active' : '']" @click="vistaActual = 'empresas'" style="cursor:pointer">
            <span class="icon">🏢</span>
            <span v-if="!isCollapsed" class="nav-text">Análisis Empresa</span>
          </div>
        </nav>
      </aside>

      <main class="main-content">
        <div v-if="vistaActual === 'panel'">
          <div v-if="loading" class="loading-state">
            <p>Conectando con SQL Server...</p>
          </div>
          <div v-if="!loading && kpisSimples.length > 0" class="workspace-grid dynamic-layout">
            <div v-for="kpi in kpisSimples" :key="kpi.titulo" class="card-kpi">
              <div class="card-border" :style="{ backgroundColor: kpi.color || '#348ddb' }"></div>
              <div class="card-content">
                <div class="card-info-top">
                  <span class="icon-small">{{ kpi.icono }}</span>
                  <h3 :style="{ color: kpi.color || '#2c3e50' }">{{ kpi.titulo }}</h3>
                </div>
                <p class="value-display">{{ kpi.valor }}</p>
              </div>
            </div>
          </div>
          <div v-if="!loading && kpisTabulares.length > 0" class="tables-container">
            <section v-for="tabla in kpisTabulares" :key="tabla.titulo" class="individual-table-section">
              <div class="table-header clickable" :style="{ borderLeft: '8px solid ' + (tabla.color || '#3498db') }" @click="toggleTabla(tabla.titulo)">
                <div class="header-title-group">
                  <span class="icon-table">{{ tabla.icono }}</span>
                  <h2 style="color: #1e293b">{{ tabla.titulo }}</h2>
                  <span class="badge">{{ tabla.datos.length }} registros</span>
                </div>
                <span class="toggle-icon">{{ tablasExpandidas[tabla.titulo] ? '▼ Ocultar' : '▶ Ver detalles' }}</span>
              </div>
              <div v-show="tablasExpandidas[tabla.titulo]" class="table-scroll">
                <table class="desktop-table">
                  <thead>
                    <tr>
                      <th v-for="(val, col) in (tabla.datos[0] || {})" :key="col" :style="{ color: tabla.color }">
                        {{ col.toString().toUpperCase() }}
                      </th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr v-for="(fila, idx) in tabla.datos" :key="idx">
                      <td v-for="(val, col) in fila" :key="col">
                        {{ formatearDato(val) }}
                      </td>
                    </tr>
                  </tbody>
                </table>
              </div>
            </section>
          </div>
        </div>

        <div v-if="vistaActual === 'stats'" class="stats-container">
          <div class="stats-header">
            <h2>Estadísticas de Bases de Datos</h2>
            <div class="selector-group">
              <label>Selecciona Base de Datos: </label>
              <select v-model="dbSeleccionada" @change="cargarTablasPorDB" class="custom-select">
                <option value="" disabled>-- Seleccione --</option>
                <option v-for="db in basesDeDatos" :key="db" :value="db">{{ db }}</option>
              </select>
            </div>
          </div>
          <div class="table-scroll card-table shadow-sm">
            <table class="desktop-table">
              <thead>
                <tr>
                  <th @click="ordenarPor('TABLA')" style="cursor:pointer">TABLA ↕</th>
                  <th @click="ordenarPor('FILAS')" style="cursor:pointer">TOTAL FILAS ↕</th>
                  <th @click="ordenarPor('ACTIVOS')" style="cursor:pointer">ACTIVOS ↕</th>
                  <th @click="ordenarPor('ELIMINADOS')" style="cursor:pointer">ELIMINADOS ↕</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="item in estadisticasOrdenadas" :key="item.tabla">
                  <td>{{ item.tabla }}</td>
                  <td class="font-bold">{{ (item.totalFilas || 0).toLocaleString() }}</td>
                  <td class="text-success font-bold">
                    {{ (item.activos || 0).toLocaleString() }} 
                    <span class="text-muted" style="font-size: 0.8em;">({{ calcularPorcentaje(item.activos, item.totalFilas) }})</span>
                  </td>
                  <td class="text-danger font-bold">
                    {{ (item.eliminados || 0).toLocaleString() }}
                    <span class="text-muted" style="font-size: 0.8em;">({{ calcularPorcentaje(item.eliminados, item.totalFilas) }})</span>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

        <div v-if="vistaActual === 'empresas'" class="stats-container">
          <div class="stats-header flex-column align-start">
            <h2>Análisis de Registros por Empresa</h2>
            <p v-if="dbActivaEmpresa" class="db-info">
              Consultando en origen de datos: <strong>{{ dbActivaEmpresa }}</strong>
            </p>
            <div class="search-box-full">
              <div class="form-group">
                <label>1. Filtrar nombre:</label>
                <input type="text" v-model="textoBusqueda" placeholder="Buscar empresa..." class="custom-input" />
              </div>
              <div class="form-group">
                <label>2. Seleccionar de la lista:</label>
                <select v-model="empresaSeleccionada" @change="ejecutarAnalisis" class="custom-select w-100">
                  <option :value="null">-- Seleccione una Empresa --</option>
                  <option v-for="emp in empresasFiltradas" :key="emp.idEmpresa" :value="emp.idEmpresa">
                    {{ emp.nombreEmpresa }} (ID: {{ emp.idEmpresa }})
                  </option>
                </select>
              </div>
            </div>
          </div>

          <div v-if="cargandoAnalisis" class="loading-state">Obteniendo registros de todas las tablas...</div>
          
          <div v-else class="table-scroll card-table shadow-sm">
            <table class="desktop-table">
              <thead>
                <tr>
                  <th @click="ordenarPor('TABLA')" style="cursor:pointer">TABLA ↕</th>
                  <th @click="ordenarPor('ACTIVOS')" style="cursor:pointer">ACTIVOS ↕</th>
                  <th @click="ordenarPor('ELIMINADOS')" style="cursor:pointer">ELIMINADOS ↕</th>
                  <th @click="ordenarPor('TOTAL')" style="cursor:pointer">TOTAL (EMPRESA) ↕</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="res in analisisOrdenado" :key="res.tabla">
                  <td>{{ res.tabla }}</td>
                  <td class="text-success font-bold">
                    {{ (res.activos || 0).toLocaleString() }}
                    <span class="text-muted" style="font-size: 0.8em;">({{ calcularPorcentaje(res.activos, res.totalEmpresa) }})</span>
                  </td>
                  <td class="text-danger font-bold">
                    {{ (res.eliminados || 0).toLocaleString() }}
                    <span class="text-muted" style="font-size: 0.8em;">({{ calcularPorcentaje(res.eliminados, res.totalEmpresa) }})</span>
                  </td>
                  <td class="text-primary font-bold">{{ (res.totalEmpresa || 0).toLocaleString() }}</td>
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

// --- ESTADO ---
const isDarkMode = ref(false);
const isCollapsed = ref(false);
const loading = ref(false);
const vistaActual = ref('panel');
const sortKey = ref('');
const sortOrder = ref<'asc' | 'desc'>('asc');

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

// --- FUNCIONES DE APOYO ---
const unwrap = (data: any): any[] => {
  if (!data) return [];
  if (data.$values) return data.$values;
  return Array.isArray(data) ? data : [];
};

const toggleTabla = (titulo: string) => { 
  tablasExpandidas.value[titulo] = !tablasExpandidas.value[titulo]; 
};

const formatearDato = (valor: any) => {
  if (valor === null || valor === undefined) return "-";
  if (typeof valor === 'string' && valor.includes('T')) return new Date(valor).toLocaleDateString();
  return valor;
};

const calcularPorcentaje = (parcial: number, total: number) => {
  if (!total || total === 0) return '0%';
  return `${((parcial / total) * 100).toFixed(1)}%`;
};

// --- COMPUTADAS (ORDENACIÓN Y FILTRADO) ---
const empresasFiltradas = computed(() => {
  if (!textoBusqueda.value) return empresasCloud.value;
  const search = textoBusqueda.value.toLowerCase();
  return empresasCloud.value.filter(e => e.nombreEmpresa.toLowerCase().includes(search));
});

const ordenarPor = (columna: string) => {
  if (sortKey.value === columna) {
    sortOrder.value = sortOrder.value === 'asc' ? 'desc' : 'asc';
  } else {
    sortKey.value = columna;
    sortOrder.value = 'asc';
  }
};

const estadisticasOrdenadas = computed(() => {
  const datos = [...tablasEstadisticas.value];
  if (!sortKey.value) return datos;
  return datos.sort((a, b) => {
    let valA, valB;
    if (sortKey.value === 'TABLA') { valA = a.tabla; valB = b.tabla; }
    else if (sortKey.value === 'FILAS') { valA = a.totalFilas; valB = b.totalFilas; }
    else if (sortKey.value === 'ACTIVOS') { valA = a.activos; valB = b.activos; }
    else if (sortKey.value === 'ELIMINADOS') { valA = a.eliminados; valB = b.eliminados; }
    return sortOrder.value === 'asc' ? (valA > valB ? 1 : -1) : (valA < valB ? 1 : -1);
  });
});

const analisisOrdenado = computed(() => {
  const datos = [...analisisResultados.value];
  if (!sortKey.value) return datos;
  return datos.sort((a, b) => {
    let valA, valB;
    if (sortKey.value === 'TABLA') { valA = a.tabla; valB = b.tabla; }
    else if (sortKey.value === 'ACTIVOS') { valA = a.activos; valB = b.activos; }
    else if (sortKey.value === 'ELIMINADOS') { valA = a.eliminados; valB = b.eliminados; }
    else if (sortKey.value === 'TOTAL') { valA = a.totalEmpresa; valB = b.totalEmpresa; }
    return sortOrder.value === 'asc' ? (valA > valB ? 1 : -1) : (valA < valB ? 1 : -1);
  });
});

// --- LLAMADAS API ---
const cargarDashboard = async () => {
  loading.value = true;
  try {
    const res = await fetch('http://localhost:5080/api/kpi/todo-configurado');
    const paquetes = await res.json();
    unwrap(paquetes).forEach((p: any) => {
      const datos = unwrap(p.datos);
      if (datos.length === 1 && Object.keys(datos[0]).length === 1) {
        kpisSimples.value.push({ ...p.configuracion, valor: Object.values(datos[0])[0] });
      } else {
        kpisTabulares.value.push({ ...p.configuracion, datos });
      }
    });
  } catch (e) { console.error(e); } finally { loading.value = false; }
};

const cargarListaDB = async () => {
  try {
    const res = await fetch('http://localhost:5080/api/database/list');
    basesDeDatos.value = await res.json();
  } catch (e) { console.error(e); }
};

const cargarTablasPorDB = async () => {
  try {
    const res = await fetch(`http://localhost:5080/api/database/stats/${dbSeleccionada.value}`);
    tablasEstadisticas.value = await res.json();
  } catch (e) { console.error(e); }
};

const cargarEmpresasCloud = async () => {
  try {
    const res = await fetch('http://localhost:5080/api/empresa/listado-cloud');
    const data = await res.json();
    empresasCloud.value = unwrap(data);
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

onMounted(() => {
  cargarDashboard();
  cargarListaDB();
  cargarEmpresasCloud();
});
</script>

<style scoped>
.app-container { display: flex; flex-direction: column; height: 100vh; overflow: hidden; font-family: 'Segoe UI', sans-serif; }
.top-header { padding: 0 25px; height: 65px; display: flex; align-items: center; justify-content: space-between; color: white; background-color: #348ddb; }
.main-layout { display: flex; flex: 1; overflow: hidden; }
.sidebar { width: 240px; background-color: #348ddb; color: white; transition: 0.3s; }
.sidebar.collapsed { width: 70px; }
.main-content { flex: 1; padding: 20px; overflow-y: auto; background-color: #f8fafc; }
.db-info { color: #64748b; font-size: 0.9rem; margin-bottom: 15px; }
.search-box-full { background: #f1f5f9; padding: 15px; border-radius: 8px; width: 100%; display: flex; gap: 20px; margin-top: 10px; }
.form-group { display: flex; flex-direction: column; flex: 1; }
.custom-input { padding: 8px; border: 1px solid #cbd5e1; border-radius: 4px; margin-top: 5px; }
.custom-select { padding: 8px; border: 1px solid #cbd5e1; border-radius: 4px; margin-top: 5px; background: white; }
.text-success { color: #10b981; }
.text-danger { color: #ef4444; }
.text-primary { color: #348ddb; }
.text-muted { color: #94a3b8; margin-left: 4px; }
.desktop-table { width: 100%; border-collapse: collapse; background: white; border-radius: 8px; overflow: hidden; }
th, td { padding: 12px; border-bottom: 1px solid #e2e8f0; text-align: left; }
th { background-color: #f1f5f9; font-weight: 600; }
.font-bold { font-weight: bold; }
.shadow-sm { box-shadow: 0 1px 3px rgba(0,0,0,0.1); }
</style>