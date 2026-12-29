const vi = {
  membersTitle: 'Thành viên',
  membersOf: 'Thành viên của {name}',
  memberUserName: 'Tên đăng nhập',
  memberRole: 'Vai trò',
  addMember: 'Thêm thành viên',
  add: 'Thêm',
  roleOf: 'Vai trò của {name}',
  removeNamed: 'Gỡ {name}',
  removeMemberQuestion: 'Gỡ {displayName} ({username}) khỏi dự án này?',
  noMembers: 'Dự án chưa có thành viên nào.',
  unknownAccount: 'Không có tài khoản nào dùng được với tên đăng nhập này.',
  alreadyMember: 'Người này đã là thành viên của dự án.',
  lastManager: 'Dự án phải còn ít nhất một người quản lý. Hãy chọn người quản lý khác trước.',
}

const en: Record<keyof typeof vi, string> = {
  membersTitle: 'Members',
  membersOf: 'Members of {name}',
  memberUserName: 'User name',
  memberRole: 'Role',
  addMember: 'Add member',
  add: 'Add',
  roleOf: 'Role of {name}',
  removeNamed: 'Remove {name}',
  removeMemberQuestion: 'Remove {displayName} ({username}) from this project?',
  noMembers: 'This project has no members yet.',
  unknownAccount: 'There is no usable account with this user name.',
  alreadyMember: 'This person is already a member of the project.',
  lastManager: 'A project needs at least one manager. Choose another manager first.',
}

export default { vi, en }
