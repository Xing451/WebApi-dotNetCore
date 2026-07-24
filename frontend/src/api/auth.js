import http from './http.js'

export function login(username, password) {
  return http.post('/rpc/auth/login', { userName: username, password })
}

export function register(username, password, email) {
  return http.post('/rpc/auth/register', { userName: username, password, email })
}

// 用刷新令牌换取新的访问令牌
export function refresh(refreshToken, userGuid) {
  return http.post('/rpc/auth/refresh', { refreshToken, userGuid })
}

// 登出：使服务端刷新令牌失效
export function logout(userGuid) {
  return http.post('/rpc/auth/logout', { userGuid })
}
