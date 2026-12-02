# Khảo sát AncoTrading theo báo giá điều chỉnh — 02/12/2026

**Nguồn yêu cầu:** `BAO GIA DIEU CHINH ANCOTRADING(1).docx` (trực tiếp đọc lại, một trang).  
**Mã nguồn:** `ngocnhanvo/ancotrading`, nhánh `master`, tại thời điểm khảo sát.  
**Giao diện thực tế:** Chrome test `http://localhost/ancotrading/Default-Security.aspx`, truy cập qua Windows AI Bridge private Issue #1, user đang đăng nhập.  
**Ranh giới:** Chỉ điều hướng menu và chọn dòng trên lưới, không lưu/xóa/hiệu lực/sửa dữ liệu, không triển khai Azure production.

## 1. Yêu cầu từ báo giá gốc

1. Bộ phận **Chứng từ**: hai mẫu `In tờ khai hải quan` và `In danh mục khai hải quan (Mục 2)` phải ghép diễn giải bằng `Chức năng + Chủng loại + Kiểu dáng + Phụ kiện + Bộ/Cái + Kích thước`. Nếu Bộ (S/L/B/X), hiển thị thông tin Bộ và số lượng; nếu Cái thì không hiển thị phần Bộ/Cái; có dấu `+` trước phụ kiện; cuối diễn giải thêm `Hàng mới 100% không nhãn hiệu`.
2. **Danh mục khai hải quan (Mục 2)**: thêm `Tổng số lượng cái` = SL × hệ số: Cái = 1; Bộ 2/3/4/5/6 = 2/3/4/5/6; X1/X2/X3 = 2; X4/X5 = 3; X6 = 4.
3. Bộ phận **Kế toán**: diễn giải hóa đơn = `Chức năng + Chủng loại + Phụ kiện`.

**Cảnh báo thuật ngữ:** Tài liệu nói **Mục 2**, UI mã nguồn có nhãn **Mẫu 2**. Chưa xác minh từ khách hàng hai từ chỉ cùng một mẫu, dù luồng `printKhaiHQ02` là ứng viên gần nhất.

## 2. Đã xác minh THỰC TẾ bằng Windows AI Bridge

| Menu A → B | Bằng chứng UI sau khi click | Master chọn dòng → detail |
|---|---|---|
| Nghiệp vụ → **CHỨNG TỪ XK** | Tab Chứng từ XK; `grid_ds_ctxkNV`: 20 dòng hiển thị, `multiselect no` | chọn dòng 1: Master 1 selected, `grid_ds_ctxkDHNV` **9 dòng** |
| Kế toán → **HÓA ĐƠN** | Tab Hóa đơn; `grid_ds_hoadon`: 20 dòng hiển thị, `multiselect yes` | chọn dòng 1: Master 1 selected và checkbox 1 checked, `grid_ds_chitiethoadon` **9 dòng** |
| Nghiệp vụ → **P/O** | Tab P/O; `grid_ds_po`: 20 dòng hiển thị, `multiselect yes` | chọn dòng 1: Master 1 selected/checkbox checked, `grid_ds_chitietpo` **9 dòng** |
| Phát triển sản phẩm → **HÀNG HÓA** | `grid_ds_sanpham`: 20 dòng hiển thị, `multiselect no` | chọn dòng 1: Master 1 selected, `grid_ds_quycachdonggoi` **2 dòng** |
| Hệ thống → **QUY TẮC MÔ TẢ** | Click menu thành công, mở tab Quy tắc mô tả; thấy filter `cl.code_cl`, `cl.tv_ngan`, `cl.tv_dai`... và grid `grid_ds_chungloai` 20 dòng khi tải xong | chưa chọn dòng |
| Hệ thống → **Q/T BỘ CÁI** | Click menu thành công, `grid_ds_bocai`: 20 dòng hiển thị, `multiselect no`; filter `code_bc`, `tv_ngan`, `ta_ngan`, `tv_dai`, `ta_dai` | chưa chọn dòng |

**Giải thích số liệu:** 20/9/2 là số dòng đang hiển thị trong DOM, **không phải tổng dữ liệu DB**; Bridge không đọc nội dung hàng, mã/số chứng từ, giá hay biểu mẫu Excel. `CONTROL_CLICKED` chỉ xác nhận click DOM; kết quả reload đã kiểm tra lại bằng `browser.controls`.

**Trường hợp `PAGE_CHANGED`:** lần click Q/T BỘ CÁI đầu tiên bị từ chối vì trang Quy tắc mô tả còn tải; đọc lại `browser.controls` lấy token mới rồi click lại thành công. Không dùng script bỏ qua chặn.

