# AncoTrading — quy tắc điều hướng menu bằng click (đã xác nhận)

**Nguồn xác nhận:** Chủ hệ thống và ảnh giao diện ngày 2026-12-02; đối chiếu mã nguồn `Default-Security.aspx` trên `ngocnhanvo/ancotrading@master`.

> **Quy tắc phải làm theo:** **Click menu A → menu B tương ứng hiện ra → click mục menu B → tab nội dung B mở ra.** Không dùng hover để mở menu.

## Phạm vi áp dụng và cách học giao diện khác

**Chỉ áp dụng cho AncoTrading** đang dùng `Default-Security.aspx` và ribbon tương ứng. Đây không phải quy tắc chung của Windows AI Bridge, mọi website hay phần mềm khác. Không suy rộng "click A → click B" sang các hệ thống khác, kể cả khi nhãn menu trông tương tự.

Khi gặp một màn hình hoặc module chưa có hướng dẫn, Agent phải ưu tiên tự khám phá: đọc cấu trúc DOM và các điều khiển đang hiển thị; khi có quyền truy cập mã nguồn, lần theo handler/sự kiện và luồng tải dữ liệu; thử các thao tác chỉ đọc/điều hướng; đọc lại trạng thái sau mỗi lần giao diện đổi; phân biệt click thành công, tab xuất hiện và dữ liệu backend tải xong. Không được đoán rồi báo đã hoàn thành.

Chỉ yêu cầu người vận hành xác nhận khi có nhiều hành vi hợp lý mà không thể phân biệt an toàn, cần quyết định nghiệp vụ, hoặc hành động có nguy cơ tạo/sửa/xóa dữ liệu hay gây tác động đáng kể. Khi kiểm chứng được quy tắc mới, ghi lại bằng chứng và `Where implemented:` vào đúng tài liệu của **hệ thống tương ứng**. Các hệ thống khác phải có tài liệu riêng, không chép đặc thù AncoTrading thành quy tắc toàn cục.

## Menu A (cấp 1 — thanh ngang trên cùng)

- Các mục: **PHÁT TRIỂN SẢN PHẨM**, **NGHIỆP VỤ**, **KẾ TOÁN**, **CHỨNG TỪ**, **BÁO CÁO THỐNG KÊ**, **HỆ THỐNG** (tùy quyền người dùng).
- DOM: `#ribbon ul.tab-navigation li a`, ví dụ `href="#tab-phatrien-sanpham"`.
- **Click** làm `li.active` đổi trạng thái, ẩn tất cả `#ribbon div.tab-content`, hiện `tab-content` được chọn. Không tải module tại bước này.
- **Where implemented:** `Default-Security.aspx` → jQuery `$(document).ready(...)`, `$('#ribbon ul.tab-navigation li a').click(...)` (khoảng dòng 300–315).

## Menu B (cấp 2 — dãy biểu tượng màu xanh)

- Mỗi nhóm A có các mục B riêng. Ví dụ ảnh chụp sau khi chọn **PHÁT TRIỂN SẢN PHẨM**: SITE, ĐÓNG GÓI SP, ĐÓNG GÓI ST, GIÁ SẢN PHẨM, CẢNG BIỂN, KHO, ĐƠN VỊ TÍNH ĐG, ĐƠN VỊ TÍNH SP, TRỌNG LƯỢNG, HSCODE, KÍCH THƯỚC, NHÓM N/LỰC, KIỂU DÁNG SP, CHỨC NĂNG SP, NHÓM CN, COLLECTION, PHÂN LOẠI HH.
- DOM: bên trong `#ribbon div.tab-content` đang hiển thị, các mục là **`div.items[onclick]`**, không phải `a[href]` hay `button`; nhãn nằm ở `.name span`.
- HTML phía server dựng theo menu có quyền truy cập từ `dt.Rows`, với `onclick="add_tab('<tenmenu>', '<url>')"`. Không lấy giả định danh sách B cố định cho mọi tài khoản.
- **Click** mục B mới tải/chọn tab nội dung; **hover** `.items` chỉ thêm class tô sáng `items-hover`, không điều hướng.
- **Where implemented:** `Default-Security.aspx` → render `#tab-phatrien-sanpham` và các `tab-content` kế tiếp (khoảng dòng 630–897), sự kiện `$(".items").hover(...)` (sau dòng 317).

## Nội dung B (cấp 3 — vùng tab bên dưới)

- DOM: `#tabs-main`, thanh tab `#tab_buttons` và vùng nội dung `#tab_panels`.
- Hàm `add_tab(name,url)` duyệt các tab đã mở, so `a[rel]` với `url`; nếu có thì **chọn tab cũ**; nếu chưa có thì `$Tabs.tabs("add", url, name)` để **mở tab nội dung mới**.
- URL thanh địa chỉ có thể vẫn là `/ancotrading/Default-Security.aspx` sau khi mở nội dung B. **Không dùng URL trang chính không đổi để kết luận click B thất bại.**
- **Where implemented:** `Default-Security.aspx` → `add_tab(name,url)` (khoảng dòng 442–456), `#tabs-main` (khoảng dòng 905–921).

## Quy trình vận hành Agent qua Windows AI Bridge

1. Kết nối Chrome thường đang đăng nhập, tab mục tiêu `site: "http://localhost/ancotrading/"`.
2. Đọc `browser.controls`; chọn menu A theo **nhãn thực tế** và click bằng `controlId + pageToken`.
3. Đọc lại `browser.controls` sau click A. **Phải nhìn thấy các mục B được nhận diện là `module` từ `#ribbon .tab-content .items[onclick]` đang hiển thị.** Không bấm bừa khi chưa có B.
4. Click B theo nhãn thực tế bằng token mới.
5. Xác minh tab nội dung B đã mở/chuyển trong `#tabs-main`; **không đồng nhất `CONTROL_CLICKED` với mở module thành công**.
6. Khi không thấy mục B, kiểm tra selector `div.items` và DOM hiển thị, không suy đoán là hover. Kiểm tra quyền menu, dữ liệu máy và luồng module trước khi kết luận.
7. Chỉ kiểm thử các thao tác **điều hướng**. Không tự bấm Lưu, Hiệu lực, Xóa, Thanh toán hoặc thao tác làm biến đổi dữ liệu nghiệp vụ khi đang nghiệm thu điều khiển menu.

**Lý do lỗi v0.6.0:** `browser.controls` chỉ quét `a[href], button, input, textarea, select, [role=button]` nên bỏ qua `div.items`, dù click menu A đã hoạt động. Phải thêm bộ nhận diện menu B có giới hạn vào Chrome Extension.

**Điểm quan trọng cho các phiên AI sau:** Đây là quy tắc **Confirmed**, không phải suy luận từ tên nút. Đọc tài liệu này trước khi thao tác điều hướng trên giao diện AncoTrading.


## Nghiệm thu thật với Windows AI Bridge v0.6.1 (2026-12-02)

- Agent tự cập nhật `ngocnhanvo/windows-ai-bridge@main` commit `b90ad485` qua `WAB_UPDATE_V1 UPDATED`. CI Windows + Linux PASS.
- Tại Chrome đang đăng nhập, `browser.controls` nhận ra menu A và **27 mục B loại `module`** trong nhóm PHÁT TRIỂN SẢN PHẨM, bao gồm KHO và YC CẬP NHẬT SP.
- `browser.click` lên menu A **PHÁT TRIỂN SẢN PHẨM** trả `CONTROL_CLICKED`; đọc lại B theo `pageToken` hiện hành.
- `browser.click` lên menu B **KHO** trả `CONTROL_CLICKED`, sau đó xuất hiện thêm tab `Kho Loading…` cạnh `Start`; token trạng thái trang thay đổi.
- `browser.active` sau đó đếm được **10 bảng, 10 ô nhập, 13 liên kết** (trước lúc mở module: 0 bảng, 5 ô nhập, 9 liên kết). Như vậy tab module và DOM nội dung đã được thêm. Tuy nhiên nhãn tab vẫn còn chữ `Loading…`, nên **chưa xác nhận việc tải dữ liệu backend đã hoàn tất**; nếu cần nghiệm thu nghiệp vụ, tiếp tục kiểm tra module thực tế.

**Bài học quan trọng:** `CONTROL_CLICKED` là tín hiệu thao tác, `Kho Loading…` là bằng chứng tab được tạo, số bảng/ô nhập tăng là bằng chứng DOM module xuất hiện. Ba cấp xác minh này khác nhau; đừng ghi “tải module hoàn tất” chỉ vì đã nhận một trong những tín hiệu trên.

**Không cần hover để điều hướng**, kể cả khi source có handler `$(".items").hover(...)`: handler đó chỉ tạo hiệu ứng tô sáng.


## Khảo sát thực tế thêm ngày 2026-12-02 — Windows AI Bridge v0.6.1

**Phạm vi:** Chrome đang đăng nhập, giao diện Default-Security.aspx. Chỉ thao tác điều hướng và đọc tên điều khiển; không sửa dữ liệu. Danh sách menu phụ thuộc quyền người đăng nhập; không được coi là tổng module toàn hệ thống.

### Các nhóm ribbon A/B đã đọc trực tiếp

| Menu A | Số module B | Các mục tiêu biểu |
| --- | ---: | --- |
| PHÁT TRIỂN SẢN PHẨM | 27 | LOẠI HÀNG HÓA, HÀNG HÓA, HH SOẠN THẢO, HH NGỪNG HD, ĐÓNG GÓI SP/ST, GIÁ SẢN PHẨM, CẢNG BIỂN, KHO, HSCODE, KÍCH THƯỚC, PHỤ KIỆN, YC CẬP NHẬT SP |
| NGHIỆP VỤ | 15 | QUOTATION QR, QUOTATION, P/O QR, P/O, D/S ĐẶT HÀNG, K/H XUẤT HÀNG, HẠN NGẠCH, CHỨNG TỪ XK, CÔNG SUẤT NCU, XEM NĂNG LỰC, Q/LÝ CÔNG SUẤT, Đ/T KINH DOANH, LỊCH TIẾP KHÁCH, PRESENTATION, TÀI KHOẢN WEB |
| KẾ TOÁN | 18 | NHẬP KHO, PHẢI CHI, PHẢI THU, XUẤT KHO, HÓA ĐƠN, TIỀN VỀ, TIỀN TỐ HĐ, SỐ CHỨNG TỪ, NGÂN HÀNG, LOẠI CHỨNG TỪ, TỶ GIÁ, TỶ GIÁ MUA, ĐỒNG TIỀN, NHẬP SỐ DƯ, MỞ/ĐÓNG KỲ, NĂM TÀI CHÍNH, Đ/T KINH DOANH KT, CÔNG CỤ |
| CHỨNG TỪ | 1 | HỒ SƠ |
| BÁO CÁO THỐNG KÊ | 3 | B/C NCƯ, B/C K/HÀNG, B/C QUẢN TRỊ |
| HỆ THỐNG | 23 | D/S MENU, ĐK T/TOÁN, IMPORT, VAI TRÒ, CHỨC VỤ, D/S TÀI KHOẢN, PHÂN QUYỀN, P/Q NĂNG LỰC, PQ BÁO CÁO, PQ IMPORT, NHÓM, QUỐC GIA, KHU VỰC, LOẠI ĐỐI TÁC, Đ/T KINH DOANH, NGUỒN ĐỐI TÁC, QUY TẮC MÔ TẢ, Q/T BỘ CÁI, MAIL TEMPLATE, SMTP SERVER, D/S BỘ PHẬN, WEBSITE, TOOL |

