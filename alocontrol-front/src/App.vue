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
          <div class="nav-item">
            <span class="icon">⚙️</span>
            <span v-if="!isCollapsed" class="nav-text">Configuración</span>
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
              <div class="card-border" :style="{ backgroundColor: kpi.color }"></div>
              <div class="card-content">
                <div class="card-info-top">
                  <span class="icon-small">{{ kpi.icono }}</span>
                  <h3 :style="{ color: kpi.color }">{{ kpi.titulo }}</h3>
                </div>
                <p class="value-display">{{ kpi.valor }}</p>
              </div>
            </div>
          </div>

          <div v-if="!loading && kpisTabulares.length > 0" class="tables-container">
            <section v-for="tabla in kpisTabulares" :key="tabla.titulo" class="individual-table-section">
              <div class="table-header clickable" :style="{ borderLeft: '8px solid ' + tabla.color }" @click="toggleTabla(tabla.titulo)">
                <div class="header-title-group">
                  <span class="icon-table">{{ tabla.icono }}</span>
                  <h2 style="color: #1e293b">{{ tabla.titulo }}</h2>
                  <span class="badge">{{ tabla.datos.length }} registros</span>
                </div>
                <span class="toggle-icon">
                  {{ tablasExpandidas[tabla.titulo] ? '▼ Ocultar' : '▶ Ver detalles' }}
                </span>
              </div>
              
              <transition name="slide-fade">
                <div v-show="tablasExpandidas[tabla.titulo]" class="table-scroll">
                  <table class="desktop-table">
                    <thead>
                      <tr>
                        <th v-for="(val, col) in tabla.datos[0]" :key="col" :style="{ color: tabla.color }">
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
                  <th style="min-width: 200px;">TABLA</th>
                  <th style="min-width: 150px;">TOTAL FILAS</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="item in tablasEstadisticas" :key="item.tabla">
                  <td style="min-width: 200px;">{{ item.tabla }}</td>
                  <td class="font-bold" style="min-width: 150px;">{{ item.totalFilas.toLocaleString() }}</td>
                </tr>
                <tr v-if="tablasEstadisticas.length === 0">
                  <td colspan="2" class="text-center" style="padding: 40px; color: #64748b;">
                    No hay datos para mostrar. Seleccione una base de datos del desplegable superior para ver sus tablas.
                  </td>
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
import { ref, onMounted } from 'vue';

const isDarkMode = ref(false);
const isCollapsed = ref(false);
const loading = ref(false);
const kpisSimples = ref<any[]>([]);
const kpisTabulares = ref<any[]>([]);
const tablasExpandidas = ref<Record<string, boolean>>({});
const vistaActual = ref('panel');
const basesDeDatos = ref<string[]>([]);
const dbSeleccionada = ref('');
const tablasEstadisticas = ref<any[]>([]);

const toggleTabla = (titulo: string) => {
  tablasExpandidas.value[titulo] = !tablasExpandidas.value[titulo];
};

const formatearDato = (valor: any) => {
  if (valor === null || valor === undefined) return "-";
  const regexFecha = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}/;
  if (typeof valor === 'string' && regexFecha.test(valor)) {
    const fecha = new Date(valor);
    if (!isNaN(fecha.getTime())) {
      return fecha.toLocaleString('es-ES', {
        day: '2-digit', month: '2-digit', year: 'numeric',
        hour: '2-digit', minute: '2-digit', second: '2-digit'
      });
    }
  }
  return valor;
};

