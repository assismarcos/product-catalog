import { createRouter, createWebHistory } from 'vue-router'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    {
      path: '/',
      name: 'storefront',
      component: () => import('@/views/StorefrontView.vue'),
    },
  ],
})

export default router
