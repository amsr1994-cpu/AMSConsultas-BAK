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
              <transition name="slide-fade">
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
                        <td v-for="(val, col) in fila" :key="col" :class="{'col-sql-text': col.toString().toUpperCase().includes('TEXT')}">
                          {{ formatearDato(val) }}
                        </td>
                      </tr>
                    </tbody>
                  </table>
                </div>
              </transition>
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
                  <th @click="ordenarPor('TABLA')" style="cursor:pointer">
                    TABLA {{ sortKey === 'TABLA' ? (sortOrder === 'asc' ? '▲' : '▼') : '↕' }}
                  </th>
                  <th @click="ordenarPor('FILAS')" style="cursor:pointer">
                    TOTAL FILAS {{ sortKey === 'FILAS' ? (sortOrder === 'asc' ? '▲' : '▼') : '↕' }}
                  </th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="item in estadisticasOrdenadas" :key="item.tabla">
                  <td>{{ item.tabla }}</td>
                  <td class="font-bold">{{ (item.totalFilas || 0).toLocaleString() }}</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

        <div v-if="vistaActual === 'empresas'" class="stats-container">
          <div class="stats-header">
            <h2>Análisis de Registros por Empresa</h2>
            <div class="selector-group">
              <label>Empresa (Cloud): </label>
              <select v-model="empresaSeleccionada" @change="ejecutarAnalisis" class="custom-select">
                <option :value="null" disabled>-- Seleccione una Empresa --</option>
                <option v-for="emp in empresasCloud" :key="emp.idEmpresa" :value="emp.idEmpresa">
                  {{ emp.nombreEmpresa }}
                </option>
              </select>
            </div>
          </div>
          <div v-if="cargandoAnalisis" class="loading-state">Obteniendo registros...</div>
          <div v-else class="table-scroll card-table shadow-sm">
            <table class="desktop-table">
              <thead>
                <tr>
                  <th @click="ordenarPor('TABLA')" style="cursor:pointer">
                    TABLA {{ sortKey === 'TABLA' ? (sortOrder === 'asc' ? '▲' : '▼') : '↕' }}
                  </th>
                  <th @click="ordenarPor('REGISTROS')" style="cursor:pointer">
                    REGISTROS {{ sortKey === 'REGISTROS' ? (sortOrder === 'asc' ? '▲' : '▼') : '↕' }}
                  </th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="res in analisisOrdenado" :key="res.tabla">
                  <td>{{ res.tabla }}</td>
                  <td class="font-bold">{{ (res.registros || 0).toLocaleString() }}</td>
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

// Variables para ordenación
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
const analisisResultados = ref<any[]>([]);
const cargandoAnalisis = ref(false);

const toggleTabla = (titulo: string) => { tablasExpandidas.value[titulo] = !tablasExpandidas.value[titulo]; };

const unwrap = (data: any): any[] => {
  if (!data) return [];
  return data.$values || (Array.isArray(data) ? data : [data]);
};

const formatearDato = (valor: any) => {
  if (valor === null || valor === undefined) return "-";
  if (typeof valor === 'string' && /^\d{4}-\d{2}-\d{2}T/.test(valor)) {
    return new Date(valor).toLocaleString('es-ES');
  }
  return valor;
};

// Función para gestionar la lógica del clic en cabeceras
const ordenarPor = (columna: string) => {
  if (sortKey.value === columna) {
    sortOrder.value = sortOrder.value === 'asc' ? 'desc' : 'asc';
  } else {
    sortKey.value = columna;
    sortOrder.value = 'asc';
  }
};

// Computados para los datos filtrados y ordenados
const estadisticasOrdenadas = computed(() => {
  const datos = [...tablasEstadisticas.value];
  if (!sortKey.value) return datos;
  return datos.sort((a, b) => {
    let valA = sortKey.value === 'TABLA' ? a.tabla : a.totalFilas;
    let valB = sortKey.value === 'TABLA' ? b.tabla : b.totalFilas;
    if (valA < valB) return sortOrder.value === 'asc' ? -1 : 1;
    if (valA > valB) return sortOrder.value === 'asc' ? 1 : -1;
    return 0;
  });
});

