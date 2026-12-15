# Business Logic

This file is the durable business-rule memory for AncoTrading.

Only record rules that are useful beyond a single implementation session. Keep exact formulas in code/DB when possible; document their business meaning, version boundary and implementation location here.

---

## Nexxdecor — product code and image filename compatibility

### Nexxdecor variants use a two-letter third block

**Status: Confirmed**

Nexxdecor products imported into the shared Anco catalogue use the same 14-character / 4-block product-code shape:

```text
NN-NNNNN-AA-NN
```

For Nexxdecor, block 3 is exactly two alphabetic characters. Classification is based on the complete two-letter block shape; individual letters are not banned. For example, `TB` is a valid Nexxdecor block.

Examples:

- `36-02305-TC-01` is a valid Nexxdecor code/image basename.
- `42-01400-TW-16` is a valid Nexxdecor code/image basename.
- `42-05101-TB-16` is a valid Nexxdecor code/image basename.

Product image uploads must accept these Nexxdecor basenames in addition to the existing Anco filename formats. The upload rule must stay aligned with the Nexxdecor code classification used by the public product-detail flow so the same code is not accepted in one path and rejected in another.

Special `XX` rule:

- `NN-NNNNN-XX-NN` represents a Nexxdecor table/chair set MAHH.
- The product-detail response must leave Packing, Pallet size, Q'ty cont and Available sizes empty for `XX`.
- Colors remain available and selectable normally.
- `XX` remains the product-code block used when the selected color is added to the inquiry list; it is not a visible size option.

**Where implemented:**

- `Controllers/UserQRCodeController.ashx` -> `getInfo(HttpContext context)` — classifies Nexxdecor product variants.
- `Controllers/UploadFileWeb.ashx` -> `ProcessRequest(HttpContext context)` — validates product image filenames before saving.
- `App_Code/SignalR/MainHub.cs` -> `PreviewAll(dynamic arrSP)` — supplies inquiry/cart preview data; `XX` must return empty packing fields instead of omitting them.
- `App_Code/SignalR/Objects.cs` -> `Inquiry_QRCode.CreateWBQuotation()` — quotation export must include `XX` products even when they have no default packaging or default loading-port row; packing/package-count/loading-port cells stay blank when data is absent.

---

## Orders — order-line derived fields and formula versioning

### Formula selection by order creation date

**Status: Confirmed**

A previously established AncoTrading requirement is that some order-line calculation logic has an old and a new formula. The formula version is selected using the **order's creation date (`ngaytao`)**:

- orders created before the agreed migration/cutover date use the old formula;
- orders created on/after that date use the new formula.

This preserves historical orders while allowing the new calculation for newer orders.

**Important:** the exact cutover date and current formula expressions must be verified from the current SQL trigger/code before modifying this behavior. Do not guess the date from this document.

**Where implemented:**

- SQL Server trigger `[dbo].[updateCBMCBFPO]` on `[dbo].[c_dongdonhang]` — known implementation point from prior project work; verify against the current production/database script before editing.

**Related:**

- order header (`c_donhang`)
- order lines (`c_dongdonhang`)
- order creation date (`ngaytao`)
- derived order-line fields handled by the trigger

**Notes:**

The trigger has historically updated multiple derived order-line values. When changing one formula, inspect the complete trigger and both old/new branches so historical compatibility is not accidentally removed.

---

## Orders — fee allocation

### Allocation is only valid for editable draft orders

**Status: Confirmed**

Order-fee allocation (`phanBoPhi`) is guarded by order state and required data:

- the order must be in the system's draft/`SOANTHAO` state before allocation is allowed;
- the order must contain order lines;
- active order fees must exist before fee allocation can proceed;
- total order-line quantity must be greater than zero.

The allocation calculates per-unit add/subtract fees from active `c_phidonhang` records. When allocation succeeds, each `c_dongdonhang` receives the same calculated per-unit values in both the live fee fields and the allocation snapshot fields:

- `phi = phi_pb =` allocated add fee (`phiCong`);
- `phitru = phitru_pb =` allocated subtract fee (`phiTru`).

`phi_pb` and `phitru_pb` therefore preserve the values produced specifically by the **"Phân bổ phí vào dòng hàng"** action, while the existing `phi` and `phitru` fields continue to receive the same values for compatibility with existing behavior.

**Where implemented:**

- `Controllers/PhiDonHangController.ashx` -> `phanBoPhi(HttpContext context)`.

**Related:**

- `c_donhang`
- `c_dongdonhang.phi`
- `c_dongdonhang.phitru`
- `c_dongdonhang.phi_pb`
- `c_dongdonhang.phitru_pb`
- `c_phidonhang`
- `Helper.SOANTHAO`

---

## INV — phí P/O chỉ mang sang khi chưa phân bổ (duyệt phát hành 2026-12-12)

**Status: Confirmed — project owner authorized release of the 2026-12-09 tested change on 2026-12-12.**

When **creating a new** Packing List / Invoice from the PO's shipping documents, carry the PO fee into the separate INV fee fields only if the PO fee has **not** already been allocated into order lines:

- `c_phidonhang.daphanbo = 1`: the fee is already accounted for in item prices; exclude it from `c_packinginvoice.giatricong_po`, `giatritru_po`, `diengiaicong_po`, and `diengiaitru_po`.
- `daphanbo = 0` or `NULL`: preserve existing add/subtract fee and description carryover.
- Existing/historical INV records are never rewritten by this change. Do not change old INV names or unrelated test-only DSDH states.

**Where implemented:** `Controllers/TaoPackingListController.ashx -> ProcessRequest()`, four fee-aggregate/description queries with `isnull(daphanbo, 0) = 0`. The source flag is set during `Controllers/PhiDonHangController.ashx -> phanBoPhi()`.

**Acceptance evidence from 2026-12-09 local test:** `001/AEPIC-26`: allocated +500 fee resulted in new INV fee = 0; `001/DPI Import-24`: unallocated +200/-1781 were preserved; a historical AEPIC INV remained unchanged. Temporary UAT INV records were cleaned up. Production UI was not independently retested in the release turn.

**Deployment on 2026-12-12:** GitHub `master` patch `2ca7dd9c70a0a07f44c418509ae7b3bf129e2209` was mirrored to Azure DevOps `master` commit `c6c8b84ec3aba75eaf90b6af68b77aeadeb56feb`; schema preflight and remote SHA readback PASS: https://github.com/ngocnhanvo/ancotrading/actions/runs/48977526643 . No SQL migration was required. This is independent of the still-blocked P/O `amount` reconciliation release and the separate `c_packinginvoice_phanbo` deposit ledger migration.

---

## PO — order-line fee editability

### `phi` / "Phí cộng" is intended to be editable by default

**Status: Confirmed**

In the PO order-line Add/Edit form under `#donhang-details-1`, the field `phi` (display label **"Phí cộng"**) is intended to be editable by default while the surrounding PO/order state permits editing.