Tổng: **87 mục B** trong 6 menu A được nhìn thấy tại phiên hiện tại. Ví dụ KHO ở PHÁT TRIỂN SẢN PHẨM, còn NHẬP KHO/XUẤT KHO ở KẾ TOÁN. Không tự suy đoán logic nghiệp vụ từ tên hoặc vị trí menu.

### Các module đã mở và kiểm chứng

- NGHIỆP VỤ → **P/O**: trả CONTROL_CLICKED; có tab **P/O Loading…** cạnh Start. Field metadata nhìn thấy: dh.md_trangthai_id, dh.sochungtu, dh.customer_order_no, cbien.ten_cangbien, dh.shipmenttime, dh.totalcbm, dh.amount, pmt.ten_paymentterm, ngh.ma_nganhang, dh.ngaylap, dh.ghichu và link **Các dòng P/O**.
- PHÁT TRIỂN SẢN PHẨM → **HÀNG HÓA**: trả CONTROL_CLICKED; xuất hiện **Hàng Hóa Loading…** và vẫn nhìn thấy tab P/O. Fields: sp.ma_sanpham, kd.ten_tv, kd.ma_kieudang, cn.ten_tv, pk.tv_ngan, sp.mota_tiengviet, sp.mota_tienganh, sp.l_cm, sp.w_cm, sp.h_cm.
- PHÁT TRIỂN SẢN PHẨM → **YC CẬP NHẬT SP**: trả CONTROL_CLICKED; có tab **YC cập nhật SP Loading…**. Tab nội bộ **Sản phẩm đổi giá, đóng gói** hiển thị sp.ma_sanpham, tt.donggoi, tt.gia, tt.thongtinkhac, tt.mota. Click tab nội bộ **Các thay đổi khác** và đọc lại controls: hiển thị lg.table, lg.ma_lienket, lg.hanhdong, lg.mota cùng các trường trạng thái; như vậy đổi tab con đã được kiểm chứng.
- Đã click trở lại **Start**, nhận CONTROL_CLICKED; chưa đo lại selected-state sau bước này.

### Các giới hạn kiểm chứng

- browser.controls chỉ lấy **tối đa 50 điều khiển** trên một lần snapshot. Với nhiều ribbon/menu/tab, điều khiển sâu có thể bị cắt.
- browser.active đếm DOM **cả trang**, không chỉ module active. Tổng sau khi mở P/O là 393 input/21 bảng, sau HÀNG HÓA là 465/62, sau YC CẬP NHẬT SP là 516/77; không được gán các con số này riêng cho một module.
- Các tab có chữ **Loading…** ngay cả khi field metadata đã xuất hiện; **chưa xác nhận backend tải xong**.
- Chưa đọc giá trị thực tế của bảng/field, chưa thử lọc, lưu, xóa, hiệu lực, gửi form hoặc tác vụ nghiệp vụ. Không suy luận rằng nhãn input khẳng định luồng làm việc bên dưới.

**Where implemented:** Default-Security.aspx: handler click nhóm A, div.items cho B và hàm add_tab(name,url). Module con được nạp từ URL lưu trong cấu hình menu. Khi cần nghiệp vụ sâu, tra đúng menu mapping và source module tương ứng thay vì đoán từ nhãn.

## Bổ sung: mô hình Master/Detail Grid, filter AND, multiselect (2026-12-02)

**Phạm vi:** AncoTrading WebForms dùng `jqGrid.ascx`. **Nguồn:** người vận hành mô tả quy tắc sử dụng; mã nguồn `master` đối chiếu 2026-12-02. **Giới hạn:** phiên kiểm chứng này chỉ đọc repository, CHƯA tương tác với Chrome/Windows AI Bridge hoặc kiểm tra phản hồi backend trực tiếp.

### Quy tắc thao tác do người vận hành xác nhận

- Trong module có **một master grid** và có thể **nhiều detail grid** tương ứng. Mỗi grid có các lệnh riêng tại **footer/pager**.
- Mỗi grid có ô lọc theo từng cột ở header; nhiều điều kiện trong cùng grid áp dụng logic **AND**.
- Nhấp record master làm detail grid tải nội dung liên quan; với master multiselect, người vận hành chỉ ra cơ chế jqGrid `selarrrow` để lấy **tập ID được chọn** (chú ý cách viết chuẩn là **`selarrrow`**, không phải `selarrow`).
- **Không được kết luận chỉ từ cấu hình `MultiSelect="true"` rằng tất cả detail grid sẽ lấy toàn bộ ID được chọn**; phải đọc `OnSelectRow`, `OnSelectAll` (nếu có), `beforeRequest`, `postData` và endpoint mỗi grid.

### Đối chiếu mã nguồn (đã kiểm chứng tĩnh)

1. **Khung grid chung:** `jqGrid.ascx` dựng `<table id="...">` cùng `-pager`, gọi `jqGrid('navGrid', '#...-pager', ...)`; khởi tạo `multiselect` từ `MultiSelect`, `onSelectRow` từ `OnSelectRow`, `filterToolbar({stringResult: true, searchOnEnter:false})` khi bật `FilterToolbar`.
2. **Filter AND:** `jQuery/jQGrid/src/grid.custom.js -> filterToolbar` đặt mặc định `groupOp:'AND'`, ghép các ô header thành JSON `filters` với `rules`. `App_Code/jqGridHelper/Filter.cs -> CreateFilter/ToScript` lấy `groupOp` để tạo điều kiện backend. Logic AND ở đây chỉ nói về các điều kiện lọc trong *cùng một grid*.
3. **Một master + hai detail, single select:** `Views/yeucaucapnhat/inc-yeucaucapnhat.aspx` gắn `master:phieuyc`, `detail:donghang`, `detail:log`; `Views/yeucaucapnhat/master.ascx` đặt `MultiSelect="false"`, trong `OnSelectRow` gán `id_inc_yeucaucapnhat=ids` rồi gọi `triggerToolbar()` cho cả `grid_ds_yeucaucapnhatDH` và `grid_ds_yeucaucapnhatDH2`. Cả hai detail dùng `GridBeforeRequest` gán `postData.id=id_inc_yeucaucapnhat`.
4. **Multiselect có ngoại lệ quan trọng:** `Views/hosochungtu/master.ascx` đặt `MultiSelect="true"`. Các thao tác gửi email hàng loạt lấy `getGridParam('selarrrow')`, nhưng `OnSelectRow(ids)` của master lại dùng `ids`/dữ liệu record vừa nhấp để cập nhật `postData.poId` và tải các grid chi tiết. **Đây không phải ví dụ detail dùng toàn bộ `selarrrow`**. Nếu kỳ vọng tất cả detail gộp dữ liệu nhiều master được chọn, cần yêu cầu nghiệp vụ riêng hoặc kiểm tra module khác; không tự tuyên bố toàn hệ thống đang làm như vậy.

### Quy trình nghiệm thu trên UI khi có kết nối browser

1. Vào một module, đếm master/detail đang hiển thị và nhận diện đúng pager/footer từng grid.
2. Lọc 2 cột trên một grid; kiểm tra `postData.filters.groupOp === 'AND'`, số `rules` và kết quả hiển thị sau khi dữ liệu đã load. Xóa từng filter để đối chiếu.
3. Chọn master ID A, kiểm tra các detail có request/trạng thái theo A; đổi sang B, xác minh dữ liệu detail đổi theo B.
4. Với master multiselect: tick A và B, kiểm tra `getGridParam('selarrrow')` trả cả hai; kiểm tra riêng từng detail nhận **ID vừa nhấp** hay **tập ID**, rồi so với yêu cầu nghiệp vụ. Phân biệt `selrow` với `selarrrow`.
5. Chỉ thực hiện thao tác lọc/chọn/đọc; không bấm tạo, sửa, xóa, hiệu lực, gửi mail hoặc các nút có tác dụng phụ.

**Trạng thái nghiệm thu:** Xác nhận bằng mã nguồn các mẫu trên; cần phiên browser có kết nối mới được đánh dấu “đã kiểm chứng tương tác thực tế”.


## Kiểm chứng Chrome trực tiếp qua Windows AI Bridge — 2026-12-02 (bổ sung)

- Đã kết nối vào **Chrome đang đăng nhập** tại `http://localhost/ancotrading/Default-Security.aspx` qua GitHub Issue #1 của `ngocnhanvo/windows-ai-bridge`, điều khiển thực (không chỉ xem mã nguồn).
- Đã **click module `YC CẬP NHẬT SP`** (control `c33`), Bridge trả `CONTROL_CLICKED`; snapshot tiếp theo hiện tab `YC cập nhật SP Loading…`, hai tab detail `Sản phẩm đổi giá, đóng gói` / `Các thay đổi khác`, cùng các input header của grid detail (`sp.ma_sanpham`, `tt.donggoi`, `tt.gia`, ...). Chưa thể khẳng định backend tải xong vì tab còn `Loading…`.
- Đã gửi `browser.fill` tới input lọc `sp.ma_sanpham` với chuỗi kiểm thử không khớp và gửi tiếp chuỗi rỗng để xóa; **cả hai trả `FIELD_FILLED`**, sự kiện input/change được kích hoạt, không submit form hoặc ghi dữ liệu. Đây là kiểm chứng thao tác filter trên DOM, **chưa phải kiểm chứng số dòng trả về hoặc AND thực tế từ backend**.
- Bridge v0.6.1 chỉ trả 50 controls liên kết/field, không expose jqGrid `tr.jqgrow` hay row count, nên **chưa thể click/chọn record Master hoặc quan sát số dòng detail** qua lệnh hiện tại. Không đánh dấu chọn master/detail/selarrrow là đã được test live.
- Đã bổ sung chức năng gridinfo/gridrow có giới hạn cho Windows AI Bridge v0.6.2 tại commit `5e9ba86b5ea31cc4af4dc13e105ae52bd58aee12`; Linux và Windows CI PASS, nhánh `stable-agent` đã được promote. Tuy nhiên **hai lần `agent.update` trên máy trả `WAB_UPDATE_V1 BLOCKED`** ở commit cũ `b90ad485`, do đó bản mới **chưa được cài lên máy** và không được báo hoàn tất kiểm chứng record. Không tự suy đoán nguyên nhân BLOCKED nếu chưa xem log nội bộ.

