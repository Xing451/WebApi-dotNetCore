import http from './http.js'

export function login(username, password) {
  return http.post('/rpc/auth/login', { userName: username, password })
}

export function register(username, password, email) {
  return http.post('/rpc/auth/register', { userName: username, password, email })
}
