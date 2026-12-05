"""Gọi API BE cho script dựng demo: đăng nhập (giữ token theo tài khoản), gọi JSON, tải file multipart, chờ tác vụ nền."""
import json
import os
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid

API = os.environ.get('DEMO_API', 'http://localhost:5265')
CLIENT_ID = 'client-web2'
ACCESS_TOKEN_COOKIE = 'sh_access_token'
CODE_SUCCESS = 200
CODE_FOUND = 409
TASK_DONE, TASK_FAILED = 2, 3
_tokens = {}


class ApiError(Exception):
    def __init__(self, path, code, message):
        super().__init__(f'{path}: {code} {message}')
        self.code = code


def require_env(name):
    value = os.environ.get(name)
    if not value:
        sys.exit(f'Thiếu biến môi trường {name}')
    return value


def login(user_name, password=None):
    # Tài khoản admin (seeder) dùng DEMO_ADMIN_PASSWORD, tài khoản demo dùng DEMO_PASSWORD
    if user_name not in _tokens:
        password = password or require_env('DEMO_ADMIN_PASSWORD' if user_name == 'admin' else 'DEMO_PASSWORD')
        body = urllib.parse.urlencode({'username': user_name, 'password': password, 'grant_type': 'password',
                                       'client_id': CLIENT_ID, 'scope': 'openid offline_access'}).encode()
        request = urllib.request.Request(f'{API}/connect/token', body, {'Content-Type': 'application/x-www-form-urlencoded'})
        with urllib.request.urlopen(request) as response:
            cookie = next(h for h in response.headers.get_all('Set-Cookie') if h.startswith(ACCESS_TOKEN_COOKIE + '='))
        _tokens[user_name] = cookie.split(';')[0].split('=', 1)[1]
    return _tokens[user_name]


def _send(user_name, path, data, content_type, method):
    # BE trả lỗi nghiệp vụ bằng HTTP 200 kèm code trong ApiResponse, nên kiểm code chứ không chỉ HTTP status
    request = urllib.request.Request(f'{API}/api/v1/{path}', data, {'Authorization': f'Bearer {login(user_name)}', 'Content-Type': content_type},
                                     method=method)
    try:
        with urllib.request.urlopen(request) as response:
            result = json.loads(response.read() or b'{}')
    except urllib.error.HTTPError as error:
        raise ApiError(path, error.code, error.read().decode(errors='replace')) from error
    if result.get('code') != CODE_SUCCESS:
        raise ApiError(path, result.get('code'), result.get('message'))
    return result.get('data')


def call(user_name, method, path, body=None, query=None):
    if query:
        path = f'{path}?{urllib.parse.urlencode(query, doseq=True)}'
    return _send(user_name, path, json.dumps(body).encode() if body is not None else None, 'application/json', method)


def upload(user_name, path, file_name, content):
    # multipart/form-data một trường "file"
    boundary = uuid.uuid4().hex
    head = (f'--{boundary}\r\nContent-Disposition: form-data; name="file"; filename="{file_name}"\r\n'
            'Content-Type: application/vnd.openxmlformats-officedocument.spreadsheetml.sheet\r\n\r\n').encode()
    return _send(user_name, path, head + content + f'\r\n--{boundary}--\r\n'.encode(), f'multipart/form-data; boundary={boundary}', 'POST')


def wait_task(user_name, path, seconds=300):
    # Hỏi trạng thái tác vụ nền tới khi xong; lỗi thì dừng kèm câu lỗi của BE
    for _ in range(seconds):
        task = call(user_name, 'GET', path)
        if task['status'] == TASK_DONE:
            return task
        if task['status'] == TASK_FAILED:
            raise ApiError(path, TASK_FAILED, task.get('errorMessage'))
        time.sleep(1)
    raise ApiError(path, None, f'Tác vụ chưa xong sau {seconds} giây')
