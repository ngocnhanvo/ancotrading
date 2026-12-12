# AncoTrading Azure production release checkpoint — 2026-12-12

**Scope:** bring completed AncoTrading changes from `ngocnhanvo/ancotrading@master` into Azure DevOps AncoTrading `master`, excluding the one-off test-only effective-state override of DSDH/3048/26. No production data or database schema changes were authorized or made in this task.

## CRITICAL CORRECTION (2026-12-12): real production SQL is isolated

**Owner-confirmed:** The actual AncoTrading production SQL database is **`ancotrading2026`**, accessed by the owner via a separate Remote Desktop environment. The owner's own read-only SSMS check returned **`ancotrading2026 | updateAmount | 0`** (`is_disabled = 0`, i.e. the trigger is **ENABLED**). The SQL definition the owner supplied uses `FOR INSERT, UPDATE` and calculates `totalamount` from `amount` and `discount`; it does not calculate `amount`.

**Correction of previous AI error:** GitHub Actions SQL checks, including checks previously described as "production preflight", were connected to **`ancotrading2019`**. This is **NOT** the owner's real production SQL database. Their 83/8,814 `totalamount` discrepancies, disabled `updateAmount`, trigger states, schema gaps and migration recommendations **apply only to that audited database, not `ancotrading2026`**. Do not assert any of these findings as real-production facts. The repo's `docs/database/schema-map.json` likewise identifies its origin database as `ancotrading2019` and marks that database's `updateAmount` disabled, which does not contradict the owner's separate production result.

**Deployment boundary:** The previously verified GitHub-to-Azure DevOps `master` source pushes remain verified **repository synchronizations**, but they do not establish that the isolated live production IIS site deployed those files or that the true production DB has the same schema/data. Do not declare real-production SQL verification based on the Actions reachable SQL host, and **do not connect to or write the isolated production DB without an explicitly authorized, available channel**. Remote Desktop host address and credentials are intentionally omitted from this public repo. Production-specific verification must be performed by the owner within the isolated environment or an explicitly authorized secure path.

## Verified Azure master source sync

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

## Read-only audit of Actions-reachable `ancotrading2019` (NOT real production)