**Bước cần thực hiện khi bridge được nâng cấp thành công:** đọc `browser.controls` để thấy `kind:gridinfo` và `kind:gridrow`, click row Master (chỉ sau khi kiểm tra `OnSelectRow` không biến đổi dữ liệu), đọc lại số dòng/selected-state các grid rồi test master multiselect ở module `hosochungtu`; trả giao diện về trạng thái ban đầu.


## Nghiệm thu Chrome thật: Master/Detail và Multiselect (2026-12-02, Windows AI Bridge v0.6.3)

**Đã test live trên Chrome đang đăng nhập** tại `http://localhost/ancotrading/Default-Security.aspx`, không chỉ đọc source. Bridge được cập nhật từ v0.6.1 lên v0.6.2, sau đó v0.6.3; cập nhật đều nhận `WAB_UPDATE_V1 UPDATED`. Bản v0.6.3 trên Windows xác nhận `agent.status.version=0.6.3`, `browser.controls` hỗ trợ `gridinfo`, `gridrow`, `gridcheck` (checkbox jqGrid); CI Linux/Windows PASS (commit bridge `d34ad869a3e4128952ac46359d367b54cb6cb6fa`).

### YC cập nhật SP — Master một chọn, hai Detail

- Master `grid_ds_yeucaucapnhat`: **20 dòng đang hiển thị** trên trang, `multiselect no`. Ban đầu `0 selected`.
- Click trực tiếp dòng Master thứ 1: Bridge trả `CONTROL_CLICKED`; đọc lại `browser.controls` thấy **dòng 1 được chọn**, Detail `grid_ds_yeucaucapnhatDH` có **20 dòng đang hiển thị**.
- Click dòng Master thứ 2: quan sát trạng thái **dòng 2 được chọn**, dòng 1 bỏ chọn; Detail `grid_ds_yeucaucapnhatDH` tiếp tục hiện 20 dòng trong snapshot mới.
- Click tab con **Các thay đổi khác**: `grid_ds_yeucaucapnhatDH2` hiện **20 dòng đang hiển thị**, Master vẫn chọn dòng 2. Cả hai tab con đã được chuyển/xác nhận bằng grid ID thực tế.
- **Không kết luận dữ liệu chi tiết hai record giống nhau** chỉ vì số dòng hiển thị cùng bằng 20; Bridge chỉ trả cấu trúc, vị trí và số lượng, không đọc giá trị từng dòng.

### Hồ sơ chứng từ — Master Multiselect, Detail theo dòng tương tác gần nhất

- Đi theo menu A **CHỨNG TỪ** → menu B **HỒ SƠ**. Master `grid_ds_hosochungtu`: **100 dòng đang hiển thị**, `multiselect yes`, ban đầu `0 selected`.
- Click dòng Master thứ 1 bằng `gridrow`: Master có **1 selected**, Detail `grid_ds_chitiethsct` có **9 dòng đang hiển thị**.
- Click dòng Master thứ 2 bằng `gridrow`: Master vẫn **1 selected** (dòng 1 bị bỏ chọn, dòng 2 được chọn), Detail `grid_ds_chitiethsct` đổi sang **19 dòng**.
- Click checkbox dòng 1 bằng `gridcheck` trong khi checkbox dòng 2 đang tích: Master lên **2 selected**; cả checkbox dòng 1 và dòng 2 đều có `[checked]`, Detail `grid_ds_chitiethsct` đổi thành **9 dòng**. Như vậy Master thực sự hỗ trợ chọn nhiều bằng checkbox, nhưng Detail đang theo dòng vừa tương tác, **không gộp toàn bộ record được tick**.
- Click bỏ checkbox dòng 1 rồi dòng 2 để trả Master về **0 selected**; ảnh chụp trạng thái qua `browser.controls` xác nhận 0 selected, cả checkbox 1 và 2 unchecked. Sau đó sử dụng menu A/B để trở lại tab **YC cập nhật SP** và xác minh Master/Detail của module này hiện lại. Không lưu, xóa, hiệu lực, gửi mail hay thay đổi dữ liệu nghiệp vụ.
- Hành vi chọn nhiều **chưa trực tiếp đọc mảng `selarrrow` từ DOM**; đã xác minh bằng checkbox/selected count và đối chiếu source `Views/hosochungtu/master.ascx`: thao tác gửi mail hàng loạt dùng `selarrrow`, `OnSelectRow(ids)` của Detail dùng ID dòng vừa nhấp.

### Quy tắc kỹ thuật thực chứng cho AI sau

- Đọc `browser.controls` sau mỗi lần click để lấy `pageToken` mới; ID điều khiển và vị trí có thể thay đổi.
- `gridinfo` báo **số dòng đang hiện trong DOM**, không đại diện tổng bản ghi máy chủ; `gridrow` dùng để click dòng, `gridcheck` dùng để tick/bỏ tick trong lưới Multiselect. Click dòng và tick checkbox **khác nhau**, phải kiểm chứng từng trường hợp.
- Tab có nhãn `Loading…` có thể vẫn hiện khi dữ liệu các grid đã tồn tại; ưu tiên bằng chứng sau khi tải từ grid ID/row count.
- Một số nhãn liên kết chứa `CẬP NHẬT` bị cơ chế an toàn `browser.click` chặn (`ACTION_BLOCKED`) dù chỉ là tab điều hướng. Có thể dùng lại menu A → B, khi B là `kind:module`, để chuyển sang tab hiện hữu; không vượt chặn bằng script tùy ý.
- `Where implemented:` khung jqGrid `jqGrid.ascx`; module YC cập nhật `Views/yeucaucapnhat/master.ascx`, `donghang.ascx`, `donghangLog.ascx`, `inc-yeucaucapnhat.aspx`; module Hồ sơ `Views/hosochungtu/master.ascx`, `inc-hosochungtu.aspx`; Windows Bridge `extension/background.js`.

**Kết luận:** quy tắc phổ biến Master → Detail đã xác nhận thực tế trong hai module. Với master multiselect, **không áp đặt** detail lọc theo toàn bộ `selarrrow` nếu module thực tế chỉ cập nhật theo `OnSelectRow(ids)`. Luôn tự kiểm chứng trước mỗi module mới.


### Khảo sát in chứng từ theo báo giá 02/12/2026

Đã trực tiếp click và xác minh trên Chrome test: Nghiệp vụ → CHỨNG TỪ XK (`grid_ds_ctxkNV` → `grid_ds_ctxkDHNV`, 20 → 9 dòng hiển thị), Kế toán → HÓA ĐƠN (`grid_ds_hoadon` → `grid_ds_chitiethoadon`, 20 → 9), Nghiệp vụ → P/O (`grid_ds_po` → `grid_ds_chitietpo`, 20 → 9), Phát triển sản phẩm → HÀNG HÓA (`grid_ds_sanpham` → `grid_ds_quycachdonggoi`, 20 → 2), Hệ thống → QUY TẮC MÔ TẢ và Q/T BỘ CÁI (`grid_ds_bocai`). Chi tiết bằng chứng nguồn, mapping in, case chưa nghiệm thu và vấn đề extension xem tại [`ANCOTRADING_CUSTOMS_PRINT_SURVEY_2026-12-02.md`](ANCOTRADING_CUSTOMS_PRINT_SURVEY_2026-12-02.md). Chưa đọc file .xls, không suy đoán nội dung từ chỉ số lượng dòng.

## Nghiệm thu live báo giá Chứng từ + Kế toán — 2026-12-07

**Môi trường kiểm tra:** `http://localhost/ancotrading/`, Chrome tab đã giao cho Windows AI Bridge; source đối chiếu `ngocnhanvo/ancotrading@master`, commit chức năng `8af7990120c3b838de7e03e1351a3eba5ee44ed5`. Các `controlId/pageToken` của phiên kiểm tra không được tái sử dụng.

### Nghiệp vụ → CHỨNG TỪ XK

- Điều hướng live: click menu A **NGHIỆP VỤ** → module B **CHỨNG TỪ XK** → chọn một dòng master `grid_ds_ctxkNV` → **Trích Xuất Dữ Liệu**.
- Popup live đã xác nhận có **In Tờ Khai Hải Quan** và **In Danh Mục Khai Hải Quan (Mẫu 2)**. Cả hai đã được bấm xuất thật trong phiên 2026-12-07.
- File Tờ khai tải xuống được đọc bằng NPOI và xác nhận diễn giải theo dạng mới, ví dụ ghép chức năng/chủng loại/kiểu dáng, kích thước và hậu tố `hàng mới 100% không nhãn hiệu`.
- File Danh mục Mẫu 2 xác nhận header **Tổng số lượng cái**, print area tới cột I và giá trị số lượng cái hợp lệ. Dữ liệu mẫu đơn vị Cái khớp số lượng DB.
- Đối chiếu DB test `ancotrading.01.12.26`: `md_bo` có các cấu hình `X1` thuộc `S4/S5/S6`; số dòng bộ được đọc trực tiếp để phục vụ quy đổi. Không suy rộng số lượng cái của một mã nếu chưa đối chiếu cấu hình bộ thật.
- Where implemented: `App_Code/AncoPrintProductHelper.cs`, `PrintControllers/InToKhaiHQ/Default.aspx.cs`, `PrintControllers/InDanhMucKhaiHQ02/Default.aspx.cs`.

### Kế toán → HÓA ĐƠN

- Điều hướng live: click menu A **KẾ TOÁN** → module B **HÓA ĐƠN** → tick đúng một checkbox master `grid_ds_hoadon` → **Trích Xuất Dữ Liệu**.
- Source `inc-hoadon.aspx` xác nhận khi mở dialog, radio mặc định là **In thông tin hóa đơn** (`print_TTHD`); nút **In** mở `PrintControllers/More/print_TTHD.aspx?id=<selarrrow>`.
- Đã bấm **In** thật và file mới `Bảng thông tin xuất hóa đơn.xls` được tạo. NPOI đọc các dòng sản phẩm và xác nhận diễn giải thực tế `Chậu bột đá poly`.
- Đối chiếu DB test cho cùng nhóm mã: `md_chucnang.ten_tv = Chậu`, `md_chungloai.tv_ngan = " bột đá poly"`, phụ kiện rỗng; kết quả ghép khớp chính xác file xuất.
- Where implemented: `PrintControllers/More/print_TTHD.aspx.cs`, `PrintControllers/More/print_TTHDVND.aspx.cs`, `App_Code/AncoPrintProductHelper.cs`.

