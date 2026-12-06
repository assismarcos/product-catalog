<script setup lang="ts">
import { computed } from 'vue'
import { useRoute } from 'vue-router'

const route = useRoute()
const isAdmin = computed(() => route.name === 'admin')
</script>

<template>
  <div class="shell">
    <div class="utility">
      <div><span class="tagline">Commercial printing · </span>{{ isAdmin ? 'Catalog admin' : 'Storefront' }}</div>
      <nav aria-label="Sections">
        <RouterLink to="/" exact-active-class="active">Shop</RouterLink>
        <RouterLink to="/admin" exact-active-class="active">Admin</RouterLink>
      </nav>
    </div>

    <header class="topnav">
      <RouterLink to="/" class="brand" aria-label="Print Catalog">
        <span class="mark" aria-hidden="true"></span>
        <span class="brand-name">Print Catalog</span>
      </RouterLink>
      <!-- Views teleport their own nav controls here (the storefront search box). -->
      <div id="nav-actions" class="nav-actions"></div>
      <span v-if="isAdmin" class="badge">Admin</span>
    </header>

    <main class="container">
      <RouterView />
    </main>

    <footer class="footer"><strong>Print Catalog</strong> · Commercial printing products</footer>
  </div>
</template>

<style scoped>
/* The status bar is fixed, so the page keeps room for it at the bottom. */
.shell {
  display: flex;
  flex-direction: column;
  min-height: 100vh;
  padding-bottom: var(--status-height);
}

.shell > main {
  flex: 1;
  width: 100%;
  padding-bottom: var(--space-xxl);
}

/* Pinned to the top like the status bar at the bottom; above the nav, so the links' enlarged hit area stays clickable. */
.utility {
  position: sticky;
  top: 0;
  z-index: 21;
  display: flex;
  align-items: center;
  justify-content: space-between;
  height: var(--utility-height);
  padding: 0 var(--space-xl);
  background: var(--ink);
  color: var(--on-ink);
  font-size: 14px;
}

.utility nav {
  display: flex;
  height: 100%;
}

.utility a {
  position: relative;
  display: flex;
  align-items: center;
  height: 100%;
  padding: 0 var(--space-sm);
  color: var(--on-ink);
  font-weight: 400;
  opacity: 0.8;
}

/* The strip is 36px by design; the invisible hit area still reaches 44px (DESIGN-hp.md, Touch Targets). */
.utility a::after {
  content: '';
  position: absolute;
  inset: 0 0 -8px;
}

.utility a.active {
  opacity: 1;
  font-weight: 600;
  text-decoration-line: underline;
  text-decoration-color: var(--primary-bright);
  text-decoration-thickness: 2px;
  text-underline-offset: 6px;
}

.topnav {
  position: sticky;
  top: var(--utility-height);
  z-index: 20;
  display: flex;
  align-items: center;
  gap: var(--space-xl);
  height: var(--nav-height);
  padding: 0 var(--space-xxl);
  border-bottom: 1px solid var(--hairline);
  background: var(--canvas);
}

.brand {
  display: flex;
  align-items: center;
  gap: 10px;
  min-height: 44px;
  color: var(--ink);
  font-size: 18px;
  font-weight: 600;
  white-space: nowrap;
}

.mark {
  width: 28px;
  height: 28px;
  background: var(--primary);
  clip-path: polygon(30% 0, 100% 0, 70% 100%, 0 100%);
}

.nav-actions {
  display: flex;
  flex: 1;
  align-items: center;
  justify-content: flex-end;
  gap: var(--space-sm);
  min-width: 0;
}

.badge {
  padding: 2px 10px;
  border: 1px solid var(--ink);
  border-radius: var(--r-lg);
  font-size: 12px;
}

/* Below the utility strip and the sticky nav; Element Plus overlays (drawers, dialogs) cover it. */
.footer {
  position: fixed;
  right: 0;
  bottom: 0;
  left: 0;
  z-index: 20;
  display: flex;
  align-items: center;
  gap: var(--space-xxs);
  height: var(--status-height);
  padding: 0 var(--space-xl);
  background: var(--ink);
  color: var(--steel);
  font-size: 12px;
  white-space: nowrap;
}

.footer strong {
  color: var(--on-ink);
}

@media (max-width: 767px) {
  .utility {
    padding: 0 var(--space-md);
    font-size: 12px;
  }

  .tagline,
  .brand-name {
    display: none;
  }

  .topnav {
    gap: var(--space-sm);
    padding: 0 var(--space-md);
  }

  .footer {
    padding: 0 var(--space-md);
  }
}
</style>
