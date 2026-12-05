"""Kế hoạch dữ liệu demo và các bước dựng qua API: metadata, 6 dự án phủ 4 trạng thái, thành viên + đơn giá, import Excel (PDF công khai
datn/pdf/), chia phiếu, nhập liệu, chấm QA, nghiệm thu / hết hạn. Dự án đã có (trùng tên) thì bỏ qua cả dự án, nên lần chạy bị ngắt
giữa một dự án để lại dự án dở: xoá dự án đó (Admin, màn Dự án) rồi chạy lại."""
import io
import json
import os
import uuid

from openpyxl import Workbook

from demo_api import ApiError, call, upload, wait_task

HERE = os.path.dirname(os.path.abspath(__file__))
SAMPLES = json.load(open(os.path.join(HERE, 'van-ban-mau.json'), encoding='utf-8'))
ADMIN = 'admin.lan'
QA_PASSED, QA_FAILED = 1, 2
FIXED_COLUMNS = ['Tên file', 'Hồ sơ', 'Hộp', 'Link', 'Số trang']
PRICES = {'Data': (300, 250), 'QA': (1000, 800)}  # (giá công ty, giá thực nhận) mỗi trường / lượt chấm
RETURN_REASON = 'Số hiệu không khớp bản gốc'

# Metadata: tên trường theo thứ tự; trường danh mục khai (tên, giá trị)
METADATA = {
    'Công văn': {'fields': ['Số ký hiệu', 'Ngày văn bản', 'Trích yếu', 'Cơ quan ban hành'],
                 'enum': ('Thời hạn bảo quản', ['Vĩnh viễn', '70 năm', '50 năm', '20 năm', '10 năm'])},
    'Quyết định': {'fields': ['Số quyết định', 'Ngày ký', 'Người ký', 'Trích yếu']},
    'Hồ sơ cán bộ': {'fields': ['Họ và tên', 'Ngày sinh', 'Chức vụ', 'Đơn vị công tác']},
}

# Dự án: hộp = (hộp, số văn bản, người nhập, số văn bản người nhập đã kiểm); QA chấm theo thứ tự văn bản đã kiểm: passed Đạt rồi returned Trả lại.
# end: 'finish' = Admin hoàn tất nghiệm thu (dự án đã tự vào nghiệm thu), 'expire' = chạy job hạn dự án (ngày kết thúc đã qua)
PROJECTS = [
    {'name': 'Số hoá hồ sơ lưu trữ UBND huyện Gia Lâm năm 2026', 'metadata': 'Công văn', 'qa': True, 'dates': ('2026-12-01', '2027-01-31'),
     'leader': 'leader.minh', 'boxes': [('Hộp Đ05', 10, 'data.an', 10), ('Hộp Đ06', 10, 'data.binh', 6)], 'qa_user': 'qa.dung', 'passed': 11, 'returned': 2},
    {'name': 'Số hoá quyết định Sở Nội vụ Hà Nội năm 2026', 'metadata': 'Quyết định', 'qa': False, 'dates': ('2026-12-01', '2027-02-28'),
     'leader': 'leader.minh', 'boxes': [('Hộp 12', 6, 'data.cuong', 6), ('Hộp 13', 6, 'data.binh', 6)], 'end': 'finish'},
    {'name': 'Số hoá hồ sơ cán bộ Sở Tài chính Hà Nội', 'metadata': 'Hồ sơ cán bộ', 'qa': True, 'dates': ('2026-10-01', '2027-03-31'),
     'leader': 'leader.ha', 'boxes': [('Hộp 14', 8, 'data.cuong', 8), ('Hộp 15', 8, 'data.an', 8)], 'qa_user': 'qa.giang', 'passed': 16, 'returned': 0},
    {'name': 'Số hoá công văn đi UBND quận Long Biên năm 2025', 'metadata': 'Công văn', 'qa': False, 'dates': ('2025-09-01', '2026-11-30'),
     'leader': 'leader.ha', 'boxes': [('Hộp 26', 8, 'data.cuong', 8), ('Hộp 28', 6, 'data.an', 3)], 'end': 'expire'},
    {'name': 'Số hoá quyết định khen thưởng Sở Nội vụ năm 2026', 'metadata': 'Quyết định', 'qa': True, 'dates': ('2026-11-15', '2027-04-30'),
     'leader': 'leader.minh', 'boxes': [('Hộp 02', 10, 'data.an', 8), ('Hộp 03', 10, 'data.binh', 4)], 'qa_user': 'qa.dung', 'passed': 6, 'returned': 2},
    {'name': 'Số hoá công văn đến UBND huyện Đông Anh năm 2026', 'metadata': 'Công văn', 'qa': False, 'dates': ('2026-12-01', '2027-06-30'),
     'leader': 'leader.ha', 'boxes': [('Hộp 33', 15, 'data.cuong', 3)]},
]