### Tốc độ Windows AI Bridge đã đo trong phiên

- `browser.bridge.status`: khoảng 1 giây.
- Các thao tác `browser.click` và `browser.controls` liên tiếp: thường khoảng 1–3 giây/lệnh theo timestamp GitHub.
- Mở file Excel bằng helper desktop chậm hơn, khoảng 4 giây; việc đọc trực tiếp file bằng NPOI trên self-host phù hợp hơn cho nghiệm thu nội dung.
- Luồng UI dùng tab đã ghim ở background; không reload extension, không activate tab, không focus cửa sổ Chrome trong luồng nghiệm thu bình thường.

### Cleanup sau nghiệm thu AncoTrading

Sau khi hoàn tất một lượt test, đóng popup/dialog `Trích Xuất Dữ Liệu` hoặc dialog con đã mở bằng nút **Thoát** nếu còn hiện; bỏ tick các dòng master chỉ được chọn để nghiệm thu; nếu đã mở Excel để xem file export thì đóng workbook/cửa sổ Excel do lượt test mở. Ưu tiên đọc `.xls` trực tiếp bằng NPOI khi chỉ cần xác minh nội dung để tránh mở Excel không cần thiết. Không đóng tab AncoTrading đã ghim và không đóng workbook có sẵn của người dùng.

**Bổ sung thực nghiệm 2026-12-07:** thao tác export AncoTrading có thể để lại một **cửa sổ Chrome riêng `about:blank`** dù dialog trong trang đã được đóng bằng **Thoát**. Vì vậy cleanup không được dừng ở việc đóng dialog DOM; phải kiểm tra và dọn cả cửa sổ con do lượt export tạo ra. Trường `pdfChildWindows` trong `browser.bridge.status` chỉ theo dõi child-window PDF của Anco1, nên giá trị `0` **không phải bằng chứng** rằng AncoTrading không còn popup.

Windows AI Bridge `stable-agent` từ extension **0.10.11** mở rộng action hẹp `browser.popup.close`: với **direct child window** có opener là tab project đã ghim, chỉ nhận các cửa sổ export an toàn gồm `about:blank`, `chrome://print` / `edge://print`, hoặc URL cùng site nằm dưới `/PrintControllers/`; có thể đóng nhiều direct child an toàn trong một lần (tối đa 8). Nếu mất opener metadata, fallback vẫn fail-closed: chỉ đóng khi có **duy nhất một** cửa sổ khác và cửa sổ đó chỉ có một tab `about:blank`. Action không activate tab hay focus Chrome. Full Bridge test sau thay đổi: **131 tests, 0 fail**.

Trong lượt nghiệm thu 2026-12-07, các file export được đọc **trực tiếp, read-only bằng NPOI/FileStream**; Microsoft Excel không được mở và `desktop.excel.inspect` trả `EXCEL_NOT_RUNNING`. `grid_ds_hoadon` đã được bỏ chọn và đọc lại xác nhận `0 selected`. Tuy nhiên ảnh kiểm tra sau đó cho thấy cửa sổ Chrome `about:blank` vẫn còn ở thời điểm đó, nên kết luận cleanup trước đó là **chưa đầy đủ** và đã được sửa quy trình như trên.
### Guard dialog in — tránh mở chồng dialog

Thực nghiệm ngày 2026-12-07 xác nhận nếu bấm **Trích Xuất Dữ Liệu** lần nữa khi dialog in cũ vẫn còn mở, trang legacy có thể tạo dialog/DOM in trùng nhau và làm trạng thái điều khiển bị mơ hồ.

Windows AI Bridge từ extension **0.10.10** xử lý theo nguyên tắc:

- Khi một dialog in được review (`#dialog-print-pkli-ctxk`, `#dialog-print-po`, `#dialog-print-hoadon`) đang hiển thị trong `.ui-dialog`, control **Trích Xuất Dữ Liệu** không còn được expose để click lần hai.
- Sau khi dialog đóng bằng **Thoát**, toolbar mới được expose lại.
- `pageToken` của snapshot trước khi mở dialog trở thành stale; không được tái sử dụng để bấm toolbar lần hai.
- Radio `rdoPrintType` chỉ được thao tác khi nằm trong dialog thật; DOM radio orphan/ẩn không phải control hợp lệ.

Quy trình nghiệm thu chuẩn: **mở đúng một dialog → chọn mẫu → In → xác minh kết quả → Thoát → đọc lại UI xác nhận dialog đã đóng → mới được mở dialog tiếp theo**.

**Regression cleanup sau phản hồi người dùng 2026-12-07:** thao tác lại live trên **NGHIỆP VỤ → CHỨNG TỪ XK**, chọn một master, mở **Trích Xuất Dữ Liệu**, chọn **In Danh Mục Khai Hải Quan (Mẫu 2)** và bấm **In**. Ngay sau khi in, `browser.controls` vẫn còn expose hai nút **In** và **Thoát**, tức dialog DOM **vẫn đang mở**; `browser.popup.close` lúc này trả `BLANK_CHILD_POPUP_NOT_FOUND`, nên không được dùng kết quả đó thay cho việc đóng dialog. Bắt buộc bấm **Thoát**, rồi đọc lại UI và chỉ chấp nhận cleanup khi nút **In/Thoát** của dialog đã biến mất. Lượt này sau **Thoát**: master được trả về **20 rows, 0 selected**, Excel `EXCEL_NOT_RUNNING`, popup `BLANK_CHILD_POPUP_NOT_FOUND`, Bridge `pendingJobs=0`.



## Nghiệm thu bổ sung đủ coverage Bộ/Cái + phụ kiện — 2026-12-07

**Môi trường:** localhost test `http://localhost/ancotrading/`, DB `ancotrading.01.12.26`, source `master`. Tất cả case dưới đây được lọc/chọn/xuất lại bằng UI thật trong cùng phiên, file `.xls` đọc trực tiếp bằng NPOI; không mở Microsoft Excel.

### Coverage quy đổi qua Danh Mục Khai Hải Quan (Mẫu 2)

- `Fl 00161-26`: UI detail xác nhận L3, X1, B2, B3. File thật xác nhận L3 `1 → 3 cái`, X1 `1 → 2 cái`, B2 `1 → 2 cái`.
- `25HA10008`: UI detail xác nhận S5, L2/L5, X1, X2, X4, B2/B3. File thật xác nhận S5 `12 → 60`, X1 `64 → 128`, X2 `40 → 80`, X4 `32 → 96`, L2 và B2 cũng nhân đúng số dòng bộ.
- `PH 00258-24`: UI detail xác nhận X1, X3, X5, X6 và B2/B3. File thật xác nhận X3 `32 → 64`, X5 `12 → 36`, X6 `6 → 24`; đồng thời B2 `3 → 6`, B3 `1 → 3` / `8 → 24`.
- `NY 00085-23`: UI được lọc/chọn lại và xuất **cả Mẫu 2 + Tờ khai**. File Mẫu 2 xác nhận `70-00300-S3-01` qty `22 → 66 cái`, mô tả `Chậu cói tráng xi măng hình tròn + Chân tre bộ 3 ... hàng mới 100% không nhãn hiệu`; file Tờ khai cùng case có `piecesPerUnit=3`. DB cùng lượt xác nhận `unitLabel=Bộ 3`, `pieceRows=3`, phụ kiện `Chân tre` và kích thước khớp file.
- DB read-only mới xác nhận quy tắc cấu tạo: X1/X2/X3 = 2; X4/X5 = 3; X6 = 4; B2 = 2, B3 = 3; L2 = 2, L3 = 3; S2/S3/S4/S5/S6 = 2/3/4/5/6 dòng cái.
- Source hiện hành: `AncoPrintProductHelper.LoadPieceCountMap()` đếm `md_bo_chitiet` theo `md_bo.ma_bo`; `GetPiecesPerProduct()` lấy mã bộ từ mã sản phẩm; `InDanhMucKhaiHQ02/Default.aspx.cs` ghi cột **Tổng số lượng cái** bằng `soLuong * soCaiTrongBo`.

### Coverage có phụ kiện

- DB chọn case `TA 00030-25`, hai mã hàng có `phukien_tv = Chân tre`.
- **NGHIỆP VỤ → CHỨNG TỪ XK**: lọc/chọn `TA 00030-25`, xuất **Danh Mục Khai Hải Quan (Mẫu 2)**. File thật:
  - `70-00300-01-01`: `Chậu cói tráng xi măng hình tròn + Chân tre KT 42.0x42.0x57.0H(cm) hàng mới 100% không nhãn hiệu`
  - `70-00300-02-01`: cùng quy tắc, có `+ Chân tre`.
- **KẾ TOÁN → HÓA ĐƠN**: lọc `TA 00030-25`, tick đúng một checkbox master, mở **Trích Xuất Dữ Liệu**, dùng mẫu mặc định **In thông tin hóa đơn** và bấm **In**. File thật `Bảng thông tin xuất hóa đơn (2).xls` có cả hai dòng diễn giải `Chậu cói tráng xi măng + Chân tre`.
- Source `BuildCustomsDescription()` ghép chức năng + chủng loại + kiểu dáng + `+ phụ kiện` + Bộ/Cái + kích thước + hậu tố; `BuildInvoiceDescription()` chỉ ghép chức năng + chủng loại + `+ phụ kiện`. `print_TTHD.aspx.cs` gọi trực tiếp `BuildInvoiceDescription(row)`.

### Cleanup cuối phiên

- Đóng toàn bộ dialog in bằng **Thoát**.
- Xóa filter tạm.
- `grid_ds_hoadon` trở về **20 rows, 0 selected**; checkbox hiển thị unchecked.
- `browser.popup.close` trả `BLANK_CHILD_POPUP_NOT_FOUND`: không còn blank child popup phù hợp để dọn.
- `desktop.excel.inspect` trả `EXCEL_NOT_RUNNING`: phiên này không mở Excel.
- `browser.bridge.status`: `pendingJobs=0`, Chrome client `ancotrading` hoạt động bình thường.

**Kết luận nghiệm thu:** coverage UI + file export + source + DB cho hàng Cái, S/L/B, X1–X6 và có/không phụ kiện đã đạt trên môi trường test. Không có thay đổi/deploy Azure production trong lượt nghiệm thu này.