## 3. Đối chiếu MÃ NGUỒN nhánh master

| Nghiệp vụ in | Mã nguồn/chi tiết | Đánh giá |
|---|---|---|
| In Tờ khai HQ từ chứng từ XK | `Views/chungtuxuatkhoNV/master.ascx`, `printHQ` → `PrintControllers/InToKhaiHQ/Default.aspx.cs`. SQL lấy `dpk.mota_tiengviet` từ `c_dongpklinv`, ghi trực tiếp vào cột diễn giải (khoảng dòng 647–698). | Chưa ghép đủ 6 thành phần tại thời điểm in; có thể phụ thuộc dữ liệu đã ghi sẵn. |
| Hệ số số cái trên Tờ khai | `InToKhaiHQ/Default.aspx.cs`, `LaySLCaiChoTungMaHang()` (khoảng dòng 1116). Lấy ký tự `Substring(9,2)`; S/B/L1–7 = số trong mã, X1–3 = 2, X4–5 = 3, X6 = 4; các mã 01–07 = 1. Ghi hệ số tại cột index 9 (khoảng dòng 725). | **Hệ số theo mã**, chưa phải tổng `hệ số × số lượng`. Không suy rộng mã 01–07 là Bộ 2–7 nếu chưa đối chiếu dữ liệu. |
| In Danh mục HQ Mẫu 2 | `printKhaiHQ02` → `PrintControllers/InDanhMucKhaiHQ02/Default.aspx.cs`. SQL lấy `dpk.mota_tiengviet`, `soluong`; dòng chi tiết ghi các cột index 0–7, index 4 là số lượng (khoảng dòng 630–680). | **Chưa có cột Tổng số lượng cái**. Đây là tệp ưu tiên để sửa sau khi xác nhận thuật ngữ Mục 2/Mẫu 2. |
| In Danh mục HQ Mẫu 1 | `PrintControllers/InDanhMucKhaiHQ/Default.aspx.cs`: diễn giải ghép `mota_tiengviet + " hàng mới 100%"` (dòng khoảng 228). | Thiếu cụm **không nhãn hiệu**; nhưng cần xác định rõ Mẫu 1 có nằm trong phạm vi báo giá hay không. |
| In Hóa đơn kế toán | `inc-hoadon.aspx`, `print_TTHD` → `PrintControllers/More/print_TTHD.aspx.cs`. SQL in lấy `ct.ten_sanpham` từ `c_hoadon_ct` (khoảng dòng 68). | Chưa thấy ghép `Chức năng + Chủng loại + Phụ kiện` tại mẫu in. Chưa xác định nơi tạo dữ liệu `ten_sanpham` trong DB/trigger/logic khác. |
| In từ P/O | `inc-po.aspx` có `funcPrint` mở dialog riêng; `PrintControllers/InPO/ToKhaiHQ.aspx.cs` và `InPO/DanhMucHQ.aspx.cs` là **đường in khác**. | Không tự suy đoán sửa CT XK sẽ sửa được mọi bản in P/O. |

**Lưu ý:** `Controllers/HoaDonChiTietController.ashx` chỉ đọc `c_hoadon_ct.ten_sanpham` trong API chi tiết; `edit/add` hiện trống. Không khẳng định có trigger sinh tên nếu chưa kiểm tra schema/DB test.

## 4. Trạng thái case chấp nhận

| Case | Trạng thái thực tế |
|---|---|
| C01 — In Tờ khai HQ, đối chiếu diễn giải | **Chưa mở được file xuất**; UI module và luồng in trong source đã xác định. |
| C02 — Danh mục HQ Mẫu 2, đối chiếu cột | **Chưa mở được file xuất**; source xác nhận chưa có cột `Tổng số lượng cái`. |
| C03 — Sản phẩm Cái không có thông tin Bộ | **Chưa kiểm chứng trên file in**. |
| C04 — Bộ 2–6, hệ số × SL | **Chưa kiểm chứng trên file in**; hệ số có một phần trong `LaySLCaiChoTungMaHang`. |
| C05 — X1–X6 | **Đã đối chiếu mã nguồn hệ số**, chưa kiểm chứng file in. |
| C06 — dấu + phụ kiện và hậu tố diễn giải | **Đã phát hiện code in không ghép công thức đầy đủ**, chưa kiểm chứng dữ liệu thực tế. |
| C07 — Hóa đơn kế toán | **UI master/detail có kiểm chứng**; bản in và tên sản phẩm trong từng dòng **chưa** kiểm chứng. |
| C08 — P/O so với CT XK | **Cả hai module UI đã mở và chọn master**, source xác nhận dùng bộ in khác nhau; chưa có hai file in để đối chiếu. |

