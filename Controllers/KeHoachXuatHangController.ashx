<%@ WebHandler Language="C#" Class="KeHoachXuatHangController" %>

using System;
using System.Web;
using System.Linq;
using System.Data;
using System.IO;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public class KeHoachXuatHangController : IHttpHandler {

    LinqDBDataContext db = new LinqDBDataContext();

    public void ProcessRequest (HttpContext context) {
        String action, oper;
        action = context.Request.QueryString["action"];
        oper = context.Request.Form["oper"];
        switch (action)
        {
            case "autostopkh":
                this.autostopKH(context);
                break;
            case "stopkh":
                this.stopKH(context);
                break;
            case "activekh":
                this.activeKH(context);
                break;
            case "listfinalfiles":
                this.listFinalFiles(context);
                break;
            case "uploadfinalfiles":
                this.uploadFinalFiles(context);
                break;
            case "deletefinalfile":
                this.deleteFinalFile(context);
                break;
            case "downloadfinalfile":
                this.downloadFinalFile(context);
                break;
            default:
                switch (oper)
                {
                    case "edit":
                        this.edit(context);
                        break;
                    default:
                        this.load(context);
                        break;
                }
                break;
        }
    }

    private static readonly string[] FinalFileTypes = { "KHACH_KIEM_FINAL", "XUONG_KIEM_FINAL" };
    private static readonly string[] FinalFileExtensions = { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".jpg", ".jpeg", ".png", ".gif", ".zip" };

    private bool isFinalFileType(string fileType)
    {
        return !String.IsNullOrWhiteSpace(fileType) && FinalFileTypes.Contains(fileType);
    }

    private void writeFinalFileJson(HttpContext context, object payload)
    {
        context.Response.TrySkipIisCustomErrors = true;
        context.Response.ContentType = "application/json";
        context.Response.Charset = "UTF-8";
        context.Response.Write(new JavaScriptSerializer().Serialize(payload));
    }

    private void listFinalFiles(HttpContext context)
    {
        string keHoachId = context.Request.QueryString["khxh"];
        string fileType = context.Request.QueryString["loai"];
        if (String.IsNullOrWhiteSpace(keHoachId) || !isFinalFileType(fileType))
        {
            writeFinalFileJson(context, new { success = false, message = "Dữ liệu tệp đính kèm không hợp lệ." });
            return;
        }

        var files = db.md_taptins
            .Where(t => t.lienket == keHoachId && t.doituong_dinhkem == fileType && (t.hoatdong == null || t.hoatdong == true))
            .OrderByDescending(t => t.ngaytao)
            .Select(t => new
            {
                id = t.md_taptin_id,
                name = t.tentaptin,
                size = t.size,
                url = "Controllers/KeHoachXuatHangController.ashx?action=downloadfinalfile&id=" + t.md_taptin_id
            })
            .ToList();

        writeFinalFileJson(context, new { success = true, files = files });
    }

    private void uploadFinalFiles(HttpContext context)
    {
        // Không để lỗi hệ thống trả trang HTML 500 cho AJAX upload.
        // Giao diện cần nhận JSON để thông báo được nguyên nhân cho người dùng.
        try
        {
            uploadFinalFilesCore(context);
        }
        catch (Exception)
        {
            writeFinalFileJson(context, new
            {
                success = false,
                message = "Không thể tải tệp lên. Vui lòng kiểm tra lại tệp hoặc liên hệ quản trị viên."
            });
        }
    }

    private void uploadFinalFilesCore(HttpContext context)
    {
        string keHoachId = context.Request.Form["khxh"];
        string fileType = context.Request.Form["loai"];
        if (String.IsNullOrWhiteSpace(keHoachId) || !isFinalFileType(fileType))
        {
            writeFinalFileJson(context, new { success = false, message = "Dữ liệu tệp đính kèm không hợp lệ." });
            return;
        }

        var keHoach = db.c_kehoachxuathangs.FirstOrDefault(k => k.c_kehoachxuathang_id == keHoachId);
        if (keHoach == null || String.Equals(keHoach.md_trangthai_id, "KETTHUC", StringComparison.OrdinalIgnoreCase))
        {
            writeFinalFileJson(context, new { success = false, message = "Kế hoạch không tồn tại hoặc đã kết thúc." });
            return;
        }

        var uploadedNames = new List<string>();
        var errors = new List<string>();
        string folder = context.Server.MapPath("~/FileAttach/KeHoachXuatHangFinal/");
        Directory.CreateDirectory(folder);

        for (int i = 0; i < context.Request.Files.Count; i++)
        {
            HttpPostedFile postedFile = context.Request.Files[i];
            string originalName = Path.GetFileName(postedFile.FileName ?? String.Empty);
            string extension = Path.GetExtension(originalName).ToLowerInvariant();
            if (String.IsNullOrWhiteSpace(originalName)) continue;
            if (!FinalFileExtensions.Contains(extension))
            {
                errors.Add(originalName + ": định dạng tệp không được hỗ trợ.");
                continue;
            }
            if (postedFile.ContentLength <= 0 || postedFile.ContentLength > 20 * 1024 * 1024)
            {
                errors.Add(originalName + ": dung lượng phải từ 1 byte đến 20 MB.");
                continue;
            }

            string fileId = Helper.getNewId();
            string relativePath = "FileAttach/KeHoachXuatHangFinal/" + fileId + extension;
            string physicalPath = Path.Combine(folder, fileId + extension);
            try
            {
                postedFile.SaveAs(physicalPath);
                db.md_taptins.InsertOnSubmit(new md_taptin
                {
                    md_taptin_id = fileId,
                    lienket = keHoachId,
                    doituong_dinhkem = fileType,
                    trangthai = "HIEULUC",
                    tentaptin = originalName,
                    path = relativePath,
                    mimetype = postedFile.ContentType,
                    size = postedFile.ContentLength,
                    hoatdong = true,
                    ngaytao = DateTime.Now,
                    nguoitao = UserUtils.getUser(context)
                });
                uploadedNames.Add(originalName);
            }
            catch
            {
                // Việc dọn tệp không được phép làm phát sinh lỗi 500 lần nữa.
                try
                {
                    if (File.Exists(physicalPath)) File.Delete(physicalPath);
                }
                catch { }
                errors.Add(originalName + ": không thể lưu tệp.");
            }
        }

        try
        {
            if (uploadedNames.Count > 0) db.SubmitChanges();
        }
        catch
        {
            writeFinalFileJson(context, new { success = false, message = "Không thể lưu thông tin tệp đính kèm. Vui lòng thử lại hoặc liên hệ quản trị viên." });
            return;
        }
        writeFinalFileJson(context, new
        {
            success = uploadedNames.Count > 0,
            message = uploadedNames.Count > 0 ? "Đã tải lên: " + String.Join(", ", uploadedNames) : "Chưa có tệp hợp lệ để tải lên.",
            errors = errors
        });
    }

    private void downloadFinalFile(HttpContext context)
    {
        string fileId = context.Request.QueryString["id"];
        var file = db.md_taptins.FirstOrDefault(t => t.md_taptin_id == fileId
            && FinalFileTypes.Contains(t.doituong_dinhkem)
            && (t.hoatdong == null || t.hoatdong == true));
        if (file == null)
        {
            context.Response.StatusCode = 404;
            return;
        }

        string physicalPath = context.Server.MapPath("~/" + file.path);
        if (!File.Exists(physicalPath))
        {
            context.Response.StatusCode = 404;
            return;
        }

        context.Response.Clear();
        context.Response.ContentType = String.IsNullOrWhiteSpace(file.mimetype) ? "application/octet-stream" : file.mimetype;
        context.Response.AddHeader("Content-Disposition", "attachment; filename=\"" + Path.GetFileName(file.tentaptin).Replace("\"", String.Empty) + "\"");
        context.Response.TransmitFile(physicalPath);
        context.ApplicationInstance.CompleteRequest();
    }

    private void deleteFinalFile(HttpContext context)
    {
        string fileId = context.Request.Form["id"];
        string keHoachId = context.Request.Form["khxh"];
        string fileType = context.Request.Form["loai"];
        if (String.IsNullOrWhiteSpace(fileId) || String.IsNullOrWhiteSpace(keHoachId) || !isFinalFileType(fileType))
        {
            writeFinalFileJson(context, new { success = false, message = "Dữ liệu tệp đính kèm không hợp lệ." });
            return;
        }

        var keHoach = db.c_kehoachxuathangs.FirstOrDefault(k => k.c_kehoachxuathang_id == keHoachId);
        if (keHoach == null || String.Equals(keHoach.md_trangthai_id, "KETTHUC", StringComparison.OrdinalIgnoreCase))
        {
            writeFinalFileJson(context, new { success = false, message = "Kế hoạch không tồn tại hoặc đã kết thúc." });
            return;
        }

        var file = db.md_taptins.FirstOrDefault(t => t.md_taptin_id == fileId
            && t.lienket == keHoachId
            && t.doituong_dinhkem == fileType
            && (t.hoatdong == null || t.hoatdong == true));
        if (file == null)
        {
            writeFinalFileJson(context, new { success = false, message = "Không tìm thấy tệp cần xóa." });
            return;
        }

        string relativePath = file.path ?? String.Empty;
        file.hoatdong = false;
        file.ngaycapnhat = DateTime.Now;
        file.nguoicapnhat = UserUtils.getUser(context);
        try
        {
            db.SubmitChanges();
        }
        catch
        {
            writeFinalFileJson(context, new { success = false, message = "Không thể cập nhật thông tin xóa tệp." });
            return;
        }

        try
        {
            string folder = Path.GetFullPath(context.Server.MapPath("~/FileAttach/KeHoachXuatHangFinal/"));
            string physicalPath = Path.GetFullPath(context.Server.MapPath("~/" + relativePath));
            if (physicalPath.StartsWith(folder, StringComparison.OrdinalIgnoreCase) && File.Exists(physicalPath))
                File.Delete(physicalPath);
        }
        catch
        {
            writeFinalFileJson(context, new { success = true, message = "Đã xóa tệp khỏi hệ thống. Tệp vật lý sẽ được dọn dẹp sau." });
            return;
        }

        writeFinalFileJson(context, new { success = true, message = "Đã xóa tệp thành công." });
    }

    public void autostopKH(HttpContext context)
    {
        try
        {
            string kh_id = context.Request.QueryString["khxh"];
            string msg = "";
            //--
            int check = db.c_kehoachxuathangs.Where(p => !p.md_trangthai_id.Equals("KETTHUC") && p.cbm_conlai <= 0).Count();
            if (check <= 0)
            {
                msg = "Không có Kế hoạch nào có CBM <= 0!";
            }
            else
            {
                foreach(c_kehoachxuathang khxh in db.c_kehoachxuathangs.Where(p => !p.md_trangthai_id.Equals("KETTHUC") && p.cbm_conlai <= 0))
                {
                    khxh.md_trangthai_id = "KETTHUC";
                }
                check = 1;
            }

            if(check == 1)
            {
                msg = "Cập nhật thành công.";
                db.SubmitChanges();
            }
            context.Response.Write(msg);
        }
        catch (Exception e)
        {
            context.Response.Write("Lỗi xảy ra khi kết thúc KHXH!, " + e.Message);
        }
    }

    public void stopKH(HttpContext context)
    {
        try
        {
            string kh_id = context.Request.QueryString["khxh"];
            string msg = "";
            bool next;
            c_kehoachxuathang khxh = db.c_kehoachxuathangs.FirstOrDefault(p => p.c_kehoachxuathang_id.Equals(kh_id));
            if (khxh == null)
            {
                next = false;
                msg = "Kế hoạch không tồn tại! có thể đã được xóa trước đó!, " + kh_id;
            }
            else
            {
                switch (khxh.md_trangthai_id)
                {
                    case "SOANTHAO":
                        next = false;
                        msg = "Phải hiệu lực mới được kết thức kế hoạch!";
                        break;
                    case "KETTHUC":
                        next = false;
                        msg = "Hiện tại trạng thái của kế hoạch đã là Kết Thúc!";
                        break;
                    case "HIEULUC":
                        next = true;
                        msg = "Kết thúc kế hoạch thành công!";
                        break;
                    default:
                        next = false;
                        msg = "Không xác định được trạng thái của kế hoạch!";
                        break;
                }
            }

            if (next)
            {
                khxh.md_trangthai_id = "KETTHUC";
                db.SubmitChanges();
            }
            context.Response.Write(msg);
        }
        catch (Exception e)
        {
            context.Response.Write("Lỗi xảy ra khi kết thúc KHXH!, " + e.Message);
        }
    }

    public void activeKH(HttpContext context) {
        try
        {
            string kh_id = context.Request.QueryString["khxh"];
            string msg = "";
            bool next = true;
            var khxh = db.c_kehoachxuathangs.FirstOrDefault(k=>k.c_kehoachxuathang_id.Equals(kh_id));

            if (!khxh.khongtem.Equals(true) && khxh.ngayxacnhantem == null)
            {
                next = false;
                msg += "<div>Vui lòng chọn ngày xác nhận tem!</div>";
            }

            if (!khxh.khongbaobi.Equals(true) && khxh.ngayxacnhanbaobi == null)
            {
                next = false;
                msg += "<div>Vui lòng chọn ngày xác nhận bao bì!</div>";
            }

            // if (!khxh.khongkhachkiem.Equals(true) && khxh.ngaykhachkiem == null)
            // {
            // next = false;
            // msg += "<div>Vui lòng chọn ngày khách kiểm!</div>";
            // }

            // if (khxh.ngayxuathang == null)
            // {
            // next = false;
            // msg += "<div>Vui lòng chọn ngày xuất hàng!</div>";
            // }

            if (khxh.ngayxonghang == null)
            {
                next = false;
                msg += "<div>Vui lòng chọn ngày xong hàng!</div>";
            }

            // if (khxh.ngaykiemhang == null)
            // {
            // next = false;
            // msg += "<div>Vui lòng chọn ngày kiểm hàng!</div>";
            // }

            if (next)
            {
                khxh.md_trangthai_id = "HIEULUC";
                db.SubmitChanges();
                context.Response.Write("Hiệu lực kế hoạch xuất hàng thành công!");
            }
            else {
                context.Response.Write(msg);
            }
        }
        catch (Exception)
        {
            context.Response.Write("Lỗi xảy ra khi hiệu lực KHXH!");
        }
    }

    public void edit(HttpContext context)
    {
        try
        {
            // Checkbox không có trong form sẽ không được gửi lên; mặc định là false để tránh lỗi 500.
            string kt = (context.Request.Form["khongtem"] ?? "false").ToLower();
            string kbb = (context.Request.Form["khongbaobi"] ?? "false").ToLower();
            string kkk = (context.Request.Form["khongkhachkiem"] ?? "false").ToLower();


            bool  khongtem, khongbaobi, khongkhachkiem;
            khongtem = khongbaobi = khongkhachkiem = false;

            if (kt.Equals("on") || kt.Equals("true"))
            { khongtem = true; }

            if (kbb.Equals("on") || kbb.Equals("true"))
            { khongbaobi = true; }

            if (kkk.Equals("on") || kkk.Equals("true"))
            { khongkhachkiem = true; }

            String ngaygiaohang, ngayxonghang, ngayxacnhantem, ngayxacnhanbaobi, ngaycotem_baobi, ngaykiemhang, ngayxuathang, ngaykhachkiem, c_kehoachxuathang_id, ketquakiemhang, ngayxnbaobi;
            ngaygiaohang = context.Request.Form["ngaygiaohang"];
            ngayxonghang = context.Request.Form["ngayxonghang"];
            ngayxacnhantem = context.Request.Form["ngayxacnhantem"];
            ngayxnbaobi = context.Request.Form["ngaytrenhat"];
            ngayxacnhanbaobi = context.Request.Form["ngayxacnhanbaobi"];
            ngaycotem_baobi = context.Request.Form["ngaycotem_baobi"];
            ngaykiemhang = context.Request.Form["ngaykiemhang"];
            ngayxuathang = context.Request.Form["ngayxuathang"];
            ngaykhachkiem = context.Request.Form["ngaykhachkiem"];
            c_kehoachxuathang_id = context.Request.Form["id"];
            ketquakiemhang = context.Request.Form["ketquakiemhang"];
            c_kehoachxuathang kh = db.c_kehoachxuathangs.FirstOrDefault(p => p.c_kehoachxuathang_id.Equals(c_kehoachxuathang_id));
            if (kh != null)
            {
                if (String.Equals(kh.md_trangthai_id, "SOANTHAO", StringComparison.OrdinalIgnoreCase))
                {
                    c_kehoachxuathang khxh = db.c_kehoachxuathangs.FirstOrDefault(p => p.c_kehoachxuathang_id.Equals(c_kehoachxuathang_id));
                    khxh.chungloaihang = context.Request.Form["chungloaihang"];

                    /*if (ngaygiaohang != "")
                    {
                        khxh.ngaygiaohang = DateTime.ParseExact(ngaygiaohang, "dd/MM/yyyy", null);    
                    }*/
                    if (!String.IsNullOrWhiteSpace(ngayxonghang))
                    {
                        khxh.ngayxonghang = DateTime.ParseExact(ngayxonghang, "dd/MM/yyyy", null);
                    }
                    /*if (ngaykhachkiem != "")
                    {
                        khxh.ngaykhachkiem = DateTime.ParseExact(ngaykhachkiem, "dd/MM/yyyy", null);
                    }*/
                    khxh.khongtem = khongtem;
                    if (!String.IsNullOrWhiteSpace(ngayxacnhantem))
                    {
                        khxh.ngayxacnhantem = DateTime.ParseExact(ngayxacnhantem, "dd/MM/yyyy", null);
                    }
                    khxh.khongbaobi = khongbaobi;
                    if (!String.IsNullOrWhiteSpace(ngayxacnhanbaobi))
                    {
                        khxh.ngayxacnhanbaobi = DateTime.ParseExact(ngayxacnhanbaobi, "dd/MM/yyyy", null);
                    }

                    // Ngày có tem/BB là dữ liệu người dùng nhập tại KHXH.
                    // Khi form có gửi trường này: có ngày thì lưu, để trống thì xóa giá trị cũ.
                    if (ngaycotem_baobi != null)
                    {
                        khxh.ngaycotem_baobi = String.IsNullOrWhiteSpace(ngaycotem_baobi)
                            ? (DateTime?)null
                            : DateTime.ParseExact(ngaycotem_baobi, "dd/MM/yyyy", null);
                    }
                    khxh.khongkhachkiem = khongkhachkiem;
                    /*if (ngaykiemhang != "")
                    {
                        khxh.ngaykiemhang = DateTime.ParseExact(ngaykiemhang, "dd/MM/yyyy", null);
                    }*/

                    // ngaytrenhat đã được ẩn khỏi popup. Chỉ cập nhật khi form thực sự gửi trường này;
                    // nếu không sẽ giữ nguyên giá trị hiện có, tránh ParseExact(null) gây lỗi 500.
                    if (ngayxnbaobi != null)
                    {
                        khxh.ngayxnbaobi = String.IsNullOrWhiteSpace(ngayxnbaobi)
                            ? (DateTime?)null
                            : DateTime.ParseExact(ngayxnbaobi, "dd/MM/yyyy", null);
                    }
                    khxh.ketquakiemhang = ketquakiemhang;
                    string ngayKhachKiemFinal = context.Request.Form["ngaykiem_final_cuoicung"];
                    khxh.ngaykiem_final_cuoicung = String.IsNullOrWhiteSpace(ngayKhachKiemFinal)
                        ? (DateTime?)null
                        : DateTime.ParseExact(ngayKhachKiemFinal, "dd/MM/yyyy", null);
                    khxh.ketquakiem_final_cuoicung = context.Request.Form["ketquakiem_final_cuoicung"];

                    string xuongKiemFinal = context.Request.Form["xuong_kiem_final"] ?? "false";
                    khxh.xuong_kiem_final = xuongKiemFinal.Equals("on", StringComparison.OrdinalIgnoreCase)
                        || xuongKiemFinal.Equals("true", StringComparison.OrdinalIgnoreCase);
                    string ngayXuongKiemFinal = context.Request.Form["ngayxuongkiem_final"];
                    khxh.ngayxuongkiem_final = String.IsNullOrWhiteSpace(ngayXuongKiemFinal)
                        ? (DateTime?)null
                        : DateTime.ParseExact(ngayXuongKiemFinal, "dd/MM/yyyy", null);
                    khxh.ketquaxuongkiem_final = context.Request.Form["ketquaxuongkiem_final"];
                    khxh.nhanvienct = context.Request.Form["nhanvienct"];
                    //--
                    khxh.ghichu = context.Request.Form["ghichu"];
                    khxh.mota = context.Request.Form["mota"];
                    //--
                    khxh.ngaycapnhat = DateTime.Now;
                    khxh.nguoicapnhat = UserUtils.getUser(context);

                    foreach(c_kehoachxuathang kh2 in db.c_kehoachxuathangs.Where(p => p.so_po.Equals(khxh.so_po)))
                    {
                        if(String.Equals(kh2.md_trangthai_id, "SOANTHAO", StringComparison.OrdinalIgnoreCase))
                        {
                            kh2.nhanvienct = khxh.nhanvienct;
                        }
                    }
                    db.SubmitChanges();
                }
                else
                {
                    jqGridHelper.Utils.writeResult(0, "Không được chỉnh sửa kế hoạch này.!");
                }
            }
        }
        catch (Exception)
        {
            // jqGrid nhận XML kết quả thay vì lỗi HTTP 500; không đưa chi tiết nội bộ ra màn hình.
            jqGridHelper.Utils.writeResult(0, "Không thể lưu kế hoạch xuất hàng. Vui lòng kiểm tra lại dữ liệu và thử lại.");
        }
    }
    public void load(HttpContext context)
    {
        context.Response.ContentType = "text/xml";
        context.Response.Charset = "UTF-8";
        bool isadmin = db.nhanviens.FirstOrDefault(p => p.manv.Equals(UserUtils.getUser(context))).isadmin.Value;

        String dateFrom, dateTo, dateType;
        dateFrom = context.Request.QueryString["dateFrom"];
        dateTo = context.Request.QueryString["dateTo"];
        dateType = context.Request.QueryString["dateType"];


        DateTime fromDate, toDate;
        fromDate = dateFrom == "" || dateFrom == null ? DateTime.Now : DateTime.ParseExact(dateFrom, "dd/MM/yyyy", null);
        toDate = dateTo == "" || dateTo  == null ? DateTime.Now : DateTime.ParseExact(dateTo, "dd/MM/yyyy", null);

        string from = string.Format(@"convert(datetime, N'{0} 00:00:00', 103)", fromDate.ToString("dd/MM/yyy"));
        string to = string.Format(@"convert(datetime, N'{0} 23:59:59', 103)", toDate.ToString("dd/MM/yyy"));
        //// filter
        String filter = "";
        bool _search = bool.Parse(context.Request.QueryString["_search"]);
        if (_search)
        {
            String _filters = context.Request.QueryString["filters"];
            jqGridHelper.Filter f = jqGridHelper.Filter.CreateFilter(_filters);
            filter = f.ToScript();
        }

        // phân quyền theo nhóm
        String manv = UserUtils.getUser(context);
        String strAccount = "";
        System.Collections.Generic.List<String> lstAccount = LinqUtils.GetUserListInGroup(manv);
        foreach (String item in lstAccount)
        {
            strAccount += String.Format(", '{0}'", item);
        }
        strAccount = String.Format("'{0}'{1}", manv, strAccount);

        int page = int.Parse(context.Request.QueryString["page"]);
        int limit = int.Parse(context.Request.QueryString["rows"]);
        String sidx = context.Request.QueryString["sidx"];
        String sord = context.Request.QueryString["sord"];

        if (String.IsNullOrWhiteSpace(sidx))
        {
            sidx = "c_kehoachxuathang_id";
        }

        // Cột P/O hiển thị số chứng từ của đơn hàng. Ở truy vấn phân trang,
        // nguồn dữ liệu là @tblKHXH với alias kh nên không dùng được dh.sochungtu.
        // Quy đổi cả giá trị cũ để người dùng không bị lỗi khi trang còn cache JavaScript.
        if (String.Equals(sidx, "dh.sochungtu", StringComparison.OrdinalIgnoreCase)
            || String.Equals(sidx, "c_donhang_id", StringComparison.OrdinalIgnoreCase))
        {
            sidx = "kh.sochungtu";
        }

        // jqGrid chỉ gửi asc/desc; chuẩn hóa để không đưa dữ liệu bất thường vào SQL động.
        sord = String.Equals(sord, "desc", StringComparison.OrdinalIgnoreCase) ? "desc" : "asc";

        string strsql = @"
        declare @tungay datetime = {0};
        declare @denngay datetime = {1};

        declare @tblKHXH table (
            c_kehoachxuathang_id nvarchar(32),
            md_trangthai_id nvarchar(32),
            sochungtu nvarchar(MAX),
	        so_po nvarchar(MAX),
	        chungloaihang nvarchar(MAX),
	        cbm decimal(18, 4),
	        cbm_conlai decimal(18, 4),
	        shipmenttime datetime,
	        c_danhsachdathang_id nvarchar(50),
	        ngaygiaohang datetime,
	        ngayxonghang datetime,
	        cont20 decimal(18, 4),
            cont40 decimal(18, 4),
            cont40hc decimal(18, 4),
            cont45 decimal(18, 4),
            contle decimal(18, 4),
	        ngayxuathang datetime,
	        ghichu nvarchar(MAX),
	        ketquakiemhang nvarchar(MAX),
	        ngaykiemhang datetime,
	        ngaykhachkiem datetime,
	        tre int,
	        hangiaohang datetime,
	        thang int,
            nam int,
	        ngayxonghang_xxn datetime,
	        ngaytrenhat datetime,
	        md_doitackinhdoanh_id nvarchar(32),
	        c_donhang_id nvarchar(32),
            ngayBHXN datetime,
            ngaytao datetime, 
            nguoitao nvarchar(32), 
            ngaycapnhat datetime, 
            nguoicapnhat nvarchar(32), 
            mota nvarchar(MAX), 
            hoatdong bit,
            nhanvienct nvarchar(MAX),
            khongkhachkiem bit,
            ngayxnbaobi datetime,
            khongtem bit, 
            ngayxacnhantem datetime,
			khongbaobi bit,
			ngayxacnhanbaobi datetime,
			ngaycotem_baobi datetime,
            ma_dtkd nvarchar(MAX),
            khachhang nvarchar(MAX),
            nguoilap nvarchar(MAX),
            ngaykiem_final_cuoicung datetime,
            ketquakiem_final_cuoicung nvarchar(MAX),
            xuong_kiem_final bit,
            ngayxuongkiem_final datetime,
            ketquaxuongkiem_final nvarchar(MAX)
        )
        insert into @tblKHXH
        select distinct
            kh.c_kehoachxuathang_id, 
            kh.md_trangthai_id,
            dh.sochungtu,
	        kh.so_po, 
            kh.chungloaihang, 
            kh.cbm, 
            kh.cbm_conlai, 
            kh.shipmenttime, 
            kh.c_danhsachdathang_id, 
	        kh.ngaygiaohang, 
            kh.ngayxonghang, 
            dh.cont20,
            dh.cont40,
            dh.cont40hc,
            dh.cont45,
            dh.contle,
            kh.ngayxuathang,
	        kh.ghichu, 
            kh.ketquakiemhang, 
            kh.ngaykiemhang, 
            kh.ngaykhachkiem, 
            isnull((case when DATEDIFF(DAY, (kh.shipmenttime - 7), kh.ngayxonghang) > 0 then DATEDIFF(DAY, (kh.shipmenttime - 7), kh.ngayxonghang) else null end),0) as tre,
	        isnull(kh.ngaygiaohang, kh.shipmenttime) as hangiaohang,
	        kh.thang,
            kh.nam,
	        kh.shipmenttime - 7,
	        kh.ngayxnbaobi,
	        kh.md_doitackinhdoanh_id,
	        kh.c_donhang_id,
            kh.ngayBHXN,
            kh.ngaytao, 
            kh.nguoitao, 
            kh.ngaycapnhat, 
            kh.nguoicapnhat, 
            kh.mota, 
            kh.hoatdong,
            kh.nhanvienct,
            kh.khongkhachkiem,
            kh.ngayxnbaobi,
            kh.khongtem, 
            kh.ngayxacnhantem,
			kh.khongbaobi,
			kh.ngayxacnhanbaobi,
			kh.ngaycotem_baobi,
            dtkd.ma_dtkd,
            khachhang.ma_dtkd,
            nv.hoten,
            kh.ngaykiem_final_cuoicung,
            kh.ketquakiem_final_cuoicung,
            kh.xuong_kiem_final,
            kh.ngayxuongkiem_final,
            kh.ketquaxuongkiem_final
        from c_kehoachxuathang kh
        left join c_donhang dh on kh.c_donhang_id = dh.c_donhang_id
        left join md_doitackinhdoanh dtkd on kh.md_doitackinhdoanh_id = dtkd.md_doitackinhdoanh_id
        left join md_doitackinhdoanh khachhang on dh.md_doitackinhdoanh_id = khachhang.md_doitackinhdoanh_id
        left join nhanvien nv on nv.manv = (select top 1 nguoitao from c_danhsachdathang where sochungtu = kh.c_danhsachdathang_id AND md_trangthai_id = 'HIEULUC')
        where 
	        kh.{3} between @tungay and @denngay
	        AND dh.md_trangthai_id != 'KETTHUC'
            {2} {4}
    
        declare @tblINV table (donhangId nvarchar(32), ngay_motokhai datetime)
                insert into @tblINV
                select dpkl.c_donhang_id, inv.ngay_motokhai 
                from c_packinginvoice inv
                inner join c_dongpklinv dpkl on dpkl.c_packinginvoice_id = inv.c_packinginvoice_id
                where 
	                dpkl.c_dongnhapxuat_id in
	                (
		                select c_dongnhapxuat_id 
		                from c_dongnhapxuat
		                where c_dongdonhang_id in (
			                select c_dongdonhang_id from c_dongdonhang where c_donhang_id in (
				                select khxh.c_donhang_id from @tblKHXH khxh
			                )
		                )
	                )        
        
        if(@count = 1)
        begin
            select count(1) FROM @tblKHXH kh
        end
        else
        begin 
            select
                P.c_kehoachxuathang_id,
                P.md_trangthai_id,
                P.khachhang,
                P.c_donhang_id,
                P.shipmenttime,
                P.ngayBHXN,
                P.c_danhsachdathang_id,
                P.dongghep,
                P.md_doitackinhdoanh_id,
                P.chungloaihang,
                P.cbm,
                P.cbm_conlai,
                P.ngayxonghang_xxn,
                P.ngayxonghang,
                P.ngaytrenhat,
                P.khongtem,
                P.ngayxacnhantem,
                P.khongbaobi,
                P.ngayxacnhanbaobi,
                P.ngaykiem_final,
                P.kiem_final,
                P.ketquakiemhang,
                P.etd,
                P.nhanvienct,
                P.nguoilap,
                isnull((DATEDIFF(day, P.shipmenttime, P.etd)), 0) as tre_nv,
                P.tre_ncc,
                P.mota,
                P.ngaykiem_inline,
                P.ketquakiem_inline,
                P.ngaykiem_loading,
                P.ketquakiem_loading,
                P.ketquakiem_final,
                P.ngaykiem_final_cuoicung,
                P.ketquakiem_final_cuoicung,
                P.file_kiem_final_khach,
                P.xuong_kiem_final,
                P.ngayxuongkiem_final,
                P.ketquaxuongkiem_final,
                P.file_kiem_final_xuong,
                P.gui_report_khachhang,
                P.ngaykeocont_xuathang,
                P.phuntrung_dacbiet,
                P.khong_phuntrung,
                P.hanhuongdantem_bb,
                P.ngayxuongnhantem_bb,
                P.ngayxuongguilayout,
                P.ngayxacnhanlayout,
                P.ngaycotem_baobi,
                P.cont20,
                P.cont40,
                P.cont40hc,
                P.contle,
                P.hxnxh,
                P.hccct,
                P.bhchs,
                P.ngaytao,
                P.nguoitao,
                P.ngaycapnhat,
                P.nguoicapnhat,
                P.hoatdong
            from (
                select
                    kh.c_kehoachxuathang_id,
                    kh.md_trangthai_id,
                    kh.khachhang,
                    kh.sochungtu as c_donhang_id,
                    kh.ngayBHXN,
                    kh.c_danhsachdathang_id,
                    piData.dongghep,
                    kh.ma_dtkd as md_doitackinhdoanh_id,
                    kh.chungloaihang,
                    kh.cbm,
                    kh.cbm_conlai,
                    kh.shipmenttime,
                    kh.ngayxonghang_xxn,
                    kh.ngayxonghang,
                    kh.ngaytrenhat,
                    kh.khongtem,
                    kh.ngayxacnhantem,
                    kh.khongbaobi,
                    kh.ngayxacnhanbaobi,
                    kh.ngaykiemhang as ngaykiem_final,
                    piData.kiem_final,
                    kh.ketquakiemhang,
                    (select top 1 inv.ngay_motokhai from @tblINV inv where inv.donhangId = kh.c_donhang_id order by inv.ngay_motokhai asc) as etd,
                    kh.nhanvienct,
                    kh.nguoilap,
                    isnull((case when DATEDIFF(day, (kh.shipmenttime - 7), kh.ngayxonghang) > 0 then DATEDIFF(day, (kh.shipmenttime - 7), kh.ngayxonghang) else null end), 0) as tre_ncc,
                    kh.mota,
                    cast(null as datetime) as ngaykiem_inline,
                    cast(null as nvarchar(max)) as ketquakiem_inline,
                    cast(null as datetime) as ngaykiem_loading,
                    cast(null as nvarchar(max)) as ketquakiem_loading,
                    cast(null as nvarchar(max)) as ketquakiem_final,
                    kh.ngaykiem_final_cuoicung,
                    kh.ketquakiem_final_cuoicung,
                    (select count(1) from md_taptin tt where tt.lienket = kh.c_kehoachxuathang_id
                        and tt.doituong_dinhkem = 'KHACH_KIEM_FINAL' and isnull(tt.hoatdong, 1) = 1) as file_kiem_final_khach,
                    kh.xuong_kiem_final,
                    kh.ngayxuongkiem_final,
                    kh.ketquaxuongkiem_final,
                    (select count(1) from md_taptin tt where tt.lienket = kh.c_kehoachxuathang_id
                        and tt.doituong_dinhkem = 'XUONG_KIEM_FINAL' and isnull(tt.hoatdong, 1) = 1) as file_kiem_final_xuong,
                    piData.gui_report_khachhang,
                    keoContData.ngaykeocont_xuathang,
                    piData.phuntrung_dacbiet,
                    piData.khong_phuntrung,
                    piData.hangiaohang_po as hanhuongdantem_bb,
                    cast(null as datetime) as ngayxuongnhantem_bb,
                    DATEADD(day, -35, kh.ngayxonghang) as ngayxuongguilayout,
                    DATEADD(day, -28, kh.ngayxonghang) as ngayxacnhanlayout,
                    kh.ngaycotem_baobi,
                    kh.cont20,
                    kh.cont40,
                    kh.cont40hc,
                    kh.contle,
                    cast(null as datetime) as hxnxh,
                    keoContData.ngayxuong_cungcap_chitiet as hccct,
                    cast(null as nvarchar(max)) as bhchs,
                    kh.ngaytao,
                    kh.nguoitao,
                    kh.ngaycapnhat,
                    kh.nguoicapnhat,
                    kh.hoatdong,
                    ROW_NUMBER() OVER (ORDER BY {5} {6}) as RowNum
                FROM @tblKHXH kh
                OUTER APPLY
                (
                    select top 1 dsdh.kiem_final, dsdh.gui_report_khachhang, dsdh.phuntrung_dacbiet,
                        dsdh.khong_phuntrung, dsdh.hangiaohang_po, dsdh.mota as dongghep
                    from c_danhsachdathang dsdh
                    where dsdh.sochungtu = kh.c_danhsachdathang_id
                        and dsdh.md_trangthai_id = 'HIEULUC'
                    order by dsdh.ngaytao desc
                ) piData
                OUTER APPLY
                (
                    select top 1
                        hsct.ngayKeoCont as ngaykeocont_xuathang,
                        hsct.ngayXuong as ngayxuong_cungcap_chitiet
                    from c_donhangchungtu hsct
                    where hsct.c_donhang_id = kh.c_donhang_id
                    order by isnull(hsct.ngaycapnhat, hsct.ngaytao) desc
                ) keoContData
                WHERE 1=1
            )P where RowNum > @start AND RowNum < @end 
        end
        ";

        strsql = string.Format(strsql,
            from,
            to,
            isadmin == true ? "" : "AND kh.nguoitao IN(" + strAccount + ")",
            dateType =="0" ? "ngaygiaohang" : "ngayxonghang",
            filter,
            sidx,
            sord
        );

        //throw new ArgumentNullException(strsql);

        var dtCount = mdbc.GetData(strsql, "@start", 0, "@end", int.MaxValue, "@count", 1);

        int count = int.Parse(dtCount.Rows[0][0].ToString());

        int total_page;

        int start, end;

        if (count > 0)
        {
            total_page = (int)Math.Ceiling(1.0 * count / limit);
        }
        else
        {
            total_page = 0;
        }

        if (page > total_page) page = total_page;
        start = limit * page - limit;
        end = (page * limit) + 1;

        var dt = mdbc.GetData(strsql, "@start", start, "@end", end, "@count", 0);

        int colCount = dt.Columns.Count;
        string xml = "<?xml version=\"1.0\" encoding=\"UTF-8\" ?>";
        xml += "<rows>";
        xml += "<page>" + page + "</page>";
        xml += "<total>" + total_page + "</total>";
        xml += "<records>" + count + "</records>";
        foreach (System.Data.DataRow row in dt.Rows)
        {
            xml += "<row>";
            foreach (System.Data.DataColumn column in dt.Columns)
            {
                if (column.DataType == System.Type.GetType("System.DateTime"))
                {
                    try
                    {
                        xml += string.Format(@"<cell><![CDATA[{0}]]></cell>", ((DateTime)row[column.ColumnName]).ToString("dd/MM/yyyy"));
                    }
                    catch
                    {
                        xml += string.Format(@"<cell><![CDATA[{0}]]></cell>", "");
                    }
                }
                else if (column.DataType == Type.GetType("System.Decimal"))
                {
                    if (row[column.ColumnName] != null)
                        xml += string.Format(@"<cell><![CDATA[{0}]]></cell>", row[column.ColumnName]);
                    else
                        xml += string.Format(@"<cell><![CDATA[{0}]]></cell>", "");
                }
                else
                {
                    xml += string.Format(@"<cell><![CDATA[{0}]]></cell>", row[column.ColumnName]);
                }
            }
            xml += "</row>";
        }
        xml += "</rows>";
        context.Response.Write(xml);
    }

    public bool IsReusable {
        get {
            return false;
        }
    }

}