## Tái xác minh sau khi hoàn tác Azure production — 2026-12-07

**Phạm vi:** chỉ GitHub/local test; **không triển khai hoặc thay đổi Azure production**.

- Windows AI Bridge hiện hành kết nối đúng tab ghim `http://localhost/ancotrading/`; `browser.bridge.status` trả `BROWSER_RELAY_RUNNING`, `pendingJobs=0`.
- UI được thao tác lại trong lượt xác minh: tại **NGHIỆP VỤ → CHỨNG TỪ XK**, lọc `NY 00085-23`, chọn đúng 1 master; detail live đọc được các dòng gồm `52-00600-L4-01 = 12`, `52-01300-S2-01 = 8`, `84-00100-S4-01 = 4`, `84-04500-L5-01 = 2` và các dòng liên quan.
- Mở lại **Trích Xuất Dữ Liệu** trên UI thật, xác nhận dialog hiện cả **In Tờ Khai Hải Quan** và **In Danh Mục Khai Hải Quan (Mẫu 2)**; sau đó đóng bằng **Thoát**. Không export lại file vì 5 file source nghiệp vụ hiện tại được xác minh blob-identical với commit chức năng đã nghiệm thu `8af7990120c3b838de7e03e1351a3eba5ee44ed5`.
- Năm file giữ nguyên byte-for-byte: `App_Code/AncoPrintProductHelper.cs`, `InDanhMucKhaiHQ02/Default.aspx.cs`, `InToKhaiHQ/Default.aspx.cs`, `print_TTHD.aspx.cs`, `print_TTHDVND.aspx.cs`.
- SQL test được chạy lại bằng workflow **Customs Bundle Local SQL Test**, chỉ SELECT. Kết quả hiện tại: X1 `[2,2,2]`, X2 `[2,2]`, X3 `[2]`, X4 `[3,3]`, X5 `[3]`, X6 `[4]`; `RESULT: BUNDLE_COUNTS_PASS`.
- Cleanup cuối lượt: filter đã xóa; `grid_ds_ctxkNV` trở lại **20 rows, 0 selected**; `browser.popup.close` → `BLANK_CHILD_POPUP_NOT_FOUND`; `desktop.excel.inspect` → `EXCEL_NOT_RUNNING`; Bridge `pendingJobs=0`.

**Kết luận:** chức năng Chứng từ/Hóa đơn vẫn đạt trạng thái nghiệm thu trên local test sau khi hoàn tác thay đổi Azure. Production Azure vẫn chưa triển khai hạng mục này.


## Regression localhost sau rollback Azure — 2026-12-07

**Phạm vi:** chỉ localhost/test + GitHub source. Không triển khai hoặc thay đổi Azure production trong lượt regression này.

- UI live: tab ghim `http://localhost/ancotrading/`, module **NGHIỆP VỤ → CHỨNG TỪ XK**. Chọn master invoice `NY 00310-26`; `grid_ds_ctxkNV` từ 20 rows/0 selected → 1 selected, detail `grid_ds_ctxkDHNV` có đúng **9 rows**.
- DB test read-only: guard bắt buộc DB `ancotrading.01.12.26`; invoice `NY 00310-26` có đúng 9 dòng. Tất cả case hiện tại là đơn vị `Cái`, hệ số = 1; các số lượng lần lượt `56, 24, 16, 22, 8, 42, 42, 30, 72`.
- Export live: mở đúng dialog **Trích Xuất Dữ Liệu** → chọn **In Danh Mục Khai Hải Quan (Mẫu 2)** → **In**. File mới `DanhMucKhaiHaiQuan-12_7_2026 10_47_58 PM.xls` được đọc trực tiếp trên self-host runner bằng parser read-only, không mở Microsoft Excel.
- File thật: header dòng 14 gồm `Mã | Diễn giải | Mã HS 8 số | Xuất sứ | Số lượng | Tổng số lượng cái | Đơn vị tính | Đơn giá | Thành tiền`; có đúng **9 dòng sản phẩm**. Với case Cái hiện tại, cặp `Số lượng → Tổng số lượng cái` là `56→56, 24→24, 16→16, 22→22, 8→8, 42→42, 42→42, 30→30, 72→72`. Tất cả mô tả đều có hậu tố `hàng mới 100% không nhãn hiệu`. Parser kết thúc `RESULT: XLS_ACCEPTANCE_OK`.
- Source GitHub master vẫn chứa `AncoPrintProductHelper.LoadPieceCountMap()`, `GetPiecesPerProduct()`, `BuildCustomsDescription()`, `BuildInvoiceDescription()`; Danh mục Mẫu 2 ghi `Tổng số lượng cái = soLuong * soCaiTrongBo`.
- Cleanup: dialog đã đóng; filter tạm đã xóa; `grid_ds_ctxkNV` trở về **20 rows, 0 selected**; `desktop.excel.inspect` → `EXCEL_NOT_RUNNING`; Bridge `pendingJobs=0`. **Không được** coi riêng `browser.popup.close → BLANK_CHILD_POPUP_NOT_FOUND` là bằng chứng desktop/taskbar sạch, vì action này chỉ nhìn popup/tab mà extension nhận diện được. Sau phản hồi người dùng ngày 2026-12-07, quy trình chuẩn bổ sung `browser.chrome.close-untitled-windows` để kiểm tra/đóng top-level Chrome window có tiêu đề `Không tên/Untitled`; lần xác minh mới trả `matched=0, closed=0, remaining=0`.
- Workflow/parser tạm chỉ dùng để nghiệm thu đã được xóa sau khi PASS.

**Kết luận:** sau khi Azure production được trả về trạng thái trước thay đổi, bản localhost/test vẫn PASS đầy đủ smoke regression UI + DB test + file export + source. Production vẫn **chưa triển khai** hạng mục này.


## Cleanup dialog/popup sau export — 2026-12-07

- Thực nghiệm live tại `NGHIỆP VỤ → CHỨNG TỪ XK`: sau khi mở **Trích Xuất Dữ Liệu**, chọn **In Danh Mục Khai Hải Quan (Mẫu 2)** và bấm **In**, modal `Trích Xuất Dữ Liệu` có thể vẫn còn mở; bắt buộc bấm **Thoát** và đọc lại controls để xác nhận modal đã biến mất.
- Không được kết luận cleanup sạch chỉ vì `browser.popup.close` trả `BLANK_CHILD_POPUP_NOT_FOUND`. Ảnh người dùng đã chứng minh trước đó có nhiều Chrome window `Không tên...` còn nằm ở taskbar dù action cũ không nhận diện.
- Windows AI Bridge đã bổ sung hai lớp cleanup:
  1. Extension `0.10.12`: `browser.popup.close` nhận direct/orphan export windows dạng `about:blank`, `chrome://print` và `PrintControllers` khi có tiêu đề rỗng/`Không tên`/`Untitled`.
  2. Windows Agent action `browser.chrome.close-untitled-windows`: fixed-purpose UI Automation, chỉ đóng top-level Chrome window có title chính xác `Không tên` hoặc `Untitled` (kèm hậu tố Google Chrome nếu có), không focus/activate Chrome và không nhận tham số tùy ý.
- Khi fix được cài xong, action interactive trả `UNTITLED_CHROME_WINDOWS_NOT_FOUND` với `matched=0, closed=0, remaining=0`, tức tại thời điểm kiểm tra cuối không còn window thuộc mẫu này để đóng. Vì vậy **không được ghi rằng fix đã trực tiếp đóng 3 cửa sổ trong ảnh**; chỉ ghi đúng rằng ảnh chứng minh cleanup cũ thiếu, fix mới đã được cài/test, và trạng thái cuối không còn cửa sổ phù hợp.
- Cleanup cuối của lượt nghiệm thu: modal đã đóng; `grid_ds_ctxkNV` = **20 rows, 0 selected**; detail = **9 rows, 0 selected**; `desktop.excel.inspect` → `EXCEL_NOT_RUNNING`; Bridge `pendingJobs=0`.


### Bổ sung cleanup sau export/in — 2026-12-07

Sau khi bấm **In** từ dialog **Trích Xuất Dữ Liệu**, không kết luận “đã sạch” chỉ từ một lớp kiểm tra. Thứ tự xác minh đã kiểm chứng:

1. Sau khi bấm **In**, phải đọc lại `browser.controls`. Thực nghiệm lại lúc 23:34 2026-12-07 cho thấy dialog **không tự đóng**: các control **In/Thoát** vẫn còn. Vì vậy cleanup bắt buộc phải click **Thoát** bằng `controlId/pageToken` mới nhất, rồi đọc lại UI; chỉ khi không còn **In/Thoát** và lại thấy `printmenu: Trích Xuất Dữ Liệu` mới được xem dialog đã đóng.
2. Gọi `browser.popup.close` để dọn child popup/tab mà Chrome extension nhận diện được. Kết quả `BLANK_CHILD_POPUP_NOT_FOUND` chỉ có nghĩa **extension không thấy popup thuộc scope này**, không đại diện cho desktop/taskbar.
3. Gọi `browser.chrome.close-untitled-windows` để dọn top-level Chrome window tiêu đề chính xác `Không tên`/`Untitled` (hoặc hậu tố `- Google Chrome`). Action này fixed-purpose, không nhận selector/path/title tùy ý. Trạng thái sạch phải có `remaining=0`; nếu không có cửa sổ thì trả `UNTITLED_CHROME_WINDOWS_NOT_FOUND` với `matched=0, closed=0, remaining=0`.
4. Nếu đã đọc file export bằng Excel, gọi `desktop.excel.inspect` và chỉ kết luận sạch khi Excel không còn workbook do lượt test mở; ưu tiên parser read-only để khỏi mở Excel.
5. Xóa filter test và đưa master grid về **0 selected** trước khi kết thúc.

Regression mới sau Bridge extension `0.10.12`: Mẫu 2 được in lại trên tab ghim. Ngay sau click **In**, `browser.controls` vẫn còn **In/Thoát** — modal không tự đóng. Agent phải click **Thoát** rõ ràng; sau đó `browser.controls` mới trở về `Trích Xuất Dữ Liệu`. Cleanup cuối: master `grid_ds_ctxkNV` về **20 rows, 0 selected**, `browser.chrome.close-untitled-windows` trả `matched=0, closed=0, remaining=0`, `desktop.excel.inspect` trả `EXCEL_NOT_RUNNING`, Bridge `pendingJobs=0`.


## Regression KẾ TOÁN → HÓA ĐƠN — 2026-12-07