The jqGrid column may correctly declare `editable: true` but still render as locked if its `editoptions` contains `disabled: true`:

```js
{
    name: 'phi',
    label: 'Phí cộng',
    index: 'ddh.phi',
    editable: true,
    editoptions: { defaultValue: '0', disabled: true }
}
```

Therefore, when diagnosing a PO fee field that appears permanently locked, inspect `editoptions.disabled` before adding new permission or JavaScript unlock logic. To restore the intended default editability, remove `disabled: true` (or otherwise ensure it is not disabled).

**Where implemented:**

- `Views/po/cacdongpo.ascx` — jqGrid order-line column definition for `name: 'phi'`; this is the PO detail UI loaded under `#donhang-details-1`.
- `Controllers/DongDonHangController.ashx` -> `edit(HttpContext context)` — server accepts `Request.Form["phi"]`, validates that the value is non-negative, and assigns it to `c_dongdonhang.phi` for editable draft orders.

**Related:**

- `c_dongdonhang.phi`
- PO detail tab `#donhang-details-1`
- `Helper.SOANTHAO`

**Notes:**

Do not confuse jqGrid's `editable: true` with the final enabled/disabled state of the generated input. `editoptions: { disabled: true }` overrides the practical ability to type into the field even though the column itself is marked editable.

---

## PO — tiền cọc đã phân bổ qua Invoice hiệu lực

**Status: Inferred (đồng nhất với logic phân bổ cọc Invoice hiện tại)**

- **Đã cọc:** số cọc gốc trên PO (`c_donhang.datcoc`).
- **Đã phân bổ:** tổng `c_packinginvoice_phanbo.sotienphanbo` của PO từ những Invoice có `c_packinginvoice.md_trangthai_id = HIEULUC`. Invoice đang `SOANTHAO` chưa trừ tiền cọc thực tế.
- **Cọc còn lại:** `Đã cọc - Đã phân bổ`. Giữ nguyên dấu nếu dữ liệu bất thường âm, không tự che khoản phân bổ vượt cọc.
- Lưới PO chỉ đọc các giá trị này; nghiệp vụ ghi phân bổ vẫn thuộc module Invoice.

**Where implemented:**

- `inc-po.aspx` -> `grid_ds_po` — các cột số tiền read-only.
- `Controllers/DonHangController.ashx` -> `load(HttpContext)` — dữ liệu và XML lưới PO.
- `Views/phanbococpo/Controller_PhanBoCocPO.ashx` -> `ProcessRequest` / `SaveDraft` — logic số dư Invoice tương ứng.

---

## Invoice — ghi nhận tổng phân bổ PO tại thời điểm hiệu lực

**Status: Confirmed (2026-10-31)**

- Bản nháp (`SOANTHAO`): `Lưu (PB)` lưu bảng `c_packinginvoice_phanbo`, không thay đổi tiền cọc của Invoice.
- Khi **HIEULUC** và có phân bổ PO mới: gán `c_packinginvoice.tiendatcoc` **bằng tổng** `sotienphanbo` của Invoice, không cộng tiền cọc trước đó. Cập nhật trạng thái + tiền cọc trong một transaction; gọi lại hiệu lực không cộng lặp.
- Nếu **không** có phân bổ mới: giữ nguyên `tiendatcoc`, chỉ cập nhật trạng thái như luồng cũ (kể cả database chưa triển khai bảng phân bổ mới).
- Trước hiệu lực: khóa Invoice rồi PO theo ID tăng dần; xác minh mỗi PO có trong Invoice và tổng phân bổ không vượt cọc còn lại sau khi trừ các Invoice khác đã hiệu lực; lỗi thì rollback toàn bộ.
- Trigger test `update_thanhtoan` không ghi trực tiếp `tiendatcoc`, nhưng tính `tienconlai` theo cả `c_dongphanboinv` và `tiendatcoc`. Nếu Invoice đã có tiền phân bổ trong bảng cũ, không cho hiệu lực kèm phân bổ mới vì có nguy cơ tính trùng; không tự sửa trigger.
- Không cập nhật `tiendatcocPO` hay các Invoice lịch sử.

**Where implemented:** `Controllers/PackingInvoiceController.ashx` → `activePacking()`, `ActivatePackingWithPoDeposit()`; `Views/phanbococpo/Controller_PhanBoCocPO.ashx` → `SaveDraft()`; DB test trigger `dbo.update_thanhtoan`.

---

## Cross-module synchronization rule template

When a future task reveals two-way or automatic synchronization, document both directions explicitly rather than writing only "A syncs with B".

Example structure:

```text
## <Domain A> / <Domain B>

### A -> B
Status: Confirmed
Rule: ...
Where implemented: ...

### B -> A
Status: Confirmed | Inferred
Rule: ...
Where implemented: ...

### Invariants / loop prevention
- ...
```

This is especially important for accounting, payment, order, inventory and status workflows where changing one record may cause another layer or DB trigger to write back.

---

## Pending knowledge to establish

These are not business rules. They are reminders of areas that should be documented when encountered naturally in future tasks:

- order lifecycle/status transitions;
- purchase/order pricing and packing calculations;
- inventory synchronization;
- payment/accounting flows;
- import validation rules;
- permissions/approval rules;
- report calculations that differ from transactional calculations.

Do not reverse-engineer all of these merely to fill documentation. Add them when actual work provides reliable evidence and context.

---

## Android quotation — item and outer-pack quantity conversion

**Status: Confirmed (2026-11-18, project owner instruction)**

