import { createContext, useContext, useState } from 'react'
import { auth } from '../api/bimApi'

const AuthContext = createContext(null)

export function AuthProvider({ children }) {
  const [token, setToken] = useState(() => localStorage.getItem('bim_token'))

  const login = async (username, password) => {
    const data = await auth.login(username, password)
    setToken(data.token)
    return data
  }

  const logout = () => {
    auth.logout()
    setToken(null)
  }

  return (
    <AuthContext.Provider value={{ token, isLoggedIn: !!token, login, logout }}>
      {children}
    </AuthContext.Provider>
  )
}

export function useAuth() {
  return useContext(AuthContext)
}
