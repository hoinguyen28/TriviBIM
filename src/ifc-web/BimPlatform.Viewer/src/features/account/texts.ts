const vi = {
  accountTitle: 'Tài khoản của tôi',
  changePassword: 'Đổi mật khẩu',
  currentPassword: 'Mật khẩu hiện tại',
  repeatPassword: 'Nhập lại mật khẩu mới',
  currentPasswordWrong: 'Mật khẩu hiện tại không đúng.',
  repeatDiffers: 'Hai lần nhập mật khẩu mới không giống nhau.',
  passwordChanged: 'Đã đổi mật khẩu. Các thiết bị khác đã bị đăng xuất.',
  devices: 'Thiết bị',
  devicesHint: 'Các máy đăng nhập từ add-in Revit bằng tài khoản này.',
  noDevices: 'Chưa có thiết bị nào.',
  deviceCreated: 'Đăng nhập lúc: {time}',
  deviceExpires: 'Hết hạn: {time}',
  removeDevice: 'Gỡ {name}',
  removeDeviceQuestion: 'Gỡ thiết bị "{name}"? Muốn dùng tiếp thì phải đăng nhập lại trên máy đó.',
}

const en: Record<keyof typeof vi, string> = {
  accountTitle: 'My account',
  changePassword: 'Change password',
  currentPassword: 'Current password',
  repeatPassword: 'Repeat new password',
  currentPasswordWrong: 'The current password is wrong.',
  repeatDiffers: 'The two new passwords are not the same.',
  passwordChanged: 'Your password is changed. Your other devices were signed out.',
  devices: 'Devices',
  devicesHint: 'Computers that are signed in with this account from the Revit add-in.',
  noDevices: 'There are no devices.',
  deviceCreated: 'Signed in: {time}',
  deviceExpires: 'Ends: {time}',
  removeDevice: 'Remove {name}',
  removeDeviceQuestion: 'Remove the device "{name}"? It must sign in again to go on.',
}

export default { vi, en }
