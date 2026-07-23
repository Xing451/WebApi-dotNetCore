import http from './http.js'

export function getAll() {
  return http.post('/todos/getAll')
}

export function getById(id) {
  return http.get(`/todos/getById/${id}`)
}

export function create(title, dueBy, isComplete = false) {
  return http.post('/todos/create', { title, dueBy, isComplete })
}

export function update(id, title, dueBy, isComplete) {
  return http.post('/todos/update', { id, title, dueBy, isComplete })
}

export function remove(id) {
  return http.post('/todos/delete', { id })
}
