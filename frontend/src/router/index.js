import { createRouter, createWebHashHistory } from 'vue-router'
import AuthPage from '../views/AuthPage.vue'
import TodoPage from '../views/TodoPage.vue'

const routes = [
  { path: '/', component: AuthPage },
  { path: '/todos', component: TodoPage }
]

const router = createRouter({
  history: createWebHashHistory(),
  routes
})

// 路由守卫：未登录不能访问 /todos
router.beforeEach((to, from, next) => {
  const token = localStorage.getItem('token')
  if (to.path === '/todos' && !token) {
    next('/')
  } else {
    next()
  }
})

export default router
