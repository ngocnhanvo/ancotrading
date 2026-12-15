# AncoTrading customs M2 last-column Azure source release — 2026-12-15

## Owner approval and scope
- Owner inspected and confirmed the local IIS test of the **Danh mục khai hải quan (Mẫu 2)** print layout on 2026-12-15, then explicitly approved production synchronization.
- Requirement: move **Tổng số lượng cái** from Excel column F to the final column **I**, immediately after **Thành tiền** (H).
- Expected columns A–I: Mã, Diễn giải, Mã HS 8 số, Xuất xứ, Số lượng, Đơn vị tính, Đơn giá, Thành tiền, Tổng số lượng cái.
- Preserve the piece conversion formula `soLuong * soCaiTrongBo`, data, number styles, and Excel print area A–I.
- Do not modify `In Tờ Khai Hải Quan`, other print templates, SQL, or business data.

## Implementation and local verification
- Application source path: `PrintControllers/InDanhMucKhaiHQ02/Default.aspx.cs`, header `s1.GetRow(13)`, detail row `ir.CreateCell(8)`.
- Shared piece-count helper: `App_Code/AncoPrintProductHelper.cs` remains unchanged.
- GitHub approved source commit: `723ff79f69e43ef4dd63df60dcd11df2c31c78d0` (print source + business logic notes).
- Local IIS test deployment: Windows Bridge workflow [#49488001734](https://github.com/ngocnhanvo/windows-ai-bridge/actions/runs/49488001734), **SUCCESS**.
- Local deployment log confirmed EXACT_BASE guard, backup at `D:\HeThongs\anco-local-backups\M2-last-column-49488001734`, hash readback PASS, HTTP 200. Owner independently confirmed the export looked correct.

## Azure master production SOURCE synchronization — verified
- GitHub release workflow [#49488651074](https://github.com/ngocnhanvo/ancotrading/actions/runs/49488651074): **SUCCESS**.
- Azure production Git repository: `https://dev.azure.com/vongocnhancd10cntt2/AncoTrading/_git/AncoTrading`, branch `master`.
- Azure master BEFORE: `e451a164351d22f3489a3eb228550c5866cfeec7`.
- Azure master AFTER (remote SHA readback): **`917a8c55b925d859a849502462174799a7a5423f`**.
- Verified precisely one modified Azure file: `PrintControllers/InDanhMucKhaiHQ02/Default.aspx.cs`.
- Workflow logged `APPROVED_SOURCE_DELTA_PASS` (11 reviewed replacements), `AZURE_M2_PATCH_APPLIED_ONE_FILE_ONLY`, `AZURE_RELEASE_SCOPE_PASS`, `AZURE_M2_CONTENT_READBACK_PASS` and `AZURE_MASTER_AFTER_VERIFIED`.
- No production SQL/schema/data writes and no changes to other Azure files. Azure source changes were performed without forcing unrelated historical GitHub commits into production.

## Deployment boundary
- **Confirmed:** source in Azure DevOps production `master` now contains the user-approved M2 change.
- **Not independently confirmed:** whether an isolated live production IIS application has already pulled/deployed this Azure commit. Owner's true production database `ancotrading2026` is isolated; actions-accessible `ancotrading2019` must not be mistaken for it.
- Do not report live production IIS UAT as PASS without direct site/export proof. If requested, check IIS release mechanism or obtain authorized deployment and export readback from the isolated environment. No DB change is necessary for this print-layout-only release.

## Where implemented
- `PrintControllers/InDanhMucKhaiHQ02/Default.aspx.cs` → `CreateWorkBookPO`.
- `docs/knowledge-base/BUSINESS_LOGIC.md` → `Tổng số lượng cái` positional invariant.
