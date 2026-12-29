# Vận hành máy chủ tìm kiếm

> Cài OpenSearch, đổi mật khẩu / chứng thư, dựng lại chỉ mục, xử lý lỗi. Cấu hình phía kho ở [05-ha-tang.md](05-ha-tang.md), hàng đợi và dựng lại ở
> [19-2](19-2-chi-muc-tim-kiem.md). Cập nhật 2026-12-28.

Chỉ mục là bản dẫn xuất từ DB và PDF, mất thì nạp lại được, nên không sao lưu máy chủ này.

## Cài

Máy cần còn trống khoảng 3 GB RAM. `IP_SERVER` là IP nội bộ, không mở cổng 9200 ra internet.

```bash
echo "vm.max_map_count=262144" | sudo tee /etc/sysctl.d/99-opensearch.conf
sudo sysctl --system
read -rs OS_PASS    # gõ mật khẩu, không hiện ra và không nằm trong lịch sử lệnh
docker run -d --name opensearch --restart unless-stopped \
  -p IP_SERVER:9200:9200 \
  -e "discovery.type=single-node" \
  -e "OPENSEARCH_JAVA_OPTS=-Xms1g -Xmx1g" \
  -e "OPENSEARCH_INITIAL_ADMIN_PASSWORD=$OS_PASS" \
  -v opensearch-data:/usr/share/opensearch/data \
  opensearchproject/opensearch:3
docker exec opensearch bin/opensearch-plugin install --batch analysis-icu
docker restart opensearch
```

Bẫy: phần bổ sung `analysis-icu` nằm trong container, không nằm trong volume. Tạo lại container (nâng phiên bản) thì phải cài lại, thiếu nó chỉ mục không mở được.
Bẫy: mật khẩu yếu thì container tự dừng ngay khi khởi động; xem `docker logs --tail 40 opensearch`.

Khai ở kho: `OpenSearch:Url`, `UserName`, `Password`, `IndexPrefix`, `CertificateSha256`. Mật khẩu không commit; khi deploy truyền bằng biến môi trường
`OpenSearch__Password`.

## Đổi mật khẩu

`OPENSEARCH_INITIAL_ADMIN_PASSWORD` chỉ có tác dụng với volume trống. Cách đơn giản là cài lại từ đầu: `docker rm -f opensearch`,
`docker volume rm opensearch-data`, chạy lại phần Cài, sửa `OpenSearch:Password` rồi khởi động lại API. Lượt cập nhật kế tiếp thấy chưa có chỉ mục thì
tự tạo và nạp mọi hồ sơ Đang lưu.

Lưu ý: xoá volume là mất mọi chỉ mục trên máy chủ, kể cả của ứng dụng khác dùng chung.

## Đổi chứng thư

Lấy mã SHA-256 mới, ghi vào `OpenSearch:CertificateSha256`, khởi động lại API:

```bash
echo | openssl s_client -connect IP_SERVER:9200 2>/dev/null | openssl x509 -noout -fingerprint -sha256
```

## Khi nào phải dựng lại

Bấm "Dựng lại toàn bộ" ở màn Chỉ mục tìm kiếm khi: vừa phục hồi DB, sửa cấu trúc hoặc quy tắc dấu trong `OpenSearchConst`, sửa đặc tả thẳng trong DB.
Người dùng vẫn tìm được trong lúc dựng.

## Xử lý lỗi

| Hiện tượng | Nguyên nhân thường gặp | Cách làm |
|---|---|---|
| Màn tìm báo tạm ngừng (`3045`) | Máy chủ tắt, sai mật khẩu, sai mã chứng thư | `docker ps`, `docker logs`; log API có dòng `OpenSearch http=` kèm mã: 401 là mật khẩu, trống là không kết nối được hoặc sai chứng thư |
| Hồ sơ vừa sửa chưa tìm ra | Hàng đợi chờ tới một phút, hoặc đang sao lưu | Xem số hồ sơ đang chờ ở màn quản lý |
| Chuông "Chỉ mục tìm kiếm ngừng cập nhật" | Phiên SQL cũ còn giữ khoá `baoquan.SearchOutbox.Process` sau khi đứt mạng | Khởi động lại API; vẫn báo thì xem `sys.dm_tran_locks` (loại `APPLICATION`), chắc là phiên chết của API kho rồi mới `KILL` |
| Hồ sơ nằm trong danh sách lỗi | PDF không đọc được | Sửa tệp rồi bấm Thử lại |
| Log máy chủ có `Exception during establishing a SSL connection: Connection reset` | Phía gọi ngắt đột ngột, vd. tiến trình thoát | Bỏ qua nếu tìm kiếm vẫn chạy và trạng thái không đỏ |

Máy chủ tắt không làm mất việc: hàng đợi nằm trong DB, bật lại thì tự làm tiếp và không tính là lần lỗi của hồ sơ.
