# AncoTrading Azure production release checkpoint — 2026-12-12

**Scope:** bring completed AncoTrading changes from `ngocnhanvo/ancotrading@master` into Azure DevOps AncoTrading `master`, excluding the one-off test-only effective-state override of DSDH/3048/26. No production data or database schema changes were authorized or made in this task.

## Verified production source sync

- Original Azure master `43c33f8a20426b8664702076fc3bc6aaa39bebd8`.
- Verified Azure master **after** guarded sync: `c424a94b91111c2ac8c4a84f3b3150799aa9dbf5`.
- [Successful release workflow](https://github.com/ngocnhanvo/ancotrading/actions/runs/48976465228): production schema preflight PASS, exact Azure base guard PASS, five-file scope validation PASS, push PASS, remote SHA readback PASS.
- Paths released:
  1. `App_Code/AncoPrintProductHelper.cs` (new shared customs/invoice descriptions and piece counts).
  2. `Controllers/TaoPackingListController.ashx` (new invoice names at creation; existing stored names unchanged).
  3. `PrintControllers/InDanhMucKhaiHQ02/Default.aspx.cs`.
  4. `PrintControllers/InToKhaiHQ/Default.aspx.cs`.
  5. `Views/chungtuxuatkhoNV/master.ascx` (download without orphan Chrome window).
- Source files already equal Azure before this release: `PrintControllers/InInvoice/Default.aspx.cs`, `PrintControllers/InPO/Invoice.aspx.cs`, `PrintControllers/More/print_TTHD.aspx.cs`, `print_TTHDVND.aspx.cs`, `print_HDNFOBUSD.aspx.cs`, `print_HDNFOBVND.aspx.cs`, and `Controllers/HoaDonChiTietController.ashx`.
- Test-only DSDH state changes, DB updates/backfills, and INV fee rollback were **not** carried to Azure in this operation. GitHub release workflows updated for legacy CRLF validation without modifying application source.

## Read-only production database audit

Database: **`ancotrading2019`** (DB_NAME() asserted). [Audit workflow](https://github.com/ngocnhanvo/ancotrading/actions/runs/48976256816) and [P/O fee diagnosis](https://github.com/ngocnhanvo/ancotrading/actions/runs/48976708808).

**Existing required tables/columns:**
- `dbo.c_phidonhang`: `daphanbo`, `phitang`, `phi`, `c_donhang_id`.
- `dbo.c_donhang`: `amount`, `totalamount`, `discount`.
- `dbo.c_dongdonhang`: `giahopdong`, `phi`, `phitru`.
- `dbo.c_hoadon_ct.ten_sanpham` and `dbo.md_sanpham.md_phukien_id`.
- The five-file customs/invoice release passed additional read-only existence checks for `md_bo`, `md_bo_chitiet`, `md_phukien`, `md_chucnang`, and `md_chungloai` and their required columns.

**Missing production schema from PREVIOUS features:**
1. **Entire table `dbo.c_packinginvoice_phanbo` absent.** Prepared migration: `docs/database/migrations/20261030_c_packinginvoice_phanbo.sql`, which creates the allocation ledger and indexes.
2. **`dbo.c_chitietbaogiaqr.soluong_pallet` absent.** Prepared migration: `docs/database/migrations/20261118_qo_qr_soluong_pallet.sql`, which adds `NUMERIC(18,0)` and default zero for historical entries.

These are required to complete prior deposit-allocation and Q/O QR functionality, not newly introduced by the five files released today. Do **not** assume a successful Azure code sync means the corresponding DB migration ran.

**P/O fee safety finding:**
- Production `updateCBMCBFPO` SQL trigger is enabled.
- Production `updateAmount` SQL trigger **exists but is disabled**, unlike the previously tested SQL test environment.
- Aggregate read-only consistency check: **83 out of 8,814** P/O rows have `totalamount` differing by more than 0.01 from `amount - amount*discount/100`. This is not a proof that the disabled trigger caused each mismatch.
- Therefore [P/O fee workflow](https://github.com/ngocnhanvo/ancotrading/actions/runs/48976708808) intentionally failed preflight and **did not push** P/O fee code.
- Pending PO changes are `App_Code/Public.cs -> triggerDonHang`, `Controllers/PhiDonHangController.ashx`, and `PrintControllers/InDonHang/Default.aspx.cs`. This group must remain atomic: changing print without recalculating saved `amount` can leave grid and printed totals different. Assess trigger ownership and downstream payments/discount handling before deciding whether to enable the trigger or implement a verified application-layer update.

## Twilio and INV fee boundaries

- GitHub `App_Code/Public.cs` now expects Twilio secrets in IIS environment or deployment-only Web.config; current Azure runtime secret configuration was **not verified**. Do not blindly replace Azure `Public.cs`: this could disable messaging if production variables are missing. Old Twilio token in history should be revoked/rotated by an authorized operator. No credentials are recorded in this checkpoint.
- The INV allocated-fee filtering of `Controllers/TaoPackingListController.ashx` was initially reverted on 2026-12-09 pending customer test/approval. The project owner **explicitly approved releasing the previously tested fix on 2026-12-12**. It was restored on GitHub `master` at `2ca7dd9c70a0a07f44c418509ae7b3bf129e2209`, and [guardedly synchronized to Azure `master` with independent remote SHA verification](https://github.com/ngocnhanvo/ancotrading/actions/runs/48977526643) as `c6c8b84ec3aba75eaf90b6af68b77aeadeb56feb`. Scope: exactly four `isnull(daphanbo, 0) = 0` filters when carrying PO fees into **newly created** INV; already-allocated fees are skipped; unallocated fees and historical INV remain unchanged. Production DB schema preflight passed without migration; no production business records were updated. Do not revert this approved release without a new decision.
- The test-only DSDH/3048/26 effective-state override is **excluded** from release scope; no data writes were made to that document.

## Completion and next steps

- **DONE:** production source sync of five verified customs/invoice files, remote SHA readback, schema existence checks for this release.
- **DONE:** user-approved INV allocated-fee logic synced to Azure `master` at `c6c8b84ec3aba75eaf90b6af68b77aeadeb56feb`, CI/source/DB schema and remote readback PASS; live IIS behavior after sync not independently smoke-tested.
- **BLOCKED:** P/O allocated-fee release by disabled production `updateAmount` trigger and existing `totalamount` inconsistencies. Must inspect downstream impact and decide safe remediation, then repeat guarded deployment.
- **PENDING:** run/review both historical DB migrations in a separately approved production database change; verify production IIS runtime/QA; verify Twilio secret configuration before deploying its related source change.
- This checkpoint verifies Azure `master`, not live production IIS deployment or runtime UI after release.
