import axios from 'axios'

const http = axios.create({
  baseURL: '/api',
  timeout: 10000
})

let isRefreshing = false

// 请求拦截器：自动带上 token
http.interceptors.request.use(config => {
  const token = localStorage.getItem('token')
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

// 响应拦截器：401 时尝试用刷新令牌续期，失败再跳登录
http.interceptors.response.use(
  response => response,
  async error => {
    const status = error.response?.status
    const original = error.config

    // 仅对尚未重试过的 401 尝试刷新
    if (status === 401 && !original._retry) {
      const refreshToken = localStorage.getItem('refreshToken')
      const user = JSON.parse(localStorage.getItem('user') || 'null')

      if (refreshToken && user?.guid && !isRefreshing) {
        original._retry = true
        isRefreshing = true
        try {
          // 用裸 axios 调用，避免被本拦截器递归处理
          const res = await axios.post('/api/rpc/auth/refresh', {
            refreshToken,
            userGuid: user.guid
          })
          const data = res.data
          localStorage.setItem('token', data.token)
          localStorage.setItem('refreshToken', data.refreshToken)
          original.headers.Authorization = `Bearer ${data.token}`
          return http(original)
        } catch (e) {
          clearLocalAuth()
          window.location.href = '/'
          return Promise.reject(error)
        } finally {
          isRefreshing = false
        }
      }
    }

    if (status === 401) {
      clearLocalAuth()
      window.location.href = '/'
    }
    return Promise.reject(error)
  }
)

function clearLocalAuth() {
  localStorage.removeItem('token')
  localStorage.removeItem('refreshToken')
  localStorage.removeItem('user')
}

export default http