const cargarDashboard = async () => {
  loading.value = true;
  try {
    const respuesta = await fetch('http://localhost:5080/api/kpi/todo-configurado');
    const paquetes = await respuesta.json();
    const simples: any[] = [];
    const tabulares: any[] = [];

    paquetes.forEach((paquete: any) => {
      const config = paquete.configuracion;
      const datos = paquete.datos;
      if (datos && datos.length > 0) {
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
  } catch (e) { console.error("Error:", e); } finally { loading.value = false; }
};

const cargarListaDB = async () => {
    try {
        const res = await fetch('http://localhost:5080/api/database/list');
        if (!res.ok) throw new Error("Fallo en el servidor");
        basesDeDatos.value = await res.json();
    } catch (e) {
        console.error("Error cargando BD:", e);
    }
};

const cargarTablasPorDB = async () => {
    if (!dbSeleccionada.value) return;
    tablasEstadisticas.value = []; // Limpiamos la tabla antes de cargar
    try {
        const res = await fetch(`http://localhost:5080/api/database/stats/${dbSeleccionada.value}`);
        if (!res.ok) throw new Error("Fallo al obtener tablas");
        tablasEstadisticas.value = await res.json();
    } catch (e) {
        console.error("Error cargando tablas:", e);
    }
};

onMounted(() => {
    cargarDashboard();
    cargarListaDB(); 
});
</script>

<style>
body { margin: 0 !important; padding: 0 !important; }
</style>

<style scoped>
/* Mantengo todos tus estilos originales */
.app-container { display: flex; flex-direction: column; height: 100vh; overflow: hidden; font-family: 'Segoe UI', sans-serif; }
.light-theme { background-color: #f5fbf9; color: #1e293b; }
.dark-theme { background-color: #1c2143; color: #f8fafc; }

.top-header { padding: 0 25px; height: 65px; display: flex; align-items: center; justify-content: space-between; color: white; z-index: 10; }
.light-theme .top-header, .light-theme .sidebar { background-color: #348ddb; }
.dark-theme .top-header, .dark-theme .sidebar { background-color: #2f5972; }

.main-logo { height: 40px; background: white; border-radius: 8px; padding: 4px; }
.theme-btn { cursor: pointer; border: 1px solid rgba(255,255,255,0.4); background: transparent; color: white; padding: 6px 12px; border-radius: 20px; }

.main-layout { display: flex; flex: 1; overflow: hidden; }
.sidebar { transition: width 0.3s; color: white; }
.sidebar.expanded { width: 240px; }
.sidebar.collapsed { width: 70px; }
.toggle-btn { width: 100%; padding: 15px 0; background: rgba(0,0,0,0.1); color: white; border: none; cursor: pointer; }
.nav-item { display: flex; align-items: center; padding: 15px 20px; }
.icon { color: #5dcad1; font-size: 1.4rem; min-width: 30px; }

.main-content { flex: 1; padding: 20px; overflow-y: auto; box-sizing: border-box; width: 100%; }

.workspace-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(280px, 1fr)); gap: 20px; margin-bottom: 30px; }

.individual-table-section { background: white; border-radius: 10px; margin-bottom: 20px; box-shadow: 0 2px 5px rgba(0,0,0,0.05); overflow: hidden; }
.dark-theme .individual-table-section { background: #1c2143; border: 1px solid #334155; }

.table-header { padding: 15px 20px; display: flex; justify-content: space-between; align-items: center; background: #a6b6f8; color: #1e293b; cursor: pointer; }
.header-title-group { display: flex; flex-direction: row; align-items: center; gap: 15px; }
.header-title-group h2 { margin: 0; font-size: 1.1rem; font-weight: 700; }
.badge { background: white; padding: 2px 10px; border-radius: 20px; font-size: 0.75rem; font-weight: bold; }

.table-scroll { overflow-x: auto; width: 100%; }
.desktop-table { width: 100%; border-collapse: collapse; table-layout: auto; }

th { text-align: left; padding: 12px 15px; border-bottom: 2px solid #eee; font-size: 0.8rem; background: #fafafa; white-space: nowrap; }
.dark-theme th { background: #242b54; border-bottom-color: #444; color: #5dcad1; }

td { padding: 12px 15px; border-bottom: 1px solid #f0f0f0; font-size: 0.85rem; word-break: break-all; line-height: 1.4; }
.dark-theme td { border-bottom-color: #334155; }

/* Ajuste específico para que las columnas de estadísticas no se estiren al infinito */
.stats-container td { min-width: auto; max-width: none; word-break: normal; }

.card-kpi { background: #a6b6f8; border-radius: 12px; display: flex; height: 120px; overflow: hidden; color: #1e293b; }
.card-border { width: 8px; }
.card-content { padding: 15px; flex: 1; display: flex; flex-direction: column; justify-content: center; }

.slide-fade-enter-active, .slide-fade-leave-active { transition: all 0.3s; }
.slide-fade-enter-from, .slide-fade-leave-to { transform: translateY(-10px); opacity: 0; }
.loading-state { text-align: center; padding: 40px; color: #64748b; }

.stats-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 25px; background: white; padding: 20px; border-radius: 10px; box-shadow: 0 2px 8px rgba(0,0,0,0.05); }
.dark-theme .stats-header { background: #242b54; }

.custom-select { padding: 8px 15px; border-radius: 5px; border: 1px solid #ddd; margin-left: 10px; font-size: 1rem; background: white; }
.font-bold { font-weight: bold; color: #348ddb; }
.card-table { background: white; border-radius: 10px; padding: 10px; }
.dark-theme .card-table { background: #1c2143; }
</style>