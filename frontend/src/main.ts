import { createApp } from 'vue'
// Library CSS first, then the theme, so the theme's variables win (DD-03 §4).
import 'element-plus/dist/index.css'
import './styles/tokens.css'
import './styles/element-theme.css'
import './styles/base.css'
import App from './App.vue'
import router from './router'

const app = createApp(App)

app.use(router)

app.mount('#app')
