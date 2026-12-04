"""Dựng dữ liệu DB demo qua API thật của BE: đi đúng luật nghiệp vụ và ghi nhật ký như thao tác của người dùng.

Dùng: python dung-demo.py <lệnh>
  tai-khoan   tạo tài khoản demo cho 4 vai trò (đã có thì bỏ qua)
  du-lieu     tạo metadata và 6 dự án demo kèm văn bản ở mọi trạng thái (dự án trùng tên đã có thì bỏ qua)

Biến môi trường (không ghi mật khẩu vào repo):
  DEMO_API             địa chỉ BE, mặc định http://localhost:5265
  DEMO_ADMIN_PASSWORD  mật khẩu tài khoản admin (SuperAdmin do seeder tạo)
  DEMO_PASSWORD        mật khẩu đặt cho mọi tài khoản demo

BE phải trỏ DB demo. Tạo tài khoản và job hạn dự án có gửi mail: lúc dựng nên trỏ Email:Smtp của BE vào SMTP giả.
Cần: pip install openpyxl
"""
import sys

from demo_api import CODE_FOUND, ApiError, call, require_env
from demo_du_lieu import build_data

# (tên đăng nhập, họ tên, vai trò); email dùng tên miền example.com để không gửi nhầm tới người thật
ACCOUNTS = [
    ('admin.lan', 'Trần Thị Lan', 'Admin'),
    ('leader.minh', 'Lê Quang Minh', 'Leader'),
    ('leader.ha', 'Phạm Thu Hà', 'Leader'),
    ('data.an', 'Nguyễn Văn An', 'Data'),
    ('data.binh', 'Hoàng Thị Bình', 'Data'),
    ('data.cuong', 'Đỗ Mạnh Cường', 'Data'),
    ('qa.dung', 'Vũ Thị Dung', 'QA'),
    ('qa.giang', 'Bùi Hương Giang', 'QA'),
]


def create_accounts():
    password = require_env('DEMO_PASSWORD')
    role_ids = {role['name']: role['id'] for role in call('admin', 'GET', 'auth/role/dropdown')}
    for user_name, full_name, role in ACCOUNTS:
        try:
            call('admin', 'POST', 'auth/user', {'userName': user_name, 'fullName': full_name, 'email': f'{user_name}@example.com',
                                                'password': password, 'passwordConfirm': password, 'isRandomPassword': False,
                                                'roleId': [role_ids[role]]})
            print(f'Đã tạo {user_name} ({role})')
        except ApiError as error:
            if error.code != CODE_FOUND:
                raise
            print(f'Đã có {user_name}, bỏ qua')


COMMANDS = {'tai-khoan': create_accounts, 'du-lieu': build_data}

if __name__ == '__main__':
    if len(sys.argv) != 2 or sys.argv[1] not in COMMANDS:
        sys.exit(__doc__)
    COMMANDS[sys.argv[1]]()