- The mobile quotation/cart collects independent `Quantity Items` (loose items) and `Quantity Pallet/thùng/kiện` (outer packs). Both can be zero individually, but the calculated total must be positive.
- For each selected SKU, `Total Qty = Quantity Items + Quantity Pallet/thùng/kiện × SL Outer`. The unit price and line amount use the converted **Total Qty**. The quantity sent to the server is the converted total, not the number of outer packs. The API's `cbm` represents **CBM Outer** (volume of one outer pack, sourced from `md_donggoi.v2`); it is NOT CBM per loose item. **Total CBM = (Quantity Items / SL Outer + Quantity Pallet/thùng/kiện) × CBM Outer**. Use this formula for line items and cart/quotation totals independently of the monetary calculation.
- `SL Outer` is sourced from the selected product's default `md_donggoi.sl_outer` via `ExcuteSignalRStatic.getDongGoi` and exposed as a dedicated field in the mobile product API. Do not infer it by parsing human-readable `Packing` text or from `Q'ty cont` (container capacity).
- Validation must reject selecting outer packs without a valid positive `SL Outer`, reject an all-zero order line, and preserve existing quantity/price semantics for lines without outer packs. For CBM, any nonzero line with missing/invalid `SL Outer` has an unavailable CBM (show `SL Outer required`, never silently report `qty × CBM Outer` or a zero subtotal). In case old locally cached products omit `SL Outer`, require refreshing/reselecting product data rather than using an invented multiplier.
- Historical server quotations are not retroactively changed. Local saved cart/draft rows retain both user-entered quantities and the conversion factor used for their calculation.

**Where implemented:**

- `Controllers/API_Data.ashx` → `ThongTinSP` response and `dequyTTSP()` (source of `slOuter`).
- `ancotrading-mobile/modules2/Model/quantity.js` → common conversion and validation rules.
- `ancotrading-mobile/modules2/Model/sql.js`, `tableSQL/ThongTinSP.js`, `tableSQL/GioHang.js`, `tableSQL/BaoGiaSP.js` → device cache, draft data and aggregate totals.
- `ancotrading-mobile/modules2/screens/quotation/footer.js` → server quotation quantity payload.

**Related:** `md_donggoi.sl_outer`, `md_donggoisanpham`, `GioHang`, `BaoGiaSP`, SignalR `CreateQO`.

- CBM calculation: `ancotrading-mobile/modules2/Model/quantity.js` (`getLineCbm`) for preview/line/PDF, and `tableSQL/GioHang.js` / `tableSQL/BaoGiaSP.js` for SQL aggregate totals. Keep six decimal places for small loose-item volumes. `Controllers/API_Data.ashx` serializes numeric `cbm` using invariant culture for reliable mobile parsing.


---

## Mobile quotation → Q/O QR: preserve Quantity Pallet/thung/kien

**Status:** Implemented in source; SQL migration must be applied before backend deployment.

- The Android app sends `soluong` as **total loose-equivalent items** (Items + full outer packs × SL Outer) and `qtyPallet` as **number of full outer packs** in the SignalR `CreateQO` payload.
- Q/O QR persists `soluong` and `soluong_pallet` separately in `dbo.c_chitietbaogiaqr` (NUMERIC(18,0), default 0), retaining all established price, quantity and CBM calculations. **Do not overwrite `soluong` with outer-pack count.**
- Validation rejects negative / fractional pallet counts and counts exceeding `soluong / sl_outer`. Older mobile payloads or manual Q/O lines without this field default to zero.
- The Q/O QR detail grid (`inc-quotationqr.aspx` / `Controllers/QuotationQRDetailController.ashx`) shows the saved pallet value and lets sales edit it, with server-side validation against current total quantity.
- Excel generated by `BaoGiaReport` for **Q/O QR only** includes a numeric `Quantity Pallet/thung/kien` column, including exports created as part of QR quotation email. Ordinary quotations retain their existing Excel layout.
- Historic Q/O QR records cannot be reconstructed: their pallet count is set to zero rather than invented.
- **Deploy order:** apply `docs/database/migrations/20261118_qo_qr_soluong_pallet.sql` on the intended test SQL Server DB; deploy backend with updated LINQ mapping, SignalR handler, grid and Excel; only then send a fresh Q/O from updated Android source and verify grid/Excel values. Database changes have NOT been run from ChatGPT.


---

## Chứng từ xuất khẩu / Hóa đơn — diễn giải tiếng Việt và quy đổi tổng số lượng cái

**Status: Confirmed (nghiệm thu test 2026-12-07; chưa triển khai production Azure)**

### Danh mục / Tờ khai hải quan

- Diễn giải tiếng Việt được ghép từ **chức năng + chủng loại + kiểu dáng**.
- Nếu sản phẩm có phụ kiện, nối trực tiếp `<phụ kiện>` bằng một dấu cách; **không chèn dấu `+`** trước phụ kiện.
- Nếu đơn vị bộ/cái không phải `Cái`, thêm nhãn bộ; sau đó thêm kích thước và hậu tố `hàng mới 100%` (không ghi cụm `không nhãn hiệu`; khách hàng xác nhận 2026-12-08).
- Không lấy chuỗi mô tả cũ làm nguồn duy nhất khi các trường cấu tạo sản phẩm đã có dữ liệu riêng.

### Tổng số lượng cái

- **Vị trí mẫu in xác nhận ngày 15/12/2026:** Trên **Danh mục khai hải quan (Mẫu 2)**, cột `Tổng số lượng cái` là cột **cuối cùng (I)**, ngay sau `Thành tiền` (H). Không thêm cột mới và không thay đổi công thức quy đổi hay mẫu `In Tờ Khai Hải Quan`. Thứ tự các cột E-I: `Số lượng`, `Đơn vị tính`, `Đơn giá`, `Thành tiền`, `Tổng số lượng cái`. Where implemented: `PrintControllers/InDanhMucKhaiHQ02/Default.aspx.cs` → dòng tiêu đề bảng và dòng xuất chi tiết Excel.

- Mã bộ của sản phẩm lấy từ 2 ký tự vị trí 10–11 của mã sản phẩm.
- Số cái trong một bộ được lấy từ **số dòng `md_bo_chitiet` của `md_bo.ma_bo`**, không hard-code theo tên S/L/B/X.
- Nếu đơn vị là `Cái`, hoặc không tìm được cấu hình bộ hợp lệ, hệ số là 1.
- Cột **Tổng số lượng cái** của Danh mục khai hải quan Mẫu 2 = số lượng chứng từ × số cái trong bộ.
- Cột **SL cái cho từng mã hàng** trong Tờ khai hải quan cũng = số lượng xuất của mã hàng × số cái trong bộ, không chỉ hiện số cái/bộ. Ví dụ `B3`, `50` bộ → `150` cái (khách hàng xác nhận 2026-12-08).

### Tên hóa đơn mới — hóa đơn cũ giữ nguyên (xác nhận 08/12/2026)

**Status: Confirmed.** Chỉ khi **tạo hóa đơn mới**, `Controllers/TaoPackingListController.ashx -> ProcessRequest()` ghi `c_hoadon_ct.ten_sanpham` theo công thức **chức năng + chủng loại + phụ kiện** bằng `AncoPrintProductHelper.BuildInvoiceDescription(string,string,string)`. Chỉ nối các thành phần bằng dấu cách, không tự thêm ký tự `+`; giữ nguyên dấu `+` vốn thuộc nội dung từng trường.

**Hóa đơn cũ không thay đổi, kể cả khi mở lưới hay in lại.** `c_hoadon_ct.ten_sanpham` là giá trị snapshot đã lưu. `Controllers/HoaDonChiTietController.ashx -> load()` lấy nguyên `hd.ten_sanpham` vào cột `Tên SP` của `inc-hoadon.aspx -> grid_ds_chitiethoadon` (không ghép động từ danh mục sản phẩm). Bốn mẫu in `print_TTHD`, `print_TTHDVND`, `print_HDNFOBUSD`, `print_HDNFOBVND` cũng dùng trực tiếp `ct.ten_sanpham` đã lưu, không tái dựng tên khi in. Vì vậy, hóa đơn lập trước thời điểm áp dụng tiếp tục mang tên cũ ở cả lưới và mẫu in.

**Không UPDATE hàng loạt dữ liệu lịch sử và không tự tạo/hiệu lực hóa đơn để test khi chưa được phép.** Với hóa đơn tạo sau khi runtime được cập nhật, tên mới được tính khi lưu; lưới và in hiển thị giá trị snapshot. **QA 08/12/2026:** code đã đồng bộ local IIS, helper C# thực đã biên dịch/kiểm chứng trên 15 mã hàng trong DB test; precompile ứng dụng WebForms PASS; hóa đơn cũ giữ nguyên trên lưới và trong file XLS xuất thật (xem `docs/AGENT_UI_NAVIGATION.md`, các run 48070885623, 48071815163, 48072140793). **UAT mới 2026-12-08 đã POST tạo một chứng từ test thật ở trạng thái SOANTHAO**, đối chiếu SQL, lưới kế toán và XLS xuất thật đều PASS; sau đó rollback nghiệp vụ bằng transaction DELETE có guard đúng 4 nhóm bản ghi UAT, không động hóa đơn cũ (run #48079852601, #48080682660, #48081475893). Xem chi tiết `docs/AGENT_UI_NAVIGATION.md`. Phạm vi nghiệm thu chỉ một dòng sản phẩm có phụ kiện, chưa triển khai Azure production.

### Hóa đơn

- Diễn giải hóa đơn chỉ ghép **chức năng + chủng loại** và phụ kiện khi có, nối bằng **dấu cách, không chèn dấu `+`**; không thêm kiểu dáng, bộ/cái, kích thước, đề tài hay hậu tố hải quan. Áp dụng cho cả `In thông tin hóa đơn`, `In thông tin hóa đơn VNĐ`, `Hóa đơn nhập FOB USD` và `Hóa đơn nhập FOB VNĐ`.


**Chú ý phạm vi điều chỉnh 2026-12-08:** các mẫu in hóa đơn **không xóa hoặc tái dựng tên của hóa đơn cũ**. Việc bỏ dấu `+` tự chèn chỉ thực hiện khi **tạo tên hóa đơn mới**. Mẫu hải quan tiếp tục dùng quy tắc mô tả hải quan độc lập, và dấu `+` thuộc nội dung dữ liệu luôn được giữ lại.
**Làm rõ 2026-12-08 (Confirmed):** Chỉ bỏ dấu `+` do chương trình tự chèn khi ghép tên/phụ kiện tại `BuildCustomsDescription()` và `BuildInvoiceDescription()`. Hai mẫu INV `PrintControllers/InPO/Invoice.aspx.cs` và `PrintControllers/InInvoice/Default.aspx.cs` chỉ đọc `mota_tienganh` đã lưu, không tự thêm dấu `+` lúc xuất; vì vậy giữ nguyên mọi dấu `+` trong trường dữ liệu, kể cả `Table + Leg`, `A+B`, `C++`, `(+)`. Không dùng Regex xóa dấu `+` dựa vào hình dạng chuỗi, không sửa DB. Cần nghiệm thu xuất Excel trên IIS test sau thay đổi.

**Where implemented:**

- `App_Code/AncoPrintProductHelper.cs` -> `LoadPieceCountMap()`, `GetPiecesPerProduct()`, `BuildCustomsDescription()`, `BuildInvoiceDescription()`.
- `PrintControllers/InDanhMucKhaiHQ02/Default.aspx.cs` -> mô tả hải quan + cột Tổng số lượng cái.
- `PrintControllers/InToKhaiHQ/Default.aspx.cs` -> mô tả tờ khai và hệ số bộ/cái.
- `PrintControllers/More/print_TTHD.aspx.cs`, `print_TTHDVND.aspx.cs`, `print_HDNFOBUSD.aspx.cs` và `print_HDNFOBVND.aspx.cs` -> in tên hóa đơn **đã lưu** từ `ct.ten_sanpham`, không tự ghép lại lúc xuất.

**Correction 2026-12-08:** Đã điều chỉnh source cho các phản hồi trên; cần nghiệm thu mới với UI + Excel trên database test và kiểm tra bản Azure deploy trước khi đánh dấu đã xử lý hoàn tất.

**Bằng chứng QA đọc-only ngày 2026-12-08:** GitHub Actions run `47979252319` kiểm tra mã nguồn của 2 mẫu HQ và 4 mẫu hóa đơn (PASS) và truy vấn đúng DB test `ancotrading.01.12.26` (PASS). Bộ `B3` có ba cấu hình cha `S4`, `S5`, `S6`, mỗi cấu hình có 3 dòng `md_bo_chitiet`. Không cộng cả ba cấu hình thành 9; `LoadPieceCountMap()` lấy hệ số 3 cho `B3`, nên 50 bộ B3 quy đổi 150 cái.

**Nghiệp vụ hiệu lực DSDH (source-only, chưa nghiệm thu UI):** `Controllers/DanhSachDatHangController.ashx` -> `activePI()` xử lý hiệu lực một `c_danhsachdathang`, kiểm tra `md_trangthai_id` và `trangthai` theo NCC, đồng thời tạo `c_kehoachxuathang`, cập nhật trạng thái và trạng thái cấp PO. Không tự đổi SQL `md_trangthai_id='HIEULUC'` để thay thế luồng này. DSDH/3047/26 trên DB test tại thời điểm kiểm tra còn `SOANTHAO`, `trangthai=NULL`, có một dòng hàng và dòng đó có phụ kiện. Windows Bridge chưa trả phản hồi trong lượt kiểm tra nên chưa thực hiện hiệu lực hoặc xuất Excel live.

**Related DB:**

- `md_bo`, `md_bo_chitiet`
- `md_chucnang`, `md_chungloai`, `md_kieudang`, `md_phukien`, `md_bocai`
- `dbo.taoKichThuocSP`

**Acceptance evidence:** UI/file export/source/DB coverage on localhost test included Cái, S/L/B, X1–X6 and products with/without phụ kiện; detailed navigation/evidence is recorded in `docs/AGENT_UI_NAVIGATION.md`.


## P/O — chênh lệch giữa Amount lưới và tổng tiền bản in khi phân bổ phí (2026-12-08)

**Status: Inferred; chưa thay đổi nghiệp vụ.** Khách hàng muốn: phí có daphanbo=true không xuất hiện ở dòng phí riêng; phí daphanbo=false/NULL giữ như cũ; Amount trên lưới P/O khớp tổng tiền PDF/XLS. Chưa có quyết định liệu c_donhang.amount đã lưu có phải được sửa theo, vì thay đổi có thể tác động báo cáo/thanh toán.

**Bằng chứng source:** PrintControllers/InDonHang/Default.aspx.cs xuất PDF/XLS bằng giahopdong từng dòng, rồi cộng/trừ mọi c_phidonhang theo phitang, chưa xét daphanbo. Controllers/PhiDonHangController.ashx -> phanBoPhi đã cộng phí vào c_dongdonhang.phi/phitru và ghi snapshot phi_pb/phitru_pb, đánh dấu daphanbo=true. Controllers/DonHangController.ashx -> load xuất dh.amount lên grid_ds_po trong inc-po.aspx, không lấy tổng vừa tính theo bản in.

**Bằng chứng DB test, chỉ đọc (08/12/2026, ancotrading.01.12.26):**
- Mẫu có phí đã phân bổ: tổng soluong*giahopdong = 197800; phí đã phân bổ = 1000; c_donhang.amount = 198800. Loại dòng phí riêng làm tổng bản in dự kiến 197800 nhưng Amount lưu vẫn 198800.
- Mẫu chưa phân bổ: tổng soluong*giahopdong = 4610.52; phí chưa phân bổ = 410; c_donhang.amount = 4910.52, trong khi phép cộng Excel hiện tại có thể ra 5020.52 (chênh 110). Discount PO và discount dòng đều bằng 0; không tự quy lỗi này cho discount.
- **Đính chính sau khi kiểm tra lại DB test:** SQL trigger dbo.updateAmount hiện đang ENABLED; nó chỉ cập nhật totalamount, KHÔNG tính hoặc ghi c_donhang.amount. dbo.updateCBMCBFPO (ENABLED) chỉ cập nhật dữ liệu dòng hàng, gồm giahopdong. Không tự UPDATE dữ liệu đã lưu hoặc trigger trước khi thống nhất nguồn tổng tiền.
- Chỉ thay XML grid mà giữ sort/filter theo dh.amount có nguy cơ sắp xếp/lọc không khớp số hiển thị.

**Phạm vi cần phân xử:** Đổi riêng phần trình bày P/O/Excel/lưới giữ DB amount gốc, hay điều chỉnh luôn giá trị persisted và những consumer downstream? Trước khi quyết định không triển khai một bản sửa nửa vời, tránh che mất sai lệch số liệu.

**UI:** Lượt kiểm tra mới 08/12/2026 trên http://localhost/ancotrading/ trả TARGET_TAB_NOT_FOUND, chưa nghiệm thu live. Ảnh Zalo và DB test có thể không ở cùng thời điểm/trạng thái.

**Where implemented:** PrintControllers/InDonHang/Default.aspx.cs; Controllers/DonHangController.ashx -> load; Controllers/PhiDonHangController.ashx -> phanBoPhi; inc-po.aspx; DB c_phidonhang.daphanbo, c_dongdonhang.giahopdong, c_donhang.amount.

### Đã xác định chính xác nơi ghi Amount (2026-12-08)

**Status: Confirmed (source master + read-only SQL test); UI unavailable (TARGET_TAB_NOT_FOUND).**

- **Nguồn thực tế:** App_Code/Public.cs -> Public.triggerDonHang(..., bool update = false), lines 536–609. Với phanbodiscount=true, tính SUM(soluong*giahopdong); với discount PO > 0, lấy tổng dòng trừ chiết khấu header; nếu không, nhóm dòng theo code_cl + discount và trừ chiết khấu nhóm sau khi làm tròn. **Sau đó luôn cộng mọi phi tang và trừ mọi phi giam từ c_phidonhang, KHÔNG lọc daphanbo/hoatdong.** Khi update=true mới gán dh.amount=totalSalary, dh.totalcbm, dh.totalcbf và db.SubmitChanges().
- **Gọi tính lại và ghi Amount:** Controllers/DongDonHangController.ashx khi edit (~350), add (~601), del (~625), action capnhatAmount (~61; chỉ PO amount <= 0, chưa kết thúc). Controllers/DonHangController.ashx khi edit header PO (~2739). Action getPoInformation (~1766) gọi update=false, chỉ preview.
- **Nguồn tiền dòng:** App_Code/UserUtils.cs -> getGiaHopDongPO trả trực tiếp c_dongdonhang.giahopdong. SQL trigger dbo.updateCBMCBFPO (ENABLED) cập nhật c_dongdonhang.giahopdong theo giá FOB/phí/chiết khấu; không ghi header c_donhang.amount.
- **Phân biệt trường:** App_Code/Trigger/trg_c_donhang.cs -> load và SQL dbo.updateAmount (ENABLED) chỉ gán totalamount = amount - amount*discount/100, không tính lại amount.
- **Nguyên nhân có thể lệch ngay sau sửa phí:** Controllers/PhiDonHangController.ashx add/edit/del và phanBoPhi đều lưu các thay đổi phí nhưng không gọi Public.triggerDonHang để làm mới amount. Header có thể giữ giá trị của lần tính cũ. Code bản in PrintControllers/InDonHang/Default.aspx.cs tự tính lại trên giá hợp đồng và phí, không tái sử dụng amount lưu ở header.
- **Luồng nhập khác:** SQL insertdonhang khởi tạo amount = 0 trong một luồng import; QuotationToPO cũng ghi cột amount khi tạo từ báo giá. Hai luồng này khác hàm cập nhật P/O thông thường.
- **Bằng chứng:** SQL test ancotrading.01.12.26, read-only, có updateCBMCBFPO trên c_dongdonhang và updateAmount trên c_donhang ở trạng thái enabled. Đối chiếu PO test có phí đã phân bổ: contract lines 197800 + fee 1000 = amount 198800. PO test chưa phân bổ: contract 4610.52 + fee current 410 khác amount lưu 4910.52; phù hợp rủi ro amount chưa cập nhật khi thay phí, chưa có log lịch sử để khẳng định chính xác thời điểm thay phí.

**Where implemented:** App_Code/Public.cs -> triggerDonHang; Controllers/DongDonHangController.ashx -> add/edit/del/capnhatAmount; Controllers/DonHangController.ashx -> edit/getPoInformation/load; Controllers/PhiDonHangController.ashx -> phanBoPhi/add/edit/del; App_Code/UserUtils.cs -> getGiaHopDongPO; App_Code/Trigger/trg_c_donhang.cs; SQL triggers dbo.updateAmount, dbo.updateCBMCBFPO.

### P/O — triển khai loại phí đã phân bổ khỏi Amount và bản in (2026-12-08)

**Status: Confirmed requirement; source updated, runtime verification pending.** Trong `Public.triggerDonHang`, chỉ cộng/trừ `c_phidonhang` có `daphanbo=false/NULL`; phí đã phân bổ đã nằm trong `c_dongdonhang.giahopdong` nên không được tính lần hai. `PrintControllers/InDonHang/Default.aspx.cs` lọc cùng điều kiện, ẩn dòng phí (+)/(-) nếu không có khoản phí chưa phân bổ trong nhóm. Khi thêm, sửa, xóa phí hoặc phân bổ phí, `PhiDonHangController` gọi `Public.triggerDonHang(update=true)`; sau phân bổ phải refresh giá trị dòng do SQL trigger cập nhật. Chặn sửa hoặc xóa trực tiếp phí đã phân bổ để tránh mất tính nhất quán giữa snapshot dòng hàng và bảng phí.

**Limits:** Lưới `DonHangController.load` vẫn đọc `c_donhang.amount`. Những P/O đã lưu từ trước chưa được tự động backfill; cần đối chiếu/thực hiện tính lại trên DB test trước khi nghiệm thu số tiền và quyết định phạm vi dữ liệu lịch sử. Chưa xác minh bằng UI, SQL test hoặc PDF/Excel runtime trong lượt commit này. Không đồng bộ Azure production.

**Where implemented:** `App_Code/Public.cs -> triggerDonHang`; `PrintControllers/InDonHang/Default.aspx.cs -> Page_Load/CreateWorkBookPO`; `Controllers/PhiDonHangController.ashx -> phanBoPhi/add/edit/del`; `Controllers/DonHangController.ashx -> load`.

### QA source/SQL test — allocated P/O fees (2026-12-08)

**Status: Verified read-only; runtime UI blocked.** GitHub Actions [QA #48001568373](https://github.com/ngocnhanvo/ancotrading/actions/runs/48001568373) verified three changed C# files parse successfully (Tree-sitter C# parser); source invariants for filtering `daphanbo`, refresh on allocation, and Twilio environment configuration passed. This is a **syntax/static contract check**, not a Web Forms compilation or runtime test. Scanner found zero direct literal `Public.accountSid`, `Public.authToken`, `Public.fromTwillo` references among text-source `.cs`, `.ashx`, `.aspx` files outside vendor directories; indirect use remains unverified.

**Live SQL read-only:** connected to **`ancotrading.01.12.26`** and looked up test P/Os `242/POTTERYPOT-26`, `002/REDFIELD-26` (third candidate `DSDH/3047/26` did not match the P/O table). Both existing P/O rows have stored `c_donhang.amount` different from the formula using current line contract prices and only **unallocated** fees; one P/O has allocated fees. Both SQL triggers `dbo.updateAmount` and `dbo.updateDongDonHangWhenDonHangChanged` were enabled at read time; the generated schema map has older trigger metadata and must not override this live check. **No test DB writes were done.** Do not claim the grid is corrected for existing orders until a controlled reconciliation after deployment; updating stored totals might invoke business triggers and impact downstream balances.

**Live UI:** Windows AI Bridge relay connected, Chrome client running, but `targets: []`; `browser.active` with `site=http://localhost/ancotrading/` returned `TARGET_TAB_NOT_FOUND` in this run. No module/tab/PO was opened, no PDF/Excel obtained, and no UI acceptance test was performed. A user-pinned AncoTrading tab is needed for the normal non-foreground Bridge inspection path. Source changes remain GitHub `master` only; no deployment to local IIS or Azure is proven.

