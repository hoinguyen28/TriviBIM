const vi = {
  signInTitle: 'Đăng nhập',
  signIn: 'Đăng nhập',
  signOut: 'Đăng xuất',
  userName: 'Tên đăng nhập',
  password: 'Mật khẩu',
  userNameMissing: 'Hãy nhập tên đăng nhập.',
  passwordMissing: 'Hãy nhập mật khẩu.',
  signInRefused: 'Tên đăng nhập hoặc mật khẩu không đúng. Nhập sai quá nhiều lần thì tài khoản bị khóa một lúc.',
  signOutFailed: 'Chưa đăng xuất được, phiên làm việc vẫn còn. Hãy thử lại.',
  sessionCheckTitle: 'Đang kiểm tra phiên làm việc',
  sessionUnknown: 'Không kiểm tra được phiên làm việc vì server không trả lời.',
  openLocalFile: 'Xem file IFC trên máy, không cần đăng nhập',
  mainMenu: 'Menu chính',
  navProjects: 'Dự án',
  navUsers: 'Các tài khoản',
  navAccount: 'Tài khoản của tôi',
}

const en: Record<keyof typeof vi, string> = {
  signInTitle: 'Sign in',
  signIn: 'Sign in',
  signOut: 'Sign out',
  userName: 'User name',
  password: 'Password',
  userNameMissing: 'Enter your user name.',
  passwordMissing: 'Enter your password.',
  signInRefused: 'The user name or the password is wrong. Too many failed tries lock an account for a while.',
  signOutFailed: 'You could not be signed out, your session goes on. Try again.',
  sessionCheckTitle: 'Checking your session',
  sessionUnknown: 'Your session could not be checked because the server does not answer.',
  openLocalFile: 'View an IFC file on this computer without an account',
  mainMenu: 'Main menu',
  navProjects: 'Projects',
  navUsers: 'Accounts',
  navAccount: 'My account',
}

export default { vi, en }