SUMMARIES = ['Về việc triển khai kế hoạch chuyển đổi số', 'Về việc báo cáo kết quả thu ngân sách quý I', 'Về việc tổ chức tiếp công dân định kỳ',
             'Về việc rà soát hồ sơ đất đai tồn đọng', 'Về việc phòng chống thiên tai mùa mưa bão', 'Về việc bổ nhiệm công chức lãnh đạo phòng',
             'Về việc nâng bậc lương thường xuyên', 'Về việc khen thưởng tập thể năm 2025']
PEOPLE = ['Nguyễn Đức Thắng', 'Trần Văn Hùng', 'Lê Thị Thu Hằng', 'Phạm Minh Tuấn', 'Đặng Thị Mai']
VALUES = {
    'Số ký hiệu': lambda i: f'{120 + i}/UBND-VP', 'Ngày văn bản': lambda i: f'{i % 27 + 1:02d}/{i % 9 + 1:02d}/2025',
    'Trích yếu': lambda i: SUMMARIES[i % len(SUMMARIES)], 'Cơ quan ban hành': lambda i: 'Ủy ban nhân dân huyện',
    'Thời hạn bảo quản': lambda i: METADATA['Công văn']['enum'][1][i % 5],
    'Số quyết định': lambda i: f'{1500 + i}/QĐ-SNV', 'Ngày ký': lambda i: f'{i % 27 + 1:02d}/{i % 9 + 1:02d}/2025',
    'Người ký': lambda i: PEOPLE[i % len(PEOPLE)],
    'Họ và tên': lambda i: PEOPLE[(i + 2) % len(PEOPLE)], 'Ngày sinh': lambda i: f'{i % 27 + 1:02d}/{i % 12 + 1:02d}/19{70 + i % 25}',
    'Chức vụ': lambda i: ['Chuyên viên', 'Phó trưởng phòng', 'Trưởng phòng'][i % 3], 'Đơn vị công tác': lambda i: 'Sở Tài chính Hà Nội',
}


def by_name(items):
    return {item['name']: item['id'] for item in items}


def ensure_metadata():
    # Tạo metadata + trường (bật Tính tiền) + trường danh mục; trả {tên: (id, {tên trường: id})}
    result = {}
    for name, spec in METADATA.items():
        if name not in by_name(call(ADMIN, 'GET', 'construction/document-type/dropdown')):
            call(ADMIN, 'POST', 'construction/document-type', {'name': name, 'defaultView': 1})
            print(f'Tạo metadata {name}', flush=True)
        type_id = by_name(call(ADMIN, 'GET', 'construction/document-type/dropdown'))[name]
        fields = by_name(call(ADMIN, 'GET', f'construction/document-type/{type_id}/document-fields'))
        wanted = [(field, None) for field in spec['fields']] + ([spec['enum']] if 'enum' in spec else [])
        for field, enum_values in wanted:
            if field in fields:
                continue
            enum_id = call(ADMIN, 'POST', f'construction/document-type/{type_id}/enum', {'name': field, 'values': enum_values}) if enum_values else None
            call(ADMIN, 'POST', 'construction/document-field', {
                'documentTypeId': type_id, 'name': field, 'field': field, 'fieldType': 'enum' if enum_id else 'string', 'enumId': enum_id,
                'fieldImport': field, 'isShow': True, 'isChargeable': True, 'isFieldOcr': False})
        result[name] = (type_id, by_name(call(ADMIN, 'GET', f'construction/document-type/{type_id}/document-fields')))
    return result


