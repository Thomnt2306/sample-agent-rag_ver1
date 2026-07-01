# Chuẩn hóa thông tin mô tả API cung cấp bởi DMS Engine để tích hợp với hệ thống Chatbot

## Đăng nhập / xác thực tài khoản 

- API endpoint **api/auth/login** 
- Param: **username/password**
```
curl -X 'POST' \
  'http://dms-engine:8080/api/auth/login' \
  -H 'accept: */*' \
  -H 'Content-Type: application/json' \
  -d '{
  "username": "admin",
  "password": "Admin@123"
}'
```
- Kết quả trả lại json object có chưa key **"access_token"**
- Ví dụ Kết quả trả reponse
```
{
  "access_token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.xxx.4-WIn7wZNULbPWs1l7OHrTEk9GWdbONX7MNRESG3p9A",
  "refresh_token": "3Z5EWIpuvCkhA9-0JpYs0ZZsgFTEQAyd-2SobT-Xph14TfOOcOMYAgqQsnq21EyFQbu1vYa17zLeYmBMmWDFJw",
  "expires_in": 3600,
  "token_type": "Bearer"
}

```
## Lây danh mục loại tài liệu
- Mô tả: Mục tiêu là sử dụng lấy mã code/hoặc id của loại tài liệu sử dụng hàm tìm kiếm
- Request
```
curl -X 'GET' \
  'http://dms-engine:8080/api/document-types' \
  -H 'accept: */*' \
  -H 'Authorization: Bearer xxx'
```
- Ví dụ kết quả response
```
[
  {
    "id": "06",
    "code": "bao_cao",
    "name": "Báo cáo",
  },
  {
    "id": "09",
    "code": "bien_ban",
    "name": "Biên bản",
  },
```

## Tìm kiếm tài liệu
- API Endpoint request **/api/documents/search**
- Các param:

| Tham số | Kiểu | Mô tả |
|---------|------|-------|
| `q` | string | Keyword tìm kiếm tự do |
| `doc_type` | string | Lọc theo loại tài liệu (**code**, e.g., `nghi_quyet`) |
| `issuing_org` | string | Lọc theo cơ quan ban hành  |
| `signer` | string | Lọc theo người ký |
| `retention_period` | string | Lọc theo thời hạn lưu trữ (`10y`, `20y`, `50y`, `permanent`) |
| `issued_from` | date | Lọc ngày ban hành từ ngày (ISO date YYYY-MM-DD, inclusive) |
| `issued_to` | date | Lọc ngày ban hành đến ngày (ISO date YYYY-MM-DD, inclusive) |
| `status` | string | Lọc theo trạng thái xử lý (dự phòng để sau này dùng) |
| `limit` | int | Số kết quả (default 20, max 100) |
| `offset` | int | Phân trang |

**Lưu ý**: Khi không có tham số nào thì có thể list toàn bộ tài liệu với trang 

```
```
- Ví dụ request
```
curl -X 'POST' \
  'http://dms-engine:8080/api/documents/search' \
  -H 'accept: */*' \
  -H 'Authorization: Bearer xxx' \
  -H 'Content-Type: application/json' \
  -d '{
  "q": "26",
  "docType": "cong_van",
  "issuingOrg": "chính phủ",
  "signer": "Trà",
  "issuedFrom": "2026-05-25",
  "issuedTo": "2026-05-25",
  "limit": 20,
  "offset": 0
}'
```
- Ví dụ kết quả response

```
{
  "results": [
    {
      "doc": {
        "id": "9e530b9d-62f4-45d8-a328-85dc7b8d0ed5",
        "filename": "573/TTg-KGVX",
        "status": "pending",
        "createdAt": "2026-05-28T04:50:22.4901137Z",
        "updatedAt": "2026-05-29T05:24:40.1321482Z",
        "dossierCode": "HS.01",
        "documentCode": "HS.01.TL.02",
        "docNumber": "573/TTg-KGVX",
        "issuedDate": "2026-05-25",
        "issuingOrg": "Thủ tướng Chính phủ",
        "subject": "V/v triển khai Tháng hành động phòng, chống ma tuý năm 2026",
        "retentionPeriod": null,
        "signer": "Phạm Thị Thanh Trà",
        "docTypeName": "Công văn"
      }
    },
    {
      "doc": {
        "id": "9e0f04ba-a5c5-4fe3-be80-f90789010dc4",
        "filename": "185/2026/NĐ-CP",
        "filePath": null,
        "status": "pending",
        "createdAt": "2026-05-28T04:49:01.3615104Z",
        "updatedAt": "2026-05-28T11:32:44.2499393Z",
        "dossierCode": null,
        "documentCode": null,
        "docNumber": "185/2026/NĐ-CP",
        "issuedDate": "2026-05-26",
        "issuingOrg": "Chính phủ",
        "subject": "Quy định về tổ chức, hoạt động của thôn, tổ dân phố và chế độ, chính sách đối với người hoạt động không chuyên trách ở thôn, tổ dân phố",
        "retentionPeriod": "20y",
        "signer": "Phạm Thị Thanh Trà",
        "docTypeName": "Nghị định"
      }
    }
  ],
  "total": 2,
  "limit": 20,
  "offset": 0
}
```