**Phạm vi:** localhost/test + GitHub source + DB test. Không triển khai Azure production.

### UI thực tế
- Fresh navigation: **KẾ TOÁN → HÓA ĐƠN**.
- Master `grid_ds_hoadon`: invoice `NY 00310-26`, số phiếu `035/11-26`, đơn hàng `030/NY/PP-USA-26`.
- Detail `grid_ds_chitiethoadon`: đúng **9 rows**; tên hiển thị trước khi in là `Chậu bột đá poly Trơn`, ĐVT `Cái`, số lượng `56, 24, 16, 22, 8, 42, 42, 30, 72`.
- Mở **Trích Xuất Dữ Liệu**: dialog chỉ có **In/Thoát**. Đã bấm **In** với đúng master đang chọn, sau đó bấm **Thoát** và đọc lại controls để xác nhận dialog biến mất.
- File export thật: `Bảng thông tin xuất hóa đơn (3).xls`, LastWrite khoảng `2026-12-07 23:42:47 +07`, được đọc trực tiếp bằng parser read-only, không mở Excel.
- Workbook có đúng **9** cell mô tả sản phẩm bằng `Chậu bột đá poly`; target `NY 00310-26` xuất hiện trong cả 9 dòng. Quantity theo 9 dòng: `56, 24, 16, 22, 8, 42, 42, 30, 72`. Parser kết thúc `RESULT=INVOICE_XLS_ACCEPTANCE_OK`.

### Source
- `PrintControllers/More/print_TTHD.aspx.cs`: `viewReport()` gán `row["ten_sanpham"] = AncoPrintProductHelper.BuildInvoiceDescription(row)`.
- SQL in lấy `chucnang_tv`, `chungloai_tv`, `phukien_tv` từ master sản phẩm.
- `App_Code/AncoPrintProductHelper.cs`: `BuildInvoiceDescription()` ghép `chucnang_tv + chungloai_tv`; nếu có phụ kiện thì thêm `+ phukien_tv`. Không ghép kiểu dáng/kích thước/hậu tố hải quan vào mô tả hóa đơn.

### DB test
- Fresh UAT workflow xác nhận database `ancotrading.01.12.26`.
- `NY 00310-26` có đúng 9 dòng; DB trả `chucnang_tv = Chậu`, `chungloai_tv = bột đá poly`, `phukien_tv` rỗng cho cả 9 dòng.
- Theo đúng source helper, expected invoice description của case này là `Chậu bột đá poly`, khớp file export thật.

### Cleanup cuối
- `grid_ds_hoadon`: **20 rows, 0 selected**, checkbox row 1 unchecked.
- `grid_ds_chitiethoadon`: **9 rows, 0 selected**.
- Không còn dialog In/Thoát; chỉ còn `Trích Xuất Dữ Liệu`.
- `desktop.excel.inspect` → `EXCEL_NOT_RUNNING`.
- `browser.chrome.close-untitled-windows` → `UNTITLED_CHROME_WINDOWS_NOT_FOUND`, `matched=0, closed=0, remaining=0`.
- Bridge `pendingJobs=0`.
- Workflow parser tạm đã được xóa sau khi PASS.

**Kết luận:** hạng mục Kế toán — thay đổi cách ghép diễn giải hóa đơn đã PASS fresh regression UI + source + DB test + file XLS thật. Production Azure vẫn chưa triển khai hạng mục này.


### Root cause cửa sổ `about:blank` khi in Mẫu 2 — 2026-12-07

**Triệu chứng thực tế:** sau **Chứng từ XK → Trích Xuất Dữ Liệu → In Danh Mục Khai Hải Quan (Mẫu 2) → In**, Chrome có thể để lại một top-level window `Không tên - Google Chrome` tại URL `about:blank`.

**Nguyên nhân gốc đã xác minh trong source:** `Views/chungtuxuatkhoNV/master.ascx` dùng:
`window.open("PrintControllers/InDanhMucKhaiHQ02/?c_packinglist_id=...", "In Danh Mục Khai Hải Quan", ...)`.
Trong khi endpoint `PrintControllers/InDanhMucKhaiHQ02/Default.aspx.cs` trả `Content-Type: application/vnd.ms-excel` và `Content-Disposition: attachment`. Chrome bắt đầu tải attachment nhưng popup đã được tạo không có trang để giữ lại, nên nó có thể tồn tại thành `about:blank`.

**Fix:** riêng nhánh `printKhaiHQ02` đổi sang tải attachment bằng hidden iframe và xóa iframe sau 60 giây. Các loại print khác vẫn giữ `window.open()` vì có loại thực sự cần trang hiển thị. GitHub master commit chức năng: `1d8e0268d221675052cb0f80f4177b711dd643a4`.

**Xác minh localhost:**
- Patch local `D:\HeThongs\anco\hethong\Views\chungtuxuatkhoNV\master.ascx` có guard theo đúng block Mẫu 2 và kết thúc `RESULT=LOCAL_M2_NO_BLANK_FIX_READY`.
- Module **NGHIỆP VỤ → CHỨNG TỪ XK** được nạp lại từ localhost sau patch.
- Case test: master **20 rows / 1 selected**, detail **9 rows**.
- Click **In** bằng flow mới lúc `2026-12-07T16:56:27Z`.
- File thật mới xuất hiện: `DanhMucKhaiHaiQuan-12_7_2026 11_56_48 PM.xls`, `16384` bytes, `LastWriteTimeUtc=2026-12-07T16:56:48.3775578Z`, OLE magic `D0CF11E0A1B11AE1` → `RESULT=FRESH_M2_DOWNLOAD_OK`.
- Sau test, dialog không còn, filter test đã xóa, master trở về **20 rows / 0 selected**, Excel `EXCEL_NOT_RUNNING`, Bridge `pendingJobs=0`.
- Fix Bridge nhận thêm trường hợp tabs API đặt title `about:blank` được đưa vào `0.10.13` và vẫn hiện diện trong HEAD hiện tại `0.10.14`; installer của HEAD `64b9636a58e33a92c70cb7658145887e22d40c62` PASS. Tuy nhiên cửa sổ blank cũ người dùng đã thấy vẫn không xuất hiện trong scope Chrome/desktop session mà Bridge và self-host runner đọc được. Vì vậy **không được dùng** kết quả `BLANK_CHILD_POPUP_NOT_FOUND` hoặc runner count = 0 để khẳng định cửa sổ cũ trên desktop đã đóng.
- Bằng chứng fix không phụ thuộc desktop count: code Mẫu 2 đã loại bỏ `window.open()` khỏi đúng nhánh tạo attachment, và file mới được tải thành công qua flow mới.

**Ranh giới:** fix và nghiệm thu này chỉ ở GitHub/local test; **chưa triển khai Azure production**.


### Fix cửa sổ `about:blank` sau khi in Mẫu 2 — 2026-12-08

**Triệu chứng đã tái hiện trên localhost:** sau khi chọn **NGHIỆP VỤ → CHỨNG TỪ XK → Trích Xuất Dữ Liệu → In Danh Mục Khai Hải Quan (Mẫu 2) → In**, Chrome để lại một top-level window **`Không tên - Google Chrome`** có URL **`about:blank`**. Việc chỉ đóng dialog `In/Thoát` không xử lý cửa sổ trắng này.

**Nguyên nhân gốc trong source:** `Views/chungtuxuatkhoNV/master.ascx`, nhánh `printType == 'printKhaiHQ02'`, trước đây gọi:
```js
window.open(printURL + "?c_packinglist_id=" + pId, "In Danh Mục Khai Hải Quan", windowSize);
```
trong khi endpoint `PrintControllers/InDanhMucKhaiHQ02/Default.aspx.cs` trả file trực tiếp bằng `Content-Type: application/vnd.ms-excel` và `Content-Disposition: attachment`. Chrome bắt đầu tải file nhưng window vừa mở không có trang cần hiển thị, nên có thể nằm lại thành `about:blank`.

**Fix đã áp dụng:** commit source `1d8e0268d221675052cb0f80f4177b711dd643a4` đổi riêng nhánh Mẫu 2 sang hidden iframe:
- không dùng `window.open()`;
- iframe trỏ trực tiếp tới `PrintControllers/InDanhMucKhaiHQ02/?c_packinglist_id=...`;
- iframe tự remove sau 60 giây;
- các loại print khác giữ nguyên hành vi `window.open()` vì có loại thật sự cần hiển thị trang.

**Localhost đã sync có guard:** workflow test xác nhận `SOURCE_MATCHES=1`, `LOCAL_MATCHES=1`, `LOCAL_BRANCH_PATCHED`, `RESULT=LOCAL_M2_NO_BLANK_FIX_READY`. Chỉ block `printKhaiHQ02` được thay; không copy đè toàn file local đang có thay đổi khác.

**Regression live sau fix:** sau khi người dùng đóng hai cửa sổ `Không tên` còn lại từ các lượt trước, tab AncoTrading ghim được **reload rõ ràng** để nạp source localhost mới. Điều hướng lại **NGHIỆP VỤ → CHỨNG TỪ XK**, master `20 rows / 0 selected` → chọn 1 row, detail `9 rows` → mở dialog → chọn Mẫu 2 → bấm **In đúng 1 lần**. Command In được tạo lúc `2026-12-07T17:13:28Z`; file mới `DanhMucKhaiHaiQuan-12_8_2026 12_13_28 AM.xls` có `LastWriteTimeUtc=2026-12-07T17:13:28.8946056Z`, size `16384` bytes, workflow read-only kết thúc `RESULT=REPRO2_FRESH_CUSTOMS_DOWNLOAD_OK`.

**Xác minh desktop đã sửa đúng lớp:** helper Bridge `browser.chrome.close-untitled-windows` trước đây dùng UIAutomation/`MainWindowTitle` nên có thể bỏ sót top-level Chrome window phụ. Bridge đã đổi sang Win32 `EnumWindows` chạy hoàn toàn trong C# helper, lọc đúng process `chrome`, class `Chrome_WidgetWin_*`, title `Không tên|Untitled|about:blank` và đóng bằng `WM_CLOSE` không focus cửa sổ; source fix ở commit `d60f9fbb6be65741fb8522292aaca1943aca624a`. Sau đúng lượt In mới ở trên, verifier trả `UNTITLED_CHROME_WINDOWS_NOT_FOUND`, `matched=0, closed=0, remaining=0`; chạy lại sau cleanup vẫn cho cùng kết quả. Vì baseline cũ đã được người dùng đóng trước khi test và tab đã reload, đây là bằng chứng trực tiếp rằng lượt Mẫu 2 mới **không sinh thêm cửa sổ `Không tên/about:blank`**.

