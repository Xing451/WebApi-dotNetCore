<template>
  <div class="card" style="margin-top: 80px;">
    <h2 style="text-align: center; margin-bottom: 20px;">
      {{ isLogin ? '登录' : '注册' }}
    </h2>

    <div style="display: flex; flex-direction: column; gap: 12px;">
      <input v-model="username" placeholder="用户名" />
      <input v-model="password" type="password" placeholder="密码" />
      <input v-if="!isLogin" v-model="email" type="email" placeholder="邮箱" />

      <div v-if="message" :class="messageType">{{ message }}</div>

      <button class="btn-primary" :disabled="loading" @click="handleSubmit">
        {{ loading ? '处理中...' : (isLogin ? '登录' : '注册') }}
      </button>
    </div>

    <p style="text-align: center; margin-top: 16px; font-size: 13px; color: #888;">
      <a href="#" @click.prevent="isLogin = !isLogin; message = ''">
        {{ isLogin ? '没有账号？去注册' : '已有账号？去登录' }}
      </a>
    </p>
  </div>
</template>

<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { login, register } from '../api/auth.js'

const router = useRouter()

const isLogin = ref(true)
const username = ref('')
const password = ref('')
const email = ref('')
const message = ref('')
const messageType = ref('error')
const loading = ref(false)

async function handleSubmit() {
  if (!username.value || !password.value) {
    message.value = '用户名和密码不能为空'
    messageType.value = 'error'
    return
  }

  loading.value = true
  message.value = ''

  try {
    if (isLogin.value) {
      // 后端返回: { token, guid, userName }
      const res = await login(username.value, password.value)
      const data = res.data

      // 检查是否是错误响应
      if (data.type || data.detail) {
        message.value = data.detail || data.title || '登录失败'
        messageType.value = 'error'
      } else if (data.token) {
        localStorage.setItem('token', data.token)
        localStorage.setItem('refreshToken', data.refreshToken)
        localStorage.setItem('user', JSON.stringify(data))
        router.push('/todos')
      } else {
        message.value = '登录失败：响应格式异常'
        messageType.value = 'error'
      }
    } else {
      // 后端返回: { userName, email }
      const res = await register(username.value, password.value, email.value)
      const data = res.data

      if (data.type || data.detail) {
        message.value = data.detail || data.title || '注册失败'
        messageType.value = 'error'
      } else {
        message.value = '注册成功，请登录'
        messageType.value = 'success'
        isLogin.value = true
      }
    }
  } catch (err) {
    const detail = err.response?.data?.detail || err.response?.data?.title || err.message
    message.value = detail
    messageType.value = 'error'
  } finally {
    loading.value = false
  }
}
</script>