Audited database: **`ancotrading2019`** (DB_NAME() asserted; **NOT `ancotrading2026` production**). [Audit workflow](https://github.com/ngocnhanvo/ancotrading/actions/runs/48976256816) and [P/O fee diagnosis](https://github.com/ngocnhanvo/ancotrading/actions/runs/48976708808).

**Existing required tables/columns:**
- `dbo.c_phidonhang`: `daphanbo`, `phitang`, `phi`, `c_donhang_id`.
- `dbo.c_donhang`: `amount`, `totalamount`, `discount`.
- `dbo.c_dongdonhang`: `giahopdong`, `phi`, `phitru`.
- `dbo.c_hoadon_ct.ten_sanpham` and `dbo.md_sanpham.md_phukien_id`.
- The five-file customs/invoice release passed additional read-only existence checks for `md_bo`, `md_bo_chitiet`, `md_phukien`, `md_chucnang`, and `md_chungloai` and their required columns.

**Missing schema in audited `ancotrading2019` only (real-production status UNKNOWN):**
1. **Entire table `dbo.c_packinginvoice_phanbo` absent.** Prepared migration: `docs/database/migrations/20261030_c_packinginvoice_phanbo.sql`, which creates the allocation ledger and indexes.
2. **`dbo.c_chitietbaogiaqr.soluong_pallet` absent.** Prepared migration: `docs/database/migrations/20261118_qo_qr_soluong_pallet.sql`, which adds `NUMERIC(18,0)` and default zero for historical entries.

These are required to complete prior deposit-allocation and Q/O QR functionality, not newly introduced by the five files released today. Do **not** assume a successful Azure code sync means the corresponding DB migration ran.

**P/O fee findings on `ancotrading2019` ONLY (not real production):**
- Audited `ancotrading2019` `updateCBMCBFPO` SQL trigger is enabled; real-production status has not been checked here.
- Audited `ancotrading2019` `updateAmount` SQL trigger **exists but is disabled**. **Real production `ancotrading2026` has `updateAmount` enabled per owner SSMS readback**.
- On audited `ancotrading2019` ONLY, aggregate read-only consistency check: **83 out of 8,814** P/O rows have `totalamount` differing by more than 0.01 from `amount - amount*discount/100`. This is not a proof that the disabled trigger caused each mismatch.
- The initial [P/O fee workflow](https://github.com/ngocnhanvo/ancotrading/actions/runs/48976708808) blocked release because `updateAmount` was disabled on **the wrong SQL environment (`ancotrading2019`)**. The owner explicitly authorized synchronizing source separately. It was incorrect to infer that the real production trigger needed enabling; the owner subsequently confirmed it is already enabled on `ancotrading2026`.
- **P/O source RELEASED to Azure `master` on 2026-12-12:** [owner-approved guarded workflow #48979646940](https://github.com/ngocnhanvo/ancotrading/actions/runs/48979646940) PASS. Azure parent `c6c8b84ec3aba75eaf90b6af68b77aeadeb56feb`, new verified SHA **`e451a164351d22f3489a3eb228550c5866cfeec7`**, exact source-only files:
  1. `App_Code/Public.cs`: patch **only** `Public.triggerDonHang()` to exclude allocated fees from `amount` and tolerate empty quantities, preserving Azure Twilio settings/credentials;
  2. `Controllers/PhiDonHangController.ashx`: update fee allocation, refresh prices, recompute persisted P/O `amount`;
  3. `PrintControllers/InDonHang/Default.aspx.cs`: exclude already-allocated fee rows from PO export.
- The release **did not change any SQL trigger, DB schema, production business data, historical PO amount, INV source, or test-only DSDH status**. Read-only preflight against **`ancotrading2019` only** found `updateCBMCBFPO` ENABLED, `updateAmount` DISABLED, and 83/8814 `totalamount` discrepancies; **none of these are confirmed findings on actual `ancotrading2026` production**.
- **OWNER CORRECTION:** `dbo.updateAmount` is **already enabled on real production `ancotrading2026`** per the owner's SSMS check. There is **no established need to re-enable it**. Verify actual production behavior and end-to-end Amount consistency when appropriate through the owner's isolated environment. The previously synced C# code recalculates `c_donhang.amount` on fee operations; this repo sync alone does not prove actual IIS deployment. No live real-production IIS smoke test or PDF/Excel UAT was done.

## Twilio and INV fee boundaries

- GitHub `App_Code/Public.cs` now expects Twilio secrets in IIS environment or deployment-only Web.config; current Azure runtime secret configuration was **not verified**. Do not blindly replace Azure `Public.cs`: this could disable messaging if production variables are missing. Old Twilio token in history should be revoked/rotated by an authorized operator. No credentials are recorded in this checkpoint.
- The INV allocated-fee filtering of `Controllers/TaoPackingListController.ashx` was initially reverted on 2026-12-09 pending customer test/approval. The project owner **explicitly approved releasing the previously tested fix on 2026-12-12**. It was restored on GitHub `master` at `2ca7dd9c70a0a07f44c418509ae7b3bf129e2209`, and [guardedly synchronized to Azure `master` with independent remote SHA verification](https://github.com/ngocnhanvo/ancotrading/actions/runs/48977526643) as `c6c8b84ec3aba75eaf90b6af68b77aeadeb56feb`. Scope: exactly four `isnull(daphanbo, 0) = 0` filters when carrying PO fees into **newly created** INV; already-allocated fees are skipped; unallocated fees and historical INV remain unchanged. **`ancotrading2019`** schema preflight passed without migration; **the true `ancotrading2026` schema was not checked by Actions**. No production business records were updated. Do not revert this approved release without a new decision.
- The test-only DSDH/3048/26 effective-state override is **excluded** from release scope; no data writes were made to that document.

## Completion and next steps

- **DONE:** Azure `master` source sync of five verified customs/invoice files with remote SHA readback; database schema checks applied to `ancotrading2019` ONLY.
- **DONE:** user-approved INV allocated-fee logic synced to Azure `master` at `c6c8b84ec3aba75eaf90b6af68b77aeadeb56feb`, CI/source and remote readback PASS; DB schema preflight applied to `ancotrading2019` ONLY; isolated production SQL and live IIS behavior not independently checked.
- **DONE (Azure source only):** P/O allocation/Amount/print code pushed as three-file atomic release at `e451a164351d22f3489a3eb228550c5866cfeec7`, readback PASS. **Confirmed by owner:** real-production `ancotrading2026.updateAmount` is already ENABLED. **UNKNOWN:** production IIS deployment and actual data consistency; 83 discrepancies were on `ancotrading2019`, not the real production DB.
- **PENDING:** independently determine whether either historical migration is even needed in real `ancotrading2026` (previous absence was observed on `ancotrading2019` ONLY); verify production IIS runtime/QA and Twilio configuration before any related source change. No real production SQL migration is authorized or implied.
- This checkpoint verifies Azure `master` repository synchronization, **not** deployment into live production IIS or real `ancotrading2026` SQL behavior.
