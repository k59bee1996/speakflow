# Nội dung buổi học

Thư mục này chứa `stages.json` và ít nhất một tệp buổi học đặt tên chính xác từ `L001.json` đến `L084.json`. Số trong tên tệp phải khớp với trường `number`. Mỗi số chỉ xuất hiện một lần. Đặt các tệp JSON ở thư mục gốc của bộ nội dung. Tệp JSON có tên khác hoặc nằm trong thư mục con sẽ làm lần kiểm tra thất bại.

`stages.json` là danh sách có ít nhất một chặng. Mỗi chặng gồm `number` (số nguyên duy nhất từ 1 đến 12), `title` và `goal` do người soạn cung cấp. Mỗi buổi học phải tham chiếu một chặng có trong danh sách.

| Trường của buổi học | Yêu cầu |
| --- | --- |
| `number`, `stage` | Số nguyên từ 1 đến 84 và từ 1 đến 12, tương ứng |
| `title`, `goal` | Văn bản có nội dung |
| `kind`, `talkType` | `normal` hoặc `review`, và `fluency` hoặc `accuracy` |
| `shadowing` | Đúng 5 mục gồm `text` và `note`. Đánh dấu âm nhấn bằng `**…**`. |
| `cards` | Từ 5 đến 7 thẻ gồm `key`, `frontEn`, `back` và `hintVi`. Mỗi `key` phải duy nhất trong buổi học và có phân biệt hoa thường. |
| `talk` | Gồm `prompt`, `context` và đúng 4 `steps`. Mỗi bước gồm `name`, `sample` và danh sách `keywords` có ít nhất một chuỗi. |
| `qa` | Gồm `prompt` và danh sách `questions` có đúng 5 chuỗi |
| `journal` | Danh sách có đúng 2 chuỗi |

Buổi `review` có thể dùng danh sách số buổi học thay cho đối tượng `talk`. Danh sách phải có ít nhất một số, không được lặp số, và chỉ được tham chiếu buổi học có số nhỏ hơn trong cùng bộ nội dung.

Dùng JSON UTF-8, có thể có BOM. Mọi trường nêu trên đều bắt buộc. Chuỗi văn bản phải có ít nhất một ký tự khác khoảng trắng. Số JSON có giá trị nguyên như `1.0` được chuẩn hóa thành số nguyên. Tên trường phân biệt hoa thường. Trường lạ, trường trùng, chú thích và dấu phẩy cuối đều là lỗi.

Trong giá trị chuỗi của buổi học, viết biến đúng dạng `{{key}}` với một trong các khóa `company`, `role`, `years`, `area`, `previous`, `project`, `result`, `goal`. Hai dấu ngoặc liền nhau dùng cho biến và phải tạo thành cặp hợp lệ. Dấu ngoặc đơn lẻ được giữ nguyên. Tên trường và văn bản trong `stages.json` được giữ nguyên.

Từ thư mục gốc của kho mã, dùng lệnh sau để kiểm tra toàn bộ thư mục mà không cần cơ sở dữ liệu.

```powershell
dotnet run --project backend/src/Speakflow.Api -- validate-content --content-root content/lessons
```

[Hướng dẫn backend](../../backend/README.md#lesson-content) mô tả cách nạp nội dung. Buổi mới bắt đầu ở phiên bản 1. Khi văn bản hoặc thứ tự phần tử trong danh sách thay đổi, chỉ phiên bản của buổi đó tăng. Định dạng JSON, thứ tự các trường, và thay đổi riêng thông tin chặng không làm tăng phiên bản buổi học.

L001–L014 cùng thông tin chặng đã được duyệt trong [#32](https://github.com/k59bee1996/speakflow/issues/32) và nhập vào `main` qua [PR #33](https://github.com/k59bee1996/speakflow/pull/33). CI kiểm tra trực tiếp thư mục này trên mỗi lần push và pull request. Lần kiểm tra thất bại nếu thiếu `stages.json`, không có tệp buổi học hoặc nội dung không hợp lệ. Bản nháp tham chiếu nằm riêng trong bộ kiểm thử backend.