**Next checks:** (1) verify latest GitHub source is present and compiled in *test* IIS; (2) compare grid, PDF and Excel for allocated/unallocated/mixed fee cases; (3) capture evidence of SQL trigger side effects and reconcile historical `amount` in TEST before considering production data migration; (4) verify server-side Twilio credentials are configured without exposing values. Keep production Azure untouched until separately approved and verified.

### QA kiểm tra Amount P/O cũ và sửa TEST có kiểm soát (2026-12-08)

**Status: Verified — TEST database only.** Kiểm thử mới nhất [read-only #48002924820](https://github.com/ngocnhanvo/ancotrading/actions/runs/48002924820) xác nhận `ancotrading.01.12.26`:

- `242/POTTERYPOT-26` đang `SOANTHAO`, có 1 phí đã phân bổ, không có phí chưa phân bổ. Amount cũ 198800.00, Amount theo dòng hàng 197800.00, lệch +1000.00. Đã thử cập nhật trong transaction rồi rollback tại [QA #48002579207](https://github.com/ngocnhanvo/ancotrading/actions/runs/48002579207): `amount` và `totalamount` trong transaction đúng 197800.00, chữ ký dữ liệu dòng hàng không thay đổi, rollback được xác minh. Sau đó cập nhật **duy nhất đơn này trên DB test** qua guard `SOANTHAO`, amount cũ, discount, phí chưa phân bổ và tổng giá dòng hàng ở [apply #48002687846](https://github.com/ngocnhanvo/ancotrading/actions/runs/48002687846). Kết quả ghi và đọc lại sau commit PASS. Đọc độc lập ở lượt QA #48002924820 xác nhận `amount = expected = 197800.00`, chênh lệch 0.
- `002/REDFIELD-26` đang `HIEULUC`, Amount lưu 4910.52 nhưng công thức hiện tại cho ra 5020.52 (lệch -110.00), không có phí đã phân bổ, phí cộng chưa phân bổ 410.00. **Không cập nhật** vì có ít nhất 5 bảng liên quan trên DB test, trong đó có `c_chitietthuchi`, `c_danhsachdathang`, `c_donhang_spd`, `c_donhangchungtu`, `c_kehoachxuathang`; phải đánh giá tính nhất quán thu/chi và chứng từ trước khi chỉnh dữ liệu đã hiệu lực.
- Source `App_Code/Public.cs -> triggerDonHang` đã được sửa để `Sum(soluong).GetValueOrDefault(0)` khi P/O chưa có dòng hàng, tránh lỗi Nullable.Value. QA source kiểm tra cú pháp ba file PASS nhưng **không thay thế build ASP.NET WebForms trong IIS**.
- Windows AI Bridge đã thử trong lượt này: relay RUNNING, Chrome client sống, `targets: []` và `browser.active(site=http://localhost/ancotrading/)` trả `TARGET_TAB_NOT_FOUND`. **Chưa nghiệm thu UI, PDF/Excel hay triển khai local IIS**. Không khởi chạy Chrome mới hoặc giành tab foreground; cần ghim tab AncoTrading đã đăng nhập rồi kiểm lại.
- GitHub `master` là source chuẩn bị nghiệm thu; không có bằng chứng đồng bộ Azure production. **Không sửa production** và không dùng dữ liệu của DB test để khẳng định production đã đúng.

**Decision boundary:** để lưới P/O cũ luôn khớp bản in, cần kế hoạch đối soát dữ liệu persisted `c_donhang.amount` có đánh giá quan hệ thanh toán/chứng từ, hoặc giải pháp hiển thị tổng động bảo đảm sort/filter/hiệu năng. Không tự động UPDATE mọi P/O lịch sử khi chưa thẩm định. `DonHangController.load` vẫn đang đọc amount đã lưu, nên các P/O hiệu lực cũ như REDFIELD sẽ còn lệch trên lưới cho đến khi được xử lý.

### Triển khai local P/O và cấu hình Twilio trên IIS test (2026-12-08)

**Status: local source deployed; UI/export acceptance still pending.** Windows self-hosted runner trong `ngocnhanvo/windows-ai-bridge@stable-agent` đã kiểm tra local code trước khi ghi: [preflight #48003163767](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48003163767) xác nhận `D:\HeThongs\anco\hethong` là IIS application `/ancotrading`, app pool `ancotrading`; ba file `App_Code/Public.cs`, `Controllers/PhiDonHangController.ashx` và `PrintControllers/InDonHang/Default.aspx.cs` đều EXACT_BASE, không có chỉnh sửa local xung đột.

[Lượt deploy #48003429398](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48003429398) đã dùng pinned source GitHub (`413e4ae` → `9fb86c8`) để cập nhật đúng ba file, sao lưu bản cũ trước khi ghi, xác minh hash đọc lại, recycle riêng app pool `ancotrading`, và nhận HTTP 200 từ `http://localhost/ancotrading/`. Giá trị Twilio đang hard-code trong `Public.cs` local trước đó được đọc **chỉ trên máy self-host**, chuyển sang ba biến môi trường **riêng của IIS app pool** (`TWILIO_ACCOUNT_SID`, `TWILIO_AUTH_TOKEN`, `TWILIO_FROM_NUMBER`), kiểm tra presence/readback mà không xuất giá trị vào workflow logs hoặc GitHub source. AppPool config không nằm trong repository; lưu ý token cũ đã từng xuất hiện trong lịch sử Git, vẫn cần xoay token trong Twilio.

[Runtime probe #48003609003](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48003609003) tạo một ASPX kiểm tra tạm chỉ cho localhost, chạy request, rồi **xóa file tạm thành công**. Request probe và handler getoption đều HTTP 200 nhưng response không khớp dấu hiệu dự kiến (có thể đi qua đăng nhập), nên **không được tuyên bố runtime Twilio hoặc fee handler đã PASS nghiệp vụ**. Không tự đọc cookie/đăng nhập thay người dùng. Nguồn in P/O còn dùng OfficeToPDF.ExcelConverter/Excel Interop, có thể mở tiến trình Excel khi xuất thật; chỉ nghiệm thu khi có thể dọn popup/workbook an toàn.

**DB test hiện tại:** `242/POTTERYPOT-26` đã được hiệu chỉnh `amount = 197800.00` và xác minh độc lập tại QA #48002924820. `002/REDFIELD-26` còn `amount=4910.52` so với tính toán 5020.52, đã `HIEULUC` và có bản ghi liên quan ở 5 bảng (bao gồm thu/chi), **không tự sửa**. `Controllers/DonHangController.ashx -> load` vẫn lấy Amount persisted; không tuyên bố mọi P/O lịch sử hiển thị khớp bản in. Azure production chưa được đồng bộ.

**UI blocker (new check):** Windows AI Bridge `browser.bridge.status` trả client Chrome đang kết nối nhưng `targets: []`; `browser.active(site=http://localhost/ancotrading/)` trả `TARGET_TAB_NOT_FOUND`. Cần ghim đúng tab AncoTrading đã đăng nhập rồi thử lại ở background (không giành Chrome), xem lưới/Amount, bản in PDF/Excel cho phí phân bổ/chưa phân bổ/hỗn hợp, và dọn đúng popup/Excel do QA mở.

### Production source-release decision — 2026-12-12

**Status: Confirmed (explicit owner instruction):** Deploy the existing **P/O allocated-fee + Amount code** to Azure `master` before changing the SQL `dbo.updateAmount` trigger; the owner will handle the trigger on production later. This decision supersedes the prior automated preflight blocker, **not** the documented historical financial-consistency risks.

- **Released source together:** `App_Code/Public.cs -> Public.triggerDonHang()` (only that method, preserve production Twilio configuration), `Controllers/PhiDonHangController.ashx`, `PrintControllers/InDonHang/Default.aspx.cs`.
- **Azure verification:** commit `e451a164351d22f3489a3eb228550c5866cfeec7`, parent `c6c8b84ec3aba75eaf90b6af68b77aeadeb56feb`; [three-file guarded release PASS](https://github.com/ngocnhanvo/ancotrading/actions/runs/48979646940). Production SQL was only queried, never altered.
- **Production DB diagnostic at release:** `updateCBMCBFPO` enabled; `updateAmount` disabled; 83 of 8,814 PO records had `totalamount` differing >0.01 from `amount - amount*discount/100`. The read-only check does not prove what caused each discrepancy.
- **What remains separate:** SQL trigger investigation/repair by owner; no automatic backfill of old effective orders, which may have deposits/payments; no independent live IIS production UI/PDF acceptance run.
- **Operational warning:** `c_donhang.amount` can now be recalculated upon PO fee edits/allocation by application code, while `totalamount` may remain outdated until SQL trigger or another verified updater handles it. Do not claim all historical PO grid/print amounts match until data is reconciled.

### P/O fee — acceptance after local deployment (2026-12-08)

**Status: Verified for allocated-fee draft P/O; other cases pending.** After prior `TARGET_TAB_NOT_FOUND`, pinned-tab Bridge connected in the same task; `browser.active` confirmed signed-in `/ancotrading/Default-Security.aspx`. The agent clicked **NGHIỆP VỤ → P/O**, opened `grid_ds_po`, and read visible `sochungtu,amount` with current grid token. **242/POTTERYPOT-26** displayed **197,800.00**, matching SQL test and the corrected persisted `amount`. Filtering **002/REDFIELD-26** showed **4,910.52**, confirming that already-effective historic P/O is still inconsistent with current recalculated **5,020.52**; no changes were made to that P/O.

An actual export was initiated using **Trích Xuất Dữ Liệu → Chiết xuất đơn hàng (default) → In** on selected P/O 242. The test produced a new Excel file and a server-side workbook in `ReportPdf`. [Read-only NPOI QA #48004885980](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48004885980) inspected both files directly, verified their P/O identifier, total cached numeric value **197,800**, and **zero visible (+)/(-) fee rows** (fee row structures exist but are hidden). Workbook inspection produced an `ExtendedTypeSystemException` after those confirmed checks, during object teardown; the QA job itself succeeded, and the evidence supports amount/visibility only, not all Excel content.

**Cleanup verified:** print modal closed via **Thoát**, selected grid checkbox unchecked, temporary filter removed; fresh `browser.controls` returned 20 master rows and **0 selected**. [Cleanup #48005289006](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48005289006) removed exactly the two verified export files (one download and one server temp), after matching creation range, sizes, P/O identifier and hashes; no other workbook was touched. Bridge `pdfChildWindows=0`, `desktop.excel.inspect=EXCEL_NOT_RUNNING` after test. The pinned main browser tab was left open and not focused/closed by the agent.

**Remaining:** verify PDF with an actual rendered file, cases with unallocated or mixed fees, and an authenticated Twilio runtime/service smoke test. Old `002/REDFIELD-26` is `HIEULUC` with related payment/chitietthuchi and other documents; it must not be silently updated just to change grid display. Production Azure has not been changed. The old Twilio auth token present in past Git history should be rotated by an authorized Twilio account operator.

### P/O — remaining UAT blockers and finance dependency checkpoint (2026-12-08)

**Verified in new read-only SQL test QA [#48005696314](https://github.com/ngocnhanvo/ancotrading/actions/runs/48005696314):** effective `002/REDFIELD-26` still has persisted `amount=4910.52`, recalculated value `5020.52`, and a linked `c_chitietthuchi` record with `sotien=1473.16` and `isdatcoc=1` (deposit), plus an effective `c_danhsachdathang` with total `86763600.00` (VND). Consequently the amount correction needs an explicit reconciliation/acceptance strategy for effective and financially linked P/Os. Do **not** run blanket UPDATE against them. For draft `242/POTTERYPOT-26`, corrected amount `197800.00` is persisted, read back in SQL, visible on `grid_ds_po`, and confirmed in the exported .xls.

**PDF UAT limitation:** `inc-po.aspx -> funcPrint` has a `printPo` radio for **In đơn hàng** (`type=pdf`), but the pinned-tab Bridge originally exposed only the radio **In Invoice** from the print dialog. Scoped print-label fallback was committed to `ngocnhanvo/windows-ai-bridge@stable-agent` commit `2445c27`, and [QA #48006132424](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48006132424) passed syntax + protocol/DOM regression. Windows [installer #48006132377](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48006132377) synced the unpacked Chrome extension (`loadedTargets=1`, version 0.10.19), but the same pinned-tab `browser.controls` still did not expose **In đơn hàng** during current live UAT. An explicit Bridge extension reload command returned `EXTENSION_RELOAD_CONTROL_NOT_FOUND`. Avoid switching Chrome foreground, opening extensions page, or repeatedly reloading blindly. **No actual PDF file was generated or inspected in this UAT**; passing the Excel export and static shared-workbook logic does not establish PDF success.

**UI/desktop cleanup after this QA:** print modal was closed, checked P/O row was deselected, filter `dh.sochungtu` cleared; fresh controls confirmed 20 P/Os/0 selected. The actual test-owned .xls download and server temp workbook were individually identified and deleted at [#48005289006](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48005289006). Bridge status returned `pdfChildWindows=0`; `desktop.excel.inspect` returned `EXCEL_NOT_RUNNING`.

**Next actionable checks:** resolve the scoped print-radio visibility and extension loaded-code question without taking control of the user's desktop, then exercise PDF and check final file/cleanup. Determine whether effective historic P/Os should have their persisted `c_donhang.amount` reconciled with related payments/DSDH or whether a separately specified grid display metric is desired. Twilio credentials now live only in IIS app-pool config on test; old leaked credentials in Git history must be rotated through the authorized Twilio account before production use. No Azure production sync has been performed.

### Nghiệm thu bỏ dấu cộng nối tên hàng trên mẫu in — 2026-12-08

**Status: Confirmed requirement; source, local IIS and representative live exports verified.** Người dùng xác nhận từ ảnh khách hàng: với hai nhóm **INV** và **hóa đơn**, không in ký tự dấu `+` như dấu nối giữa thành phần tên sản phẩm và phụ kiện. Áp dụng đồng bộ cho tờ khai hải quan vì cùng tên ghép trong ảnh. **Không xóa** nội dung dấu cộng thật như `A+B`/`C++`, không đụng các dòng **phí (+)/(−)** hay dữ liệu mô tả đã lưu trong DB.

**Where implemented:**
- `App_Code/AncoPrintProductHelper.cs` → `BuildCustomsDescription()`, `BuildInvoiceDescription()`: ghép phụ kiện bằng khoảng trắng, không tiền tố `+`. `RemovePrintedNameJoinPlus()` chỉ bỏ dấu `+` đứng riêng giữa hai cụm tên khi in từ mô tả đã lưu.
- `PrintControllers/InToKhaiHQ/Default.aspx.cs` và `InDanhMucKhaiHQ02/Default.aspx.cs` dùng `BuildCustomsDescription()`; `PrintControllers/More/print_TTHD.aspx.cs`, `print_TTHDVND.aspx.cs`, `print_HDNFOBUSD.aspx.cs`, `print_HDNFOBVND.aspx.cs` dùng `BuildInvoiceDescription()`.
- `PrintControllers/InPO/Invoice.aspx.cs` và `PrintControllers/InInvoice/Default.aspx.cs` in `mota_tienganh` đã lưu; gọi `RemovePrintedNameJoinPlus()` khi ghi ô Excel, **không UPDATE dữ liệu nguồn**.

**Source and deployment:** `ancotrading/master` commits `62c1adbe` và `7388cff8`; compile+execute actual C# helper test và 8 consumer source-contract check tại [QA #48016215935](https://github.com/ngocnhanvo/ancotrading/actions/runs/48016215935) **PASS**. Chỉ triển khai **IIS local test** `D:\HeThongs\anco\hethong` bằng Windows self-hosted runner tại [#48016464738](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48016464738): ba file helper/INV được backup, so base, ghi và đọc lại; app pool `ancotrading` recycle; HTTP 200. Backup `D:\HeThongs\anco-local-backups\inv-print-no-plus-48016464738`. **Không triển khai Azure production.**

**Live verification (fresh signed-in pinned tab; actual Excel files):**
- `NGHIỆP VỤ → CHỨNG TỪ XK`, lọc P/O `001/ABYAT SAUDI-26`, mở `Trích Xuất Dữ Liệu → In Tờ Khai Hải Quan`. Workbook `ToKhaiHaiQuan*.xls` kiểm NPOI: đúng P/O, có `Bộ bàn`, phụ kiện `Chân gỗ tràm`, **không có ` + `**; [#48018412681](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48018412681) **PASS**.
- Cùng chứng từ `Trích Xuất Dữ Liệu → In Invoice`: workbook `Invoice*.xls`, đúng P/O, một dòng tên hàng, **0 dòng mô tả chứa dấu cộng đứng riêng**; [#48018770575](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48018770575) **PASS**.
- `KẾ TOÁN → HÓA ĐƠN`, lọc P/O trên grid, chọn `002/12-26`, INV `AB 00315-26` liên kết P/O `001/ABYAT SAUDI-26`. `Trích Xuất Dữ Liệu → In thông tin hóa đơn` mặc định: workbook .xls có tên hàng, phụ kiện, **0 ô tên hàng chứa dấu cộng đứng riêng**; [#48020553749](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48020553749) **PASS**.
- Hai workbook HQ/INV được xác nhận và xóa chỉ đúng file QA ở [#48019254228](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48019254228); workbook kế toán được xác nhận và xóa ở [#48021109159](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/48021109159). Sau kiểm tra, các modal in đóng, lọc tạm xóa, grid kế toán 20 dòng/0 chọn. Giữ nguyên tab của người dùng, không chiếm foreground.

**Giới hạn rõ ràng:** Đã xuất live đại diện cho ba nhánh chính (HQ, INV, thông tin hóa đơn); ba biến thể hóa đơn còn lại và Danh mục HQ Mẫu 2 dùng cùng helper nhưng không được in riêng trong lượt này. Không xác nhận thay đổi ở Azure production.