Sau test, dialog được đóng bằng **Thoát**, filter test được xóa, master trở về `20 rows, 0 selected`, `desktop.excel.inspect` → `EXCEL_NOT_RUNNING`, Bridge `pendingJobs=0`.


### Correction — Chrome window cleanup Unicode title (2026-12-08)

- GPT-6.2 fresh UAT read six new exports (104 product rows); the user's taskbar screenshot contradicted the earlier cleanup result `matched=0, remaining=0`: two print windows remained. Do not treat a zero match alone as proof of desktop cleanup.
- Confirmed root cause on the actual Windows machine: Windows PowerShell default decoding of the installed UTF-8-without-BOM script corrupted the Vietnamese title. Deployment run `47885719933` logged `OLD_DEFAULT_DECODING_MATCH=False`, `OLD_UTF8_DECODING_MATCH=True`, `UNTITLED_CHROME_TITLE_SELFTEST_OK` and `REVIEWED_CLEANUP_HELPER_INSTALLED`.
- Bridge `stable-agent` commit `8b9a8afc41e8493719a781c34de09149ec66714b` uses ASCII-safe C# Unicode escapes for the Vietnamese title, checks that Chrome is visible on the enumerated desktop, revalidates matching HWNDs before closing, and counts actual destroyed HWNDs instead of accepted WM_CLOSE messages. Limit is now two exact-title matches per invocation; use only for confirmed test-owned windows, never arbitrary user windows.
- Positive live regression against the two windows intentionally left by the user: Issue #2 comment `7491307270` returned `UNTITLED_CHROME_WINDOWS_CLOSED`, `matched=2, closed=2, remaining=0`. No extra print, Chrome restart, or AncoTrading business-code/DB/production change was needed.
- For future UAT, clean up immediately after each export where practical. Distinguish `NOT_FOUND` or `DESKTOP_UNVERIFIED` from verified closure; if the user reports remaining windows, treat that as contradictory evidence and diagnose instead of declaring DONE.


### P/O fee QA on pinned tab — exact verified route (2026-12-08)

