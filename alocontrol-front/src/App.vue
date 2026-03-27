<template>
  <div class="app-container" :class="{ 'dark-theme': isDarkMode }">
    <header class="top-header">
        <div class="header-left">
 <img src="./assets/logo_amsystem.png" alt="Logo AM System" class="main-logo" />
</div>
      
      <div class="header-center">
        <h1>{{ isDarkMode ? 'Estadísticas Empresas' : 'Estadísticas BD' }}</h1>
      </div>
      
      <div class="header-right">
        <button @click="toggleDarkMode" class="theme-btn">
          {{ isDarkMode ? '☀️' : '🌙' }}
        </button>
        <span class="user-icon">👤</span>
        <span class="logout-icon">↪️</span>
      </div>
    </header>

    <div class="main-layout">
      <aside class="sidebar" :class="{ 'sidebar-collapsed': isCollapsed }">
        <button @click="toggleSidebar" class="toggle-btn">≡</button>
        <nav class="sidebar-nav">
          <div class="nav-item active">
            <span class="icon-box">🗄️</span>
            <span v-if="!isCollapsed" class="nav-text">KPIs SQL</span>
          </div>
          <div class="nav-item">
            <span class="icon-box">📈</span>
            <span v-if="!isCollapsed" class="nav-text">Tendencias</span>
          </div>
        </nav>
      </aside>

      <main class="main-content">
        <div class="workspace-grid">
          <div class="graph-card principal">
             <span class="card-label">📊 Gráfico Grande</span>
          </div>
          <div class="side-graphs">
            <div class="graph-card small">
              <span class="card-label">🍩 Donut</span>
            </div>
            <div class="graph-card small">
              <span class="card-label">📈 Líneas</span>
            </div>
          </div>
        </div>
      </main>
    </div>
  </div>
</template>

<script setup>
import { ref } from 'vue';
const isCollapsed = ref(false);
const isDarkMode = ref(false);

const toggleSidebar = () => isCollapsed.value = !isCollapsed.value;
const toggleDarkMode = () => isDarkMode.value = !isDarkMode.value;
</script>

<style scoped>
/* 🎨 APLICACIÓN DE TUS COLORES EXACTOS */
.app-container {
  /* Modo Claro */
  --bg-fondo: #f5fbf9;
  --escuadra: #348ddb;
  --iconos: #5dcad1;
  --tarjetas: #a6b6f8;
  --texto-base: #1c2143;
  
  display: flex;
  flex-direction: column;
  height: 100vh;
  width: 100vw;
  background-color: var(--bg-fondo);
  color: var(--texto-base);
  font-family: 'Georgia', serif;
  transition: all 0.3s ease;
}

.dark-theme {
  /* Modo Oscuro */
  --bg-fondo: #1c2143;
  --escuadra: #2f5972;
  --iconos: #5dcad1;
  --tarjetas: #a6b6f8;
  --texto-base: #ffffff;
}

/* --- HEADER --- */
.top-header {
  height: 70px;
  background-color: var(--escuadra);
  color: white;
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 20px;
  z-index: 10;
}

.header-left { width: 150px; }
.main-logo {
  height: 50px;           /* Tamaño ideal para tu cabecera */
  width: 50px;            /* Lo hacemos cuadrado */
  background-color: white; /* El fondo blanco circular de tu diseño */
  border-radius: 50%;      /* Recorte circular perfecto */
  padding: 5px;            /* Para que el logo no toque los bordes del círculo */
  object-fit: contain;     /* Para que no se deforme la imagen */
}

.header-center h1 { font-size: 2rem; margin: 0; font-weight: normal; }

.header-right {
  display: flex;
  align-items: center;
  gap: 15px;
  font-size: 1.4rem;
  width: 150px;
  justify-content: flex-end;
}

.theme-btn { background: none; border: none; cursor: pointer; font-size: 1.4rem; }

/* --- SIDEBAR --- */
.main-layout { display: flex; flex: 1; overflow: hidden; }

.sidebar {
  width: 200px;
  background-color: var(--escuadra);
  transition: width 0.3s ease;
  display: flex;
  flex-direction: column;
}

.sidebar.sidebar-collapsed { width: 60px; }

.toggle-btn {
  background: var(--iconos);
  border: none;
  color: white;
  margin: 10px;
  padding: 5px;
  cursor: pointer;
  border-radius: 4px;
  font-size: 1.2rem;
}

.nav-item {
  display: flex;
  align-items: center;
  padding: 15px 20px;
  gap: 15px;
  color: white;
  cursor: pointer;
}

.nav-item .icon-box { color: var(--iconos); font-size: 1.3rem; }
.nav-item.active { background: rgba(255, 255, 255, 0.15); }

/* --- CONTENIDO --- */
.main-content { flex: 1; padding: 30px; }

.workspace-grid { display: flex; gap: 30px; height: 100%; }

.graph-card {
  background-color: var(--tarjetas);
  border-radius: 20px;
  display: flex;
  align-items: center;
  justify-content: center;
  box-shadow: 0 4px 10px rgba(0,0,0,0.1);
}

.graph-card.principal { flex: 2; }
.side-graphs { flex: 1; display: flex; flex-direction: column; gap: 30px; }
.graph-card.small { flex: 1; }

.card-label { color: var(--texto-base); font-weight: bold; }
</style>