def user_id(project_id, type_id, user_name, role):
    candidates = call(ADMIN, 'GET', f'operation/project/{project_id}/member/candidates',
                      query={'documentTypeId': type_id, 'role': role, 'keyword': user_name, 'pageNumber': 1, 'pageSize': 10})['items']
    return next(c['userId'] for c in candidates if c['userName'] == user_name)


def add_members(spec, project_id, type_id):
    # Admin thêm Leader; Leader thêm Data / QA của mình; Admin đặt giá công ty + giá thực nhận
    leader = spec['leader']
    call(ADMIN, 'POST', f'operation/project/{project_id}/leader', {'documentTypeId': type_id, 'userIds': [user_id(project_id, type_id, leader, 'Leader')]})
    staff = {(user, 'Data') for _, _, user, _ in spec['boxes']} | ({(spec['qa_user'], 'QA')} if spec['qa'] else set())
    users = [{'userId': user_id(project_id, type_id, user, role), 'role': role} for user, role in sorted(staff)]
    call(leader, 'POST', f'operation/project/{project_id}/member', {'documentTypeId': type_id, 'users': users, 'staffGroupIds': []})
    members = call(ADMIN, 'GET', f'operation/project/{project_id}/member/paging', query={'documentTypeId': type_id, 'pageNumber': 1, 'pageSize': 50})['items']
    items = [{'memberId': m['id'], 'companyPrice': PRICES[m['role']][0], 'actualPrice': PRICES[m['role']][1]} for m in members if m['role'] in PRICES]
    call(ADMIN, 'PUT', f'operation/project/{project_id}/member/price', {'items': items})


def import_documents(spec, project_id, type_id, fields):
    # Leader import Excel "Thêm mới": cột cố định + cột mỗi trường (để trống, Data nhập sau)
    leader = spec['leader']
    rows = [sample for box, count, _, _ in spec['boxes'] for sample in [s for s in SAMPLES if s['box'] == box][:count]]
    book = Workbook()
    sheet = book.active
    headers = FIXED_COLUMNS + list(fields)
    sheet.append(headers)
    for sample in rows:
        sheet.append([sample['file'], sample['profile'], sample['box'], sample['url'], sample['pages']])
    content = io.BytesIO()
    book.save(content)
    uploaded = upload(leader, 'construction/submission/import/excel/upload', 'danh-sach-van-ban.xlsx', content.getvalue())
    pair = {'projectId': project_id, 'documentTypeId': type_id}
    matched = call(leader, 'POST', 'construction/submission/import/field-mapping/match', {**pair, 'headers': headers, 'startColumn': 1})
    call(leader, 'PUT', 'construction/submission/import/field-mapping', {**pair, 'headers': headers, 'startColumn': 1, 'fields': [
        {'documentFieldId': m['documentFieldId'], 'fieldImport': headers[m['matchedColumnIndex']], 'columnIndex': m['matchedColumnIndex']} for m in matched]})
    body = {**pair, 'fileColumnImport': 'Tên file', 'linkColumnImport': 'Link', 'profileRange': 'Hồ sơ', 'box': 'Hộp', 'pageCountColumn': 'Số trang',
            'startColumn': 1, 'fileKey': uploaded['fileKey'], 'sheetName': uploaded['sheets'][0]['sheetName'], 'requestId': str(uuid.uuid4())}
    job = call(leader, 'POST', 'construction/submission/import/excel/append', body)
    wait_task(leader, f"construction/submission/import/excel/job/{job['jobId']}")
    return call(ADMIN, 'GET', 'construction/submission/paging', query={**pair, 'pageNumber': 1, 'pageSize': 200})['items']