1. Through `windows-ai-bridge/stable-agent` Issue #2 mailbox, `browser.bridge.status` showed pinned `targets: ["ancotrading"]`. `browser.active(site="http://localhost/ancotrading/")` returned the signed-in `Default-Security.aspx` tab. **No foreground activation** was used.
2. `browser.controls` → click **NGHIỆP VỤ** (menu A) → new `browser.controls` → click **P/O** (menu B) → new `browser.controls` showed `grid_ds_po`, filter field `dh.sochungtu`, and `dh.amount`; use fresh `pageToken` for every click/fill and a fresh `gridToken` for bounded `browser.grid.read`.
3. For allocated-fee sample **242/POTTERYPOT-26**, `grid_ds_po` displayed Amount **197,800.00**. Filtered **002/REDFIELD-26** displayed stored Amount **4,910.52** (expected recalculated 5,020.52 on TEST DB; effective historic order not updated). After temporary filter, clear `dh.sochungtu` with `browser.fill(value="")`.
4. Filter the grid by 242, click its **single master row**, confirm `1 selected` and detail grid `grid_ds_chitietpo` has **2 rows**. Click the toolbar **Trích Xuất Dữ Liệu**. The print modal contains `In` and `Thoát`. Default option `Chiết xuất đơn hàng` calls `PrintControllers/InDonHang/?c_donhang_id=...&type=xls`; source `inc-po.aspx -> funcPrint`. After `In`, confirm the actual workbook using NPOI (without opening Excel). [QA #48004885980](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48004885980) confirmed total 197,800 and zero visible standalone fee rows.
5. **Mandatory cleanup after export:** `browser.controls` fresh → click modal **Thoát**, then new controls → click checked `gridcheck` to unselect. Fill `dh.sochungtu` with empty string. Confirm grid 20 rows, 0 selected, modal gone. Check `browser.bridge.status` `pdfChildWindows=0` and `desktop.excel.inspect=EXCEL_NOT_RUNNING`. The two newly generated QA workbook files were verified and removed by [cleanup #48005289006](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48005289006); do **not** delete arbitrary files or close user workbooks.

**Limitations:** PDF path `type=pdf` not yet executed/verified; the print dialog radios for **In đơn hàng** were not present among the available Bridge `printchoice` controls, so do not substitute a guessed click. No permission to change Azure production. The test-specific `pageToken`/`controlId`/row indexes above are **not reusable** after tab state changes.

### Luồng in tên sản phẩm + phụ kiện không có dấu `+` — kiểm chứng 2026-12-08

Thực hiện bằng **tab đã ghim** `http://localhost/ancotrading/` và Windows AI Bridge Issue #2, không focus Chrome hoặc mở Chrome mới. Sau mỗi click dùng `browser.controls` mới, không dùng lại `pageToken/controlId` khi DOM thay đổi.

- **Tờ khai / INV:** Click menu A `NGHIỆP VỤ` → menu B `CHỨNG TỪ XK`. Grid master `grid_ds_ctxkNV`: lọc trường `dh.sodh` bằng `001/ABYAT SAUDI-26`, đợi còn 1 dòng, click dòng đó (selectedCount=1). Trên pager click `Trích Xuất Dữ Liệu` → dialog `#dialog-print-pkli`: chọn `In Tờ Khai Hải Quan` hoặc `In Invoice`, rồi bấm `In`. Output tương ứng `ToKhaiHaiQuan*.xls` (`PrintControllers/InToKhaiHQ/Default.aspx.cs`) / `Invoice*.xls` (`PrintControllers/InInvoice/Default.aspx.cs`), đọc bằng NPOI thay vì mở Excel. Bằng chứng [HQ #48018412681](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48018412681), [INV #48018770575](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48018770575).
- **Hóa đơn kế toán:** Click menu A `KẾ TOÁN` → menu B `HÓA ĐƠN`. Grid master `grid_ds_hoadon`: filter `dbo.LayChungTuDonHang(inv.c_packinginvoice_id)` bằng `001/ABYAT SAUDI-26`; dòng test đọc lại `sophieu=002/12-26`, `so_inv=AB 00315-26`. Click dòng master, pager `Trích Xuất Dữ Liệu` → `#dialog-print-hoadon`: `In thông tin hóa đơn` được chọn mặc định trong `inc-hoadon.aspx`; bấm `In`. File .xls được xác minh [#48020553749](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48020553749).
- **Cleanup bắt buộc:** Click `Thoát` để đóng dialog, nhấp lại checkbox dòng đã chọn nếu đang checked, xóa filter tạm bằng `browser.fill(value="")` rồi kiểm tra grid trở về 20 dòng/0 chọn. Chỉ xóa đúng file QA theo thời điểm xuất, mã chứng từ và hash, không dọn file do user tạo; [cleanup #48019254228](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48019254228) và [#48021109159](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48021109159).

**Source mapping:** helper `App_Code/AncoPrintProductHelper.cs`, print INV `PrintControllers/InInvoice/Default.aspx.cs` và `PrintControllers/InPO/Invoice.aspx.cs`, print hóa đơn `PrintControllers/More/print_TTHD.aspx.cs`. Đây là nghiệm thu **IIS test**, không phải Azure production.

## Đối chiếu trực tiếp lưới Hóa đơn — 2026-12-08 (read-only)

- **Môi trường:** tab Chrome `http://localhost/ancotrading/Default-Security.aspx` đã được ghim bởi Windows AI Bridge; relay trả `BROWSER_RELAY_RUNNING`, một Chrome client, `pdfChildWindows=0`.
- **Màn hình thực tế:** phiên kiểm tra đã mở sẵn **Kế toán → HÓA ĐƠN** và một dòng hóa đơn đang được người dùng chọn. Agent **không click, không đổi dòng, không focus Chrome**; chỉ dùng `browser.active → browser.controls → browser.grid.schema → browser.grid.read`.
- **Grid:** `grid_ds_hoadon` (20 dòng, 1 được chọn) → `grid_ds_chitiethoadon` (1 dòng). Schema detail gồm `ma_sanpham`, `ten_sanpham`, `ten_dvt`, `soluong`, `dongia`, `thanhtien`, `mota`. Giá trị `Tên SP` thực tế của dòng đọc là `Bộ bàn xi măng Cạnh bo`, đúng với **công thức cũ có đề tài** và khác quy tắc bản in mới.
- **Source mapping:** `inc-hoadon.aspx -> grid_ds_chitiethoadon`, `Controllers/HoaDonChiTietController.ashx -> load()`, `Controllers/TaoPackingListController.ashx -> ProcessRequest()` tạo `c_hoadon_ct.ten_sanpham`. Commit `ecfef816` từng thử tính lại tên trên lưới nhưng đã **đảo ngược theo quyết định mới**: hóa đơn cũ giữ nguyên tên đã lưu trên cả lưới và mẫu in; chỉ tạo hóa đơn mới mới dùng `BuildInvoiceDescription(chức năng, chủng loại, phụ kiện)`.
- **Giới hạn:** đây là bằng chứng **UI hiện hữu trước khi xác nhận đồng bộ runtime** với commit mới, không phải nghiệm thu kết quả sau deploy. Cần xác nhận IIS test đã dùng source sau khi đảo ngược, đọc lại tên trên lưới hóa đơn cũ (phải không thay đổi). Chỉ nghiệm thu việc tạo hóa đơn mới trên dữ liệu test khi được phép. PageToken/gridToken của phiên này không được tái sử dụng.
- **Cleanup:** không tạo dialog/workbook, không thay đổi selection, tab hay dữ liệu nghiệp vụ; không cần đóng thứ gì.

## Nghiệm thu mới: hóa đơn cũ và tạo tên hóa đơn mới — 2026-12-08

- **Source + máy test:** `ancotrading/master` commit `fb6cedc81b0f310a9dccdf584bbec225e64670db` đã được đưa vào `D:\\HeThongs\\anco\\hethong` (IIS `/ancotrading`), precompile toàn bộ WebForms thành công với `aspnet_compiler.exe` ở thư mục tạm [run #48072140793](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48072140793).
- **UI kiểm chứng mới trong lượt:** qua Bridge Issue #2, reload tab đã ghim trong background, click **KẾ TOÁN → HÓA ĐƠN**, chọn một dòng rồi đọc `grid_ds_chitiethoadon`: mã `42-05101-XX-26`, `Tên SP` vẫn là **Bộ bàn xi măng Cạnh bo**. DB test `ancotrading.01.12.26` xác nhận đúng bản ghi snapshot (so sánh Unicode-escaped thay vì literal PowerShell bị sai mã hóa).
- **Bản in thật:** chọn một hóa đơn cũ → `Trích Xuất Dữ Liệu` → `In` mẫu **In thông tin hóa đơn**. NPOI đọc tệp XLS mới 343.552 byte, xác nhận cả mã `42-05101-XX-26` lẫn tên lịch sử **Bộ bàn xi măng Cạnh bo**, [run #48071815163](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48071815163). Đã đóng hộp thoại, bỏ chọn dòng về 0, xác nhận không có PDF child window; chỉ tệp XLS do bài test tạo được xóa an toàn [run #48072319785](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48072319785).
- **Tạo tên mới:** source IIS `Controllers/TaoPackingListController.ashx` gọi overload `AncoPrintProductHelper.BuildInvoiceDescription(chức năng, chủng loại, phụ kiện)` khi tạo `c_hoadon_ct`. File C# helper thực trên máy đã biên dịch và đối chiếu **15 sản phẩm có phụ kiện lấy từ DB test**, gồm giữ nguyên dấu `+` có sẵn. [Run #48070885623](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48070885623) và precompile toàn bộ website [#48072140793](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48072140793) đều PASS.
- **Giới hạn:** không POST tạo hóa đơn mới trong lần QA vì tạo chứng từ thay đổi dữ liệu thật. GET trực tiếp vào handler bị redirect `/ancotrading/Login.aspx`, vì vậy HTTP 200 đó không chứng minh handler chạy; **không khẳng định đã nghiệm thu tạo hóa đơn thực tế**. Khả năng biên dịch handler được xác nhận bằng precompile website, còn kết quả tên mới được xác nhận với dữ liệu DB test qua hàm C# thật.
- **Git local:** sau preflight có 28 đường dẫn chỉnh sửa cục bộ (33 dòng status), 0 staged; 7 đường dẫn giao nhau với upstream đều bằng nội dung khi chuẩn hóa CRLF. Đã sao lưu và fast-forward toàn bộ Git `master` an toàn từ `baa9789f` tới `fb6cedc`, kiểm tra lại SHA-256 tất cả 28 tệp gốc, HTTP localhost 200, [run #48073720774](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48073720774). Không dùng `reset --hard`, không chạm Azure production.

## Nghiệm thu end-to-end tạo tên hóa đơn mới — 2026-12-08 (local test, hoàn tất)

**Phạm vi:** chỉ test IIS `http://localhost/ancotrading/`, DB `ancotrading.01.12.26`; không đụng Azure production.

- **Bridge/UI mới:** menu A **NGHIỆP VỤ** → menu B **CHỨNG TỪ XK** → nút jqGrid `Tao Packing List Invoice Cùng PO` ở `grid_ds_ctxkNV-pager` → tab `Tạo Packing List - Invoice Cùng PO`. Extension `windows-ai-bridge/stable-agent` v0.10.24 cho phép 2 nút mở màn hình tạo, chỉ các ô được review, không focus Chrome. Chỉ dùng Issue #2 persistent Agent, không GitHub Actions điều khiển tab.
- **Dữ liệu thực tế:** lọc PO `001/ABYAT SAUDI-26`, có đúng một phiếu XK HIEULUC chưa lập Invoice. Chọn đúng một checkbox xuất kho; lưới chi tiết trả mã `42-05101-XX-26`, số lượng `50`. Chọn chế độ nhập số thủ công, dùng `UAT-INV-NAME-20261208`, nhập M/V và nơi đến giả lập; bấm Tạo → **Có** trên dialog. Không chuyển hiệu lực.
- **Đối chiếu sau lưu:** chạy SQL read-only trực tiếp trên DB test, thấy đúng **1 dòng**, trạng thái `SOANTHAO`, mã `42-05101-XX-26`, số lượng `50`, `c_hoadon_ct.ten_sanpham = Bộ bàn xi măng Chân gỗ tràm`; khớp **chức năng + chủng loại + phụ kiện** từ `md_sanpham`. Phiếu XK vẫn `cr_invoice=0`. [UAT DB #48079852601](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48079852601).
- **Đối chiếu lưới thật:** **KẾ TOÁN → HÓA ĐƠN**, filter `hd.so_inv=UAT-INV-NAME-20261208`, chọn dòng master; `grid_ds_chitiethoadon` đọc được mã `42-05101-XX-26`, `Tên SP = Bộ bàn xi măng Chân gỗ tràm`, `Số lượng = 50`. Đây là nghiệm thu giao diện thật của lần chạy, không chỉ source.
- **Đối chiếu bản in thật:** `Trích Xuất Dữ Liệu → In` mẫu mặc định, file XLS mới lúc 2026-12-08 14:22:25 UTC, NPOI đọc 188 ô, xác nhận mã sản phẩm, số Invoice thử, tên chuẩn và **0 dấu `+` tự chèn** trong ô tên. [XLS UAT #48080682660](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48080682660). Chỉ file XLS vừa tạo được xóa sau khi đọc PASS.
- **Dọn dữ liệu thử:** đã đóng hai dialog, bỏ tick chọn hóa đơn, xóa filter `hd.so_inv` và kiểm tra master về `20 rows, 0 selected`. SQL transaction có guard kiểm tra DB test, số phiếu duy nhất, trạng thái SOANTHAO, tuổi chứng từ, nội dung 1 dòng, chưa phát sinh tham chiếu thu/chi và phiếu XK chưa hiệu lực Invoice. Xóa chính xác `c_hoadon_ct`, `c_hoadon`, `c_dongpklinv`, `c_packinginvoice` của UAT; sau commit còn **0** chứng từ UAT và hóa đơn cũ `Bộ bàn xi măng Cạnh bo` vẫn tồn tại. [DB cleanup #48081475893](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48081475893).
- **Giới hạn:** nghiệm thu end-to-end cho **một dòng sản phẩm có phụ kiện**; các trường hợp dấu `+` có sẵn và nhiều dòng đã có kiểm thử hàm/source, chưa được lập chứng từ mới riêng. Không xem việc test UAT là đã triển khai Azure production.


## DSDH/3048/26 — ANCO1 chưa gửi, không thể hiệu lực bằng quy trình chuẩn (2026-12-09)

- **Yêu cầu từ anh Tâm:** screenshot `D/S Đặt Hàng`, chứng từ `DSDH/3048/26`, PO `001/ABYAT-26`, trạng thái **Chưa Gửi**; nhờ "HL giùm a đơn này" để xuất thử phần **phí phân bổ**. Chỉ có yêu cầu hiệu lực, **không có yêu cầu gửi ra ngoài hoặc bỏ kiểm tra đã nhận**.
- **UI mới đã kiểm tra thật:** bật lại Scheduled Task `ANCO Persistent Local Agent` do Task ở `Ready`, relay 17761 lúc đầu chưa chạy, sau đó Bridge Issue #2 báo `BROWSER_RELAY_RUNNING`, client Chrome có tab AncoTrading được ghim. Click `NGHIỆP VỤ` → `D/S ĐẶT HÀNG` → filter `dsdh.sochungtu=DSDH/3048/26`; grid `grid_ds_dathang` trả đúng 1 dòng, `Trạng thái=Chưa Gửi`, `Ngày xong hàng=24/12/2026`. Dọn lại filter, grid trở về **20 dòng, 0 chọn**, không mở popup, không hiệu lực.
- **DB read-only trên test** `ancotrading.01.12.26`: `md_trangthai_id=SOANTHAO`, `trangthai=NULL`, NCC `ANCO1`, PO `001/ABYAT-26`, 2 dòng chi tiết, 0 kế hoạch xuất hàng liên kết tại thời điểm đọc. [QA run #48220260779](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48220260779).
- **Nguồn hiện tại:** `inc-ds-dathang.aspx → funcActivePI()` gọi `Controllers/DanhSachDatHangController.ashx?action=activepi&piId=...`; `activePI()` chỉ cho NCC ANCO1/ANHIEPLUC chuyển sang `HIEULUC` nếu `trangthai=DAHIEULUC` (riêng ANBINH có điều kiện khác), đồng thời tạo `c_kehoachxuathang` ở `SOANTHAO`. Khi client nhận "thành công", còn gọi `sendbasewebhook` ra Base.vn. Vì chứng từ đang `trangthai=NULL`, không được tự gán trạng thái "Đã nhận", cập nhật thẳng `HIEULUC` hoặc kích hoạt webhook để thử. Chưa có hiệu lực thành công.
- **Checkpoint an toàn:** cần phản hồi nhận đơn ANCO1 hợp lệ (`DAHIEULUC`) và xác minh đường truyền thông báo ra ngoài trước khi thực hiện hiệu lực thường lệ; nếu chỉ thử trên DB test mà không gửi, phải có quyết định rõ cho tình huống giả lập/ngoại lệ test và chặn Base webhook. Không thao tác Azure production.

### Ngoại lệ test theo chỉ định trực tiếp — chỉ đổi trạng thái hiệu lực (2026-12-09)

- **Quyết định mới của người dùng:** với riêng `DSDH/3048/26` trên môi trường test, chỉ cần đổi trạng thái sang **Hiệu lực**, **không cần đi theo nghiệp vụ** nhận đơn/gửi đơn. Quyết định này thay checkpoint chờ `DAHIEULUC` ở trên cho trường hợp test cụ thể này; không suy rộng sang production hoặc chứng từ khác.
- **Cách thực hiện:** không gọi `funcActivePI()/activePI()`, không tạo `c_kehoachxuathang`, không gọi `sendbasewebhook`. Cập nhật trực tiếp đúng một cột `c_danhsachdathang.md_trangthai_id` từ `SOANTHAO` → `HIEULUC` trên DB test `ancotrading.01.12.26`, có guard đúng chứng từ `DSDH/3048/26`, PO `001/ABYAT-26`, NCC `ANCO1`.
- **DB readback mới:** workflow [#48224935360](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48224935360) kết thúc **SUCCESS**; `before_status=SOANTHAO`, `after_status=HIEULUC`, `remote_state=<NULL>` giữ nguyên, `plan_count=0` giữ nguyên. Không thao tác Azure production.
- **UI đọc lại sau cập nhật:** Bridge Issue #2 xác nhận tab ghim AncoTrading vẫn hoạt động; dòng đang chọn là `DSDH/3048/26` và cột hiển thị **Trạng thái = Chưa Gửi**. Đây là đúng thiết kế vì cột đó đọc `dsdh.trangthai` (trạng thái gửi/nhận), còn trạng thái hiệu lực là `dsdh.md_trangthai_id` (cột `TT`, không được Bridge đọc cell). Vì yêu cầu là status-only, **không đổi `trangthai` sang Đã nhận/Đã gửi**.