## 5. Giới hạn công cụ cần giải quyết trước khi nghiệm thu bản in

Windows Agent đã lên `v0.6.5` trên máy test; mã nguồn Bridge/Chrome Extension được cập nhật để nhận riêng 3 nút xuất dữ liệu jqGrid của AncoTrading và lựa chọn radio trong dialog in. Public CI Linux và Windows đều PASS (run `46880097311`); private `stable-agent` đã fast-forward sau khi so khớp 49/49 Git blob.

Nhưng **live Chrome** vẫn trả bản điều khiển không chứa `printmenu`. Các lần reload:
- `browser.extension.reload`: `EXTENSION_MANAGER_NOT_ACTIVE`.
- `browser.chrome.open-extensions`: `EXTENSIONS_TAB_NAVIGATION_CONFIRMED`.
- `browser.extension.reload` lần hai: `EXTENSION_RELOAD_CONTROL_NOT_FOUND`, mặc dù mở trang quản lý thành công.

Vì vậy **chưa được phép ghi nhận C01/C02/C08 là PASS**. Cần xác định Chrome đang dùng unpacked extension ở thư mục nào, khắc phục reload/nhận diện nút print (không giả định đã nạp code mới), sau đó mới mở và kiểm tra .xls.

## 6. Bước tiếp theo đề xuất

1. Khắc phục phát hiện `printmenu`/reload extension hoặc bổ sung kênh đọc bản in an toàn. Chỉ làm trên máy test.
2. Chọn chứng từ test có Cái, Bộ 2–6 và X1–6; in `InToKhaiHQ` và `InDanhMucKhaiHQ02`, mở .xls để đối chiếu tên cột/công thức/trường hợp rỗng.
3. Đối chiếu `c_dongpklinv.mota_tiengviet`, `md_sanpham`, `c_hoadon_ct.ten_sanpham` trên **DB test** và xác định thời điểm sinh/cập nhật mô tả.
4. Chốt Mục 2/Mẫu 2 và phạm vi PO/Mẫu 1 với người duyệt yêu cầu, sau đó mới triển khai code nghiệp vụ. Không đồng bộ production khi chưa có xác nhận riêng.

**Không có thay đổi mã nguồn nghiệp vụ AncoTrading hoặc dữ liệu SQL trong khảo sát này.**

## Bổ sung nguồn chuẩn Bộ/Cái theo xác nhận người quản lý (02/12/2026)

**Không dùng nhầm Hệ thống → Q/T BỘ CÁI làm nguồn quy đổi số cái.** Người quản lý xác nhận đường dẫn chuẩn của cấu tạo bộ là **Sản phẩm (nhãn menu A hiện tại: PHÁT TRIỂN SẢN PHẨM) → BỘ CÁI**.

- Đã thao tác Chrome test: nút menu B `BỘ CÁI` click thành công; đọc lại `browser.controls` thấy **master `grid_ds_md_bo`** hiển thị 20 dòng. Đây là một module KHÁC `grid_ds_bocai` quan sát trước ở `Hệ thống → Q/T BỘ CÁI`.
- Mã nguồn: [`inc-md_bo.aspx`](../inc-md_bo.aspx) có master **Bộ** (`md_bo`: `ma_bo`, `ma_bo_cha`, `ten_bo`) và detail **Chi tiết Bộ** (`md_bo_chitiet`: `md_bo_detail`/Mã cái, `soluong`/Số lượng). `OnSelectRow` của master tải detail qua `Controllers/Md_bo_chitietController.ashx?cateId=<md_bo_id>`.
- Controller: `Controllers/Md_boController.ashx` đọc `md_bo`; `Controllers/Md_bo_chitietController.ashx` đọc `md_bo_chitiet` liên kết `md_bo_id`. Vì có `ma_bo_cha`, cần khảo sát cả khả năng bộ lồng nhau trước khi chốt tổng số cái.
- Ngược lại [`inc-quytacbocai.aspx`](../inc-quytacbocai.aspx) đọc `md_bocai` (`code_bc`, `tv_ngan`, `tv_dai`, ...), phục vụ **quy tắc/nhãn Bộ-Cái**, không phải chính lưới chi tiết thành phần của một bộ.
- Với yêu cầu **Tổng số lượng cái**, phải đối chiếu cấu tạo bộ thật trong `md_bo` + `md_bo_chitiet` trước, rồi xác nhận liệu hệ số theo mã S/L/B/X trong `LaySLCaiChoTungMaHang()` và trong báo giá có khớp với dữ liệu cấu tạo thực hay không. **Chưa kết luận** rằng `SUM(md_bo_chitiet.soluong)` luôn là hệ số cuối cùng trong trường hợp có bộ lồng nhau hoặc thành phần khác loại.
- Giới hạn của Bridge hiện tại: chỉ đọc nhãn điều khiển và số dòng jqGrid, **chưa đọc giá trị từng ô**; chưa xác minh mã bộ cụ thể hoặc số lượng cấu thành từ DB test. Không sửa số liệu hoặc mã nghiệp vụ khi chưa có đối chiếu.