def assign(spec, project_id, type_id, role, user_name, boxes):
    # Ứng viên không còn chứa người đã là thành viên: id người nhận lấy từ danh sách thành viên của cặp
    members = call(ADMIN, 'GET', f'operation/project/{project_id}/member/paging', query={'documentTypeId': type_id, 'pageNumber': 1, 'pageSize': 50})['items']
    assignee = next(m['userId'] for m in members if m['userName'] == user_name)
    body = {'role': role, 'assigneeUserId': assignee, 'items': [{'box': box, 'profileRange': None} for box in boxes]}
    call(spec['leader'], 'POST', f'operation/project/{project_id}/document-type/{type_id}/assignment', body)


def work(spec, project_id, type_id, fields, documents):
    # Chia phiếu theo hộp → Data nhập liệu → giao QA phụ trách các hộp → QA chấm Đạt / Trả lại
    checked = []
    for box, _, user_name, check_count in spec['boxes']:
        assign(spec, project_id, type_id, 'Data', user_name, [box])
        for index, document in enumerate([d for d in documents if d['box'] == box][:check_count]):
            datas = [{'documentFieldId': field_id, 'data': VALUES[name](len(checked) + index)} for name, field_id in fields.items()]
            call(user_name, 'PUT', 'construction/submission/check', {'id': document['id'], 'projectId': project_id, 'documentTypeId': type_id, 'datas': datas})
        checked += [d for d in documents if d['box'] == box][:check_count]
    if not spec['qa'] or not checked:
        return
    assign(spec, project_id, type_id, 'QA', spec['qa_user'], sorted({d['box'] for d in checked}))
    reviewed = checked[:spec['passed'] + spec['returned']]
    first_field = next(iter(fields.values()))
    for index, document in enumerate(reviewed):
        failed = index >= spec['passed']
        call(spec['qa_user'], 'PUT', 'construction/submission/qa', {
            'id': document['id'], 'projectId': project_id, 'documentTypeId': type_id, 'result': QA_FAILED if failed else QA_PASSED,
            'reason': RETURN_REASON if failed else None, 'wrongDocumentFieldIds': [first_field] if failed else []})


def close(spec, project_id):
    if spec.get('end') == 'finish':
        call(ADMIN, 'POST', f'construction/project/{project_id}/acceptance/finish', {'isForced': False})
    elif spec.get('end') == 'expire':
        call(ADMIN, 'POST', 'construction/project/deadline-check/run')


def build_data():
    metadata = ensure_metadata()
    existing = by_name(call(ADMIN, 'GET', 'construction/project/dropdown'))
    for spec in PROJECTS:
        if spec['name'] in existing:
            print(f'Đã có dự án {spec["name"]}, bỏ qua', flush=True)
            continue
        type_id, fields = metadata[spec['metadata']]
        started, ended = spec['dates']
        project = call(ADMIN, 'POST', 'construction/project', {'name': spec['name'], 'startedAt': started, 'endedAt': ended, 'isQaEnabled': spec['qa'],
                                                              'isGoogleSheetEnabled': False, 'documentTypeIds': [type_id]})
        print(f'Dựng dự án {spec["name"]}...', flush=True)
        try:
            add_members(spec, project['id'], type_id)
            documents = import_documents(spec, project['id'], type_id, fields)
            work(spec, project['id'], type_id, fields, documents)
            close(spec, project['id'])
        except ApiError as error:
            raise SystemExit(f'Dựng dự án {spec["name"]} lỗi: {error}') from error
        print(f'Đã dựng dự án {spec["name"]}', flush=True)
