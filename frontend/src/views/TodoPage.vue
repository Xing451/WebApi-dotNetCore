<template>
  <div>
    <!-- 顶部栏 -->
    <div class="header">
      <h1>我的 Todo</h1>
      <div class="user-info">
        <span>{{ userName }}</span>
        <button class="logout-btn" @click="logout">退出</button>
      </div>
    </div>

    <!-- 新建输入框 -->
    <div class="card" style="margin-bottom: 16px; display: flex; gap: 8px;">
      <input
        v-model="newTitle"
        placeholder="输入新的待办事项..."
        @keyup.enter="addTodo"
      />
      <button class="btn-small" :disabled="!newTitle.trim()" @click="addTodo">
        添加
      </button>
    </div>

    <!-- 列表 -->
    <div v-if="loading" style="text-align: center; color: #999; padding: 40px;">
      加载中...
    </div>

    <div v-else-if="todos.length === 0" style="text-align: center; color: #999; padding: 40px;">
      暂无待办事项
    </div>

    <div v-else class="card" style="padding: 8px 16px;">
      <div
        v-for="todo in todos"
        :key="todo.id"
        style="display: flex; align-items: center; gap: 8px; padding: 10px 0; border-bottom: 1px solid #f0f0f0;"
        :style="{ borderBottom: todo.id === todos[todos.length - 1]?.id ? 'none' : '1px solid #f0f0f0' }"
      >
        <input
          type="checkbox"
          :checked="todo.isComplete"
          @change="toggleTodo(todo)"
          style="width: auto;"
        />

        <span
          style="flex: 1;"
          :style="{ textDecoration: todo.isComplete ? 'line-through' : 'none', color: todo.isComplete ? '#999' : '#333' }"
        >
          {{ todo.title }}
        </span>

        <button class="btn-danger" @click="deleteTodo(todo.id)">删除</button>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { getAll, create, remove, update } from '../api/todos.js'
import { logout as logoutApi } from '../api/auth.js'

const router = useRouter()
const todos = ref([])
const newTitle = ref('')
const loading = ref(true)

// 从 localStorage 读取用户信息，兼容 JSON.parse 失败的情况
let userName = ref('')
try {
  const raw = localStorage.getItem('user')
  if (raw) {
    const user = JSON.parse(raw)
    userName.value = user.userName || user.username || ''
  }
} catch {
  // JSON 解析失败就用空
}

async function logout() {
  const user = JSON.parse(localStorage.getItem('user') || 'null')
  try {
    if (user?.guid) await logoutApi(user.guid)
  } catch (e) {
    // 忽略服务端错误，本地清理即可
  }
  localStorage.removeItem('token')
  localStorage.removeItem('refreshToken')
  localStorage.removeItem('user')
  router.push('/')
}

async function loadTodos() {
  loading.value = true
  try {
    const res = await getAll()
    const data = res.data

    // 后端 /todos/getAll 返回 List<Todo>: [{ id, title, isComplete, ... }]
    todos.value = Array.isArray(data) ? data : (data.data || [])
  } catch (err) {
    if (err.response?.status !== 401) {
      alert('加载失败: ' + (err.response?.data?.detail || err.message))
    }
  } finally {
    loading.value = false
  }
}

async function addTodo() {
  const title = newTitle.value.trim()
  if (!title) return

  try {
    const res = await create(title, null)
    const data = res.data

    // 后端 /todos/create 返回单个 Todo 对象: { id, title, ... }
    todos.value.push(data)
    newTitle.value = ''
  } catch (err) {
    alert('创建失败: ' + (err.response?.data?.detail || err.message))
  }
}

async function toggleTodo(todo) {
  try {
    await update(todo.id, todo.title, todo.dueBy, !todo.isComplete)
    todo.isComplete = !todo.isComplete
  } catch (err) {
    alert('更新失败')
  }
}

async function deleteTodo(id) {
  try {
    await remove(id)
    todos.value = todos.value.filter(t => t.id !== id)
  } catch (err) {
    alert('删除失败')
  }
}

onMounted(loadTodos)
</script>