## Bổ sung quy tắc nghiệp vụ từ ảnh giao diện Bộ/Cái (02/12/2026)

**Confirmed by operator + screenshot:** Một mã bộ có thể lặp lại nhiều lần dưới các **bộ cha khác nhau**. Trên lưới master `Bộ`, có ba dòng `ma_bo = X1` với `ma_bo_cha` lần lượt là `S6`, `S5`, `S4`. Dòng được chọn `X1 / S6` có `ten_bo = Bộ 2`. Lưới chi tiết của **đúng master này** hiển thị hai mã cái `02` và `03`, cột `soluong` trống. Người quản lý xác nhận **hai dòng nghĩa là hai cái**, kể cả khi số lượng đang để trống. Các X1 thuộc S5/S4 là cấu hình riêng tương ứng; chưa có ảnh chi tiết mã cái của hai cấu hình này.

**Sửa cách hiểu trước đây:** `ma_bo_cha` ở đây xác định **ngữ cảnh bộ lớn** của cấu hình bộ con (X1 thuộc S6), không phải bằng chứng cần triển khai đệ quy `md_bo` → `md_bo`. Không được cộng toàn bộ dòng `X1` của các bộ cha khác nhau, hoặc gộp các `md_bo_id` cùng `ma_bo`.

**Quy tắc tra cấu tạo:**
1. Dùng cả `ma_bo` và `ma_bo_cha` để chọn đúng **một** master `md_bo_id` (nếu trùng cặp, cần xem dữ liệu trước khi chọn).
2. Detail truy xuất bằng `md_bo_chitiet.md_bo_id = md_bo.md_bo_id` (giống `OnSelectRow` hiện có), mỗi `md_bo_detail` là một mã cái.
3. Với ví dụ `X1/S6`, `02` và `03` là **hai cái**, cột `soluong` đang hiển thị trống, không được tự hiểu là 0; cần kiểm tra giá trị SQL thực tế (NULL hay dữ liệu khác). Cần đếm dòng; nếu nơi khác có số lượng chi tiết >1, phải kiểm tra dữ liệu thực tế trước khi chọn công thức `COUNT` hay `SUM(COALESCE(soluong,1))`.
4. Đối chiếu hệ số báo giá (`X1/X2/X3=2`, `X4/X5=3`, `X6=4`) **riêng theo từng bộ cha**. Hiện bản nháp `App_Code/BoCaiPieceCount.cs` vẫn trả hệ số **theo mã ở vị trí 10–11** giống quy tắc in Tờ khai cũ; chưa có tra cứu cơ sở dữ liệu cấu tạo khi in.
5. Chưa xác minh đoạn nào của `md_sanpham.ma_sanpham` chứa ngữ cảnh bộ lớn S6/S5/S4; không tự tạo phép ghép nhầm giữa mã SKU và `ma_bo_cha`.

**Where implemented:** `inc-md_bo.aspx` → master `grid_ds_md_bo` (`ma_bo`, `ma_bo_cha`), detail `grid_ds_md_bo_chitiet` (`md_bo_detail`, `soluong`), master `OnSelectRow`; `Controllers/Md_bo_chitietController.ashx -> load()` đọc detail theo `cateId` nhưng **không lọc hoatdong** ở bản hiện tại; `docs/database/audits/20261202_bocai_readonly.sql` có truy vấn kiểm tra theo cặp mã bộ/bộ cha trên DB test.

**Tình trạng:** đây là quy tắc đã xác nhận bằng người quản lý và ảnh của ví dụ; **chưa chạy SQL thực tế hoặc build mẫu Excel**. PR #1 vẫn Draft và chưa merge production.
