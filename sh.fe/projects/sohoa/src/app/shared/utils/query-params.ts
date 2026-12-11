// Bỏ tham số rỗng trước khi gửi: HttpClient ghi undefined thành chuỗi "undefined" và BE nhận chuỗi rỗng
export function toQueryParams<T extends object>(query: T) {
    return Object.fromEntries(Object.entries(query).filter(([, value]) => value !== undefined && value !== null && value !== ''));
}