const analisisOrdenado = computed(() => {
  const datos = [...analisisResultados.value];
  if (!sortKey.value) return datos;
  return datos.sort((a, b) => {
    let valA = sortKey.value === 'TABLA' ? a.tabla : a.registros;
    let valB = sortKey.value === 'TABLA' ? b.tabla : b.registros;
    if (valA < valB) return sortOrder.value === 'asc' ? -1 : 1;
    if (valA > valB) return sortOrder.value === 'asc' ? 1 : -1;
    return 0;
  });
});

const cargarDashboard = async () => {
  loading.value = true;
  try {
    const res = await fetch('http://localhost:5080/api/kpi/todo-configurado');
    const paquetes = await res.json();
    const simples: any[] = [];
    const tabulares: any[] = [];
    paquetes.forEach((paquete: any) => {
      const config = paquete.configuracion;
      const datos = unwrap(paquete.datos);
      if (datos.length > 0) {
        if (datos.length === 1 && Object.keys(datos[0]).length === 1) {
          simples.push({ ...config, valor: Object.values(datos[0])[0] });
        } else {
          tabulares.push({ ...config, datos });
          tablasExpandidas.value[config.titulo] = false;
        }
      }
    });
    kpisSimples.value = simples;
    kpisTabulares.value = tabulares;
  } catch (e) { console.error(e); } finally { loading.value = false; }
};

const cargarListaDB = async () => {
  try {
    const res = await fetch('http://localhost:5080/api/database/list');
    basesDeDatos.value = await res.json();
  } catch (e) { console.error(e); }
};

const cargarTablasPorDB = async () => {
  if (!dbSeleccionada.value) return;
  try {
    const res = await fetch(`http://localhost:5080/api/database/stats/${dbSeleccionada.value}`);
    tablasEstadisticas.value = await res.json();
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
    analisisResultados.value = unwrap(await res.json());
  } catch (e) { console.error(e); } finally { cargandoAnalisis.value = false; }
};

onMounted(() => {
  cargarDashboard();
  cargarListaDB();
  cargarEmpresasCloud();
});
</script>

<style scoped>
/* (Tus estilos CSS se mantienen iguales, no es necesario cambiarlos) */
.app-container { display: flex; flex-direction: column; height: 100vh; overflow: hidden; font-family: 'Segoe UI', sans-serif; }
.light-theme { background-color: #f5fbf9; color: #1e293b; }
.top-header { padding: 0 25px; height: 65px; display: flex; align-items: center; justify-content: space-between; color: white; background-color: #348ddb; }
.main-layout { display: flex; flex: 1; overflow: hidden; }
.sidebar { width: 240px; transition: width 0.3s; background-color: #348ddb; color: white; }
.sidebar.collapsed { width: 70px; }
.main-content { flex: 1; padding: 20px; overflow-y: auto; background-color: #f5fbf9; }
.workspace-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(280px, 1fr)); gap: 20px; margin-bottom: 30px; }
.card-kpi { background: #a6b6f8; border-radius: 12px; display: flex; height: 120px; overflow: hidden; box-shadow: 0 2px 5px rgba(0,0,0,0.05); }
.card-border { width: 8px; }
.card-content { padding: 15px; flex: 1; display: flex; flex-direction: column; justify-content: center; }
.value-display { font-size: 1.8rem; font-weight: 800; margin: 0; }
.individual-table-section { background: white; border-radius: 10px; margin-bottom: 20px; box-shadow: 0 2px 5px rgba(0,0,0,0.05); overflow: hidden; }
.table-header { padding: 15px 20px; display: flex; justify-content: space-between; align-items: center; background: #eaefff; cursor: pointer; }
.table-scroll { overflow-x: auto; width: 100%; }
.desktop-table { width: 100%; border-collapse: collapse; }
th { text-align: left; padding: 12px 15px; border-bottom: 2px solid #eee; font-size: 0.8rem; background: #fafafa; white-space: nowrap; }
td { padding: 12px 15px; border-bottom: 1px solid #f0f0f0; font-size: 0.85rem; }
.col-sql-text { min-width: 400px; max-width: 800px; font-family: 'Consolas', monospace; color: #2563eb; background: #f8fafc; word-break: break-all; white-space: pre-wrap; }
.stats-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 25px; background: white; padding: 20px; border-radius: 10px; }
.custom-select { padding: 8px 15px; border-radius: 5px; border: 1px solid #ddd; }
.font-bold { font-weight: bold; color: #348ddb; }
</style>