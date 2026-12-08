using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;

public static class Public
{
    // Load credentials from IIS/process environment or deployment-only Web.config.
    // Never commit actual Twilio credentials into source control.
    private static string TwilioSetting(string envName, string appSetting)
    {
        var value = Environment.GetEnvironmentVariable(envName);
        if (String.IsNullOrWhiteSpace(value))
            value = System.Configuration.ConfigurationManager.AppSettings[appSetting];
        return value ?? String.Empty;
    }

    public static string accountSid { get { return TwilioSetting("TWILIO_ACCOUNT_SID", "TwilioAccountSid"); } }
    public static string authToken { get { return TwilioSetting("TWILIO_AUTH_TOKEN", "TwilioAuthToken"); } }
    public static string fromTwillo { get { return TwilioSetting("TWILIO_FROM_NUMBER", "TwilioFromNumber"); } }

	public static string imgNotFound_notimg = "images/products/fullsize/notimg.jpg";
    public static string imgNotFound = "images/products/fullsize/default.jpg";
    public static string imgProduct = "images/products/fullsize/";
    public static string imgPattern = "images/products/detai/";
    public static string imgColor = "images/products/mausac/";
    public static string imgWebsite = "images/products/website/";
    public static string imgProducts = ExcuteSignalRStatic.mapPathSignalR("~/" + imgProduct);
    public static string imgPatterns = ExcuteSignalRStatic.mapPathSignalR("~/" + imgPattern);
    public static string imgColors = ExcuteSignalRStatic.mapPathSignalR("~/" + imgColor);
    public static string imgWebsites = ExcuteSignalRStatic.mapPathSignalR("~/" + imgWebsite);
    #region Thong tin Cong Ty
    public static string tenTaiKhoanNo = "CÔNG TY TNHH AN CƠ BÌNH DƯƠNG";
    public static string soTaiKhoanNo = "007.1000.321642";
    public static string diaChiNo = "Số 3B/2, Khu phố 1B, Phường An Phú, Thành phố Hồ Chí Minh";
    public static string nganHangNo = "VCB - CN Tân Bình Dương";
    public static string tenTaiKhoanNoTA = "ANCO COMPANY LIMITED";
    public static string diaChiNoTA = "3B/2, Quarter 1B, An Phu Ward, Ho Chi Minh City, Vietnam";
    public static string diaChiNoTA2 = "3B/2, Quarter 1B, An Phu Ward";
    public static string sdtTaiKhoanNo = "(84-274) 3740 973";
    public static string faxTaiKhoanNo = "(84-274) 3740 621";
    public static string emailTaiKhoanNo = "anco@ancopottery.com";
    public static string masothueNo = "3700318266";
    #endregion Thong tin Cong Ty


    public static string NewId()
    {
        return Guid.NewGuid().ToString().Replace("-", "");
    }

    public static c_dongdonhang DiscountHehangValue(string discount_hehang_value, c_dongdonhang ddonhang, LinqDBDataContext db)
    {
        if (!string.IsNullOrEmpty(discount_hehang_value))
        {
            var nnl = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(discount_hehang_value);
            var sp = db.md_sanphams.Where(s => s.md_sanpham_id == ddonhang.md_sanpham_id).FirstOrDefault();
            if (sp != null)
            {
                string code_cl = db.md_chungloais.Where(s => s.md_chungloai_id == sp.md_chungloai_id).Select(s => s.code_cl).FirstOrDefault();
                string gthh = nnl.Where(s => s["hehang"].ToString() == code_cl).Select(s => s["giatri"].ToString()).FirstOrDefault();
                if (!string.IsNullOrEmpty(gthh))
                {
                    var discount_hh = double.Parse(gthh);
                    ddonhang.discount = discount_hh;

                    if (ddonhang.giachuan == null)
                        ddonhang.giachuan = ddonhang.giafob;

                    //var giafob = (double)ddonhang.giachuan.GetValueOrDefault(0) - ((double)ddonhang.giachuan.GetValueOrDefault(0) * discount_hh / 100);
                    //ddonhang.giafob = decimal.Round((decimal)giafob, 2);
                }
            }
        }
        return ddonhang;
    }

    public static c_dongdonhang TangGiaHehangValue(c_donhang dh, c_dongdonhang ddonhang, LinqDBDataContext db)
    {
        if (!string.IsNullOrEmpty(dh.tanggiahehang_value))
        {
            var nnl = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(dh.tanggiahehang_value);
            var sp = db.md_sanphams.Where(s => s.md_sanpham_id == ddonhang.md_sanpham_id).FirstOrDefault();
            if (sp != null)
            {
                string code_cl = db.md_chungloais.Where(s => s.md_chungloai_id == sp.md_chungloai_id).Select(s => s.code_cl).FirstOrDefault();
                string gthh = nnl.Where(s => s["hehang"].ToString() == code_cl).Select(s => s["giatri"].ToString()).FirstOrDefault();
                if (!string.IsNullOrEmpty(gthh))
                {
                    var discount_hh = decimal.Parse(gthh);
                    ddonhang.tanggia = discount_hh;
                }
            }
        }
        return ddonhang;
    }

    public static bool LaNguoiTao(HttpContext context, string nguoitao, LinqDBDataContext db)
    {
        bool ok = false;
        string manv = context.User.Identity.Name;
        string selAdmin = "select isadmin from nhanvien where manv = @manv";
        bool isadmin = (bool)mdbc.ExecuteScalar(selAdmin, "@manv", manv);
        if (manv == nguoitao)
            ok = true;
        else if (isadmin == true)
            ok = true;
        else
            ok = false;
        return ok;
    }

    public static string DecodeHTML(string text)
    {
        try { text = text.Replace("0ψ0", "<").Replace("1Ψ1", ">"); }
        catch { }
        return text;
    }

    public static string EncodeHTML(string text)
    {
        try { text = text.Replace("<", "0ψ0").Replace(">", "1Ψ1"); }
        catch { }
        return text;
    }

    public static string taoPhieuXK(HttpContext context, string ids)
    {
        var db = new LinqDBDataContext();
        string msg = "";
        string list_docPO = "";
        // String ids = context.Request.Form["p[arrayPhieuXuat]"];
        // string[] s = ids.Replace(" ", "").Split(',');
        string[] s = ids.Replace(" ", "").Split(',');
        string listPN = "'" + ids.Replace(",", "','").Replace(" ", "") + "'";
        // Kiểm tra các đơn hàng đã kết thúc chưa?
        //String sqlStop = "select count(*) from c_donhang dh where dh.md_trangthai_id ='KETTHUC' AND dh.c_donhang_id IN( select distinct c_donhang_id from c_nhapxuat where c_nhapxuat_id IN( " + listPN + " ) )";
        //int countStop = (int)mdbc.ExecuteScalar(sqlStop);
        int countStop = db.c_donhangs.Where(t =>
            t.md_trangthai_id == "KETTHUC" &
            db.c_nhapxuats.Where(tt =>
                s.Contains(tt.c_nhapxuat_id))
            .Select(tt => tt.c_donhang_id)
            .Distinct()
            .Contains(t.c_donhang_id)
        ).Count();

        int countSoanThao = db.c_nhapxuats.Where(t =>
            t.md_trangthai_id == "SOANTHAO" &
            s.Contains(t.c_nhapxuat_id)).Count();

        if (countStop > 0)
        {
            msg = @"Tạo phiếu xuất thất bại! Vì có đơn hàng đã ""Kết Thúc""!";
        }
        else if (countSoanThao > 0)
        {
            msg = @"Tạo phiếu xuất thất bại! Vì có phiếu nhập kho đang ""Soạn Thảo""!";
        }
        else
        {
            string sql = @"select COUNT( distinct md_doitackinhdoanh_id) from c_donhang where c_donhang_id 
                in(select distinct c_donhang_id from c_nhapxuat where c_nhapxuat_id in (" + listPN + "))";
            int check = (int)mdbc.ExecuteScalar(sql);

            if (check == 1)
            {
                string sql_dt = @"select distinct md_doitackinhdoanh_id from c_donhang where c_donhang_id 
                                in(select distinct c_donhang_id from c_nhapxuat where c_nhapxuat_id in (" + listPN + "))";
                string doitackinhdoanh_id = (string)mdbc.ExecuteScalar(sql_dt);

                string sql_doc_dh = "select sochungtu from c_donhang where c_donhang_id in(select distinct c_donhang_id from c_nhapxuat where c_nhapxuat_id in (" + listPN + "))";
                DataTable tbl_doc_PO = mdbc.GetData(sql_doc_dh);
                foreach (DataRow item in tbl_doc_PO.Rows)
                {
                    list_docPO += item[0].ToString() + ", ";
                }

                var chico1phieunhap = s.Length == 1;
                c_nhapxuat obj = new c_nhapxuat();
                obj.c_nhapxuat_id = Security.EncodeMd5Hash(DateTime.Now.ToString());
                obj.cr_invoice = false;
                obj.md_doitackinhdoanh_id = doitackinhdoanh_id;
                obj.sophieunx = list_docPO.Substring(0, list_docPO.Length - 2);
                obj.md_kho_id = (string)mdbc.ExecuteScalar("SELECT TOP 1 md_kho_id FROM md_kho");
                obj.md_loaichungtu_id = "XK";
                obj.md_trangthai_id = Helper.SOANTHAO;
                obj.ngay_giaonhan = DateTime.Now;
                obj.ngay_phieu = DateTime.Now;
                obj.hoatdong = true;
                obj.ngaytao = DateTime.Now;
                obj.ngaycapnhat = DateTime.Now;
                obj.nguoitao = UserUtils.getUser(context);
                obj.nguoicapnhat = UserUtils.getUser(context);
                if (chico1phieunhap)
                {
                    var nk = db.c_nhapxuats.Where(p => p.c_nhapxuat_id == s[0]).FirstOrDefault();
                    if (nk != null)
                    {
                        obj.container = nk.container;
                        obj.soseal = nk.soseal;
                        obj.loaicont = nk.loaicont;
                        obj.tare = nk.tare;
                        obj.mg = nk.mg;
                        obj.vgm = nk.vgm;
                    }
                }
                var chungtu = db.md_sochungtus.Single(ct => ct.tiento.Equals("XK"));
                obj.sophieu = chungtu.tiento + "/" + chungtu.so_duocgan + "/" + chungtu.hauto;

                // danh sách bảng tạm dòng xuất
                var listDongXuat = new List<c_dongnhapxuat>();
                int line = 10;
                

                for (int i = 0; i < s.Length; i++)
                {
                    var dongNhap = from dn in db.c_dongnhapxuats
                                   where dn.c_nhapxuat_id.Equals(s[i])
                                   select new
                                   {
                                       dn.c_dongdonhang_id,
                                       dn.c_dongnhapxuat_id,
                                       dn.c_dongdsdh_id,
                                       dn.md_donvitinh_id,
                                       dn.md_sanpham_id,
                                       dn.mota,
                                       dn.mota_tiengviet,
                                       dn.slthuc_nhapxuat,
                                       dn.slphai_nhapxuat,
                                       dn.sl_dathang
                                   };

                    foreach (var item in dongNhap)
                    {
                        var dongXuat = new c_dongnhapxuat();
                        var dongDH = db.c_dongdonhangs.Single(ddh => ddh.c_dongdonhang_id.Equals(item.c_dongdonhang_id));
                        var dh = db.c_donhangs.Where(t => t.c_donhang_id == dongDH.c_donhang_id).FirstOrDefault();

                        dongXuat.c_dongnhapxuat_id = Security.EncodeMd5Hash(DateTime.Now.ToString() + item.c_dongnhapxuat_id);
                        dongXuat.c_nhapxuat_id = obj.c_nhapxuat_id;
                        dongXuat.c_dongdonhang_id = dongDH.c_dongdonhang_id;
                        dongXuat.dongnhapxuat_ref = item.c_dongnhapxuat_id;
                        dongXuat.dongia = UserUtils.getGiaHopDongPO(dh, dongDH);
                        dongXuat.c_dongdsdh_id = item.c_dongdsdh_id;
                        dongXuat.hoatdong = true;
                        dongXuat.md_donvitinh_id = item.md_donvitinh_id;
                        dongXuat.md_sanpham_id = item.md_sanpham_id;
                        dongXuat.mota = item.mota;
                        dongXuat.mota_tiengviet = item.mota_tiengviet;
                        dongXuat.slthuc_nhapxuat = item.slthuc_nhapxuat;
                        dongXuat.slphai_nhapxuat = item.slthuc_nhapxuat;
                        dongXuat.sl_dathang = item.sl_dathang;
                        dongXuat.line = line;
                        dongXuat.ngaytao = DateTime.Now;
                        dongXuat.nguoitao = UserUtils.getUser(context);
                        dongXuat.ngaycapnhat = DateTime.Now;
                        dongXuat.nguoicapnhat = UserUtils.getUser(context);

                        listDongXuat.Add(dongXuat);
                        line += 10;
                    }
                }



                // Thêm  nhập xuất
                db.c_nhapxuats.InsertOnSubmit(obj);
                db.SubmitChanges();

                // Thêm dòng nhập xuất từ danh sách tạm
                //db.c_dongnhapxuats.InsertAllOnSubmit(listAddDongXuat);
                for (int i = 0; i < listDongXuat.Count; i++)
                {
                    int count__ = (
                                   from ll in db.c_dongnhapxuats
                                   where ll.md_sanpham_id.Equals(listDongXuat[i].md_sanpham_id)
                                   && ll.c_nhapxuat_id.Equals(listDongXuat[i].c_nhapxuat_id)
                                   && ll.dongia.Equals(listDongXuat[i].dongia)
                                   && ll.c_dongdonhang_id.Equals(listDongXuat[i].c_dongdonhang_id)
                                   && ll.c_dongnhapxuat_id.Equals(listDongXuat[i].c_dongnhapxuat_id)
                                   select new { ll.c_dongnhapxuat_id }
                                   ).Count();
                    if (count__ == 0)
                    {
                        db.c_dongnhapxuats.InsertOnSubmit(listDongXuat[i]);
                        db.SubmitChanges();
                    }
                    else
                    {
                        c_dongnhapxuat dnx = db.c_dongnhapxuats.FirstOrDefault(
                                    p => p.md_sanpham_id.Equals(listDongXuat[i].md_sanpham_id)
                                    && p.c_nhapxuat_id.Equals(listDongXuat[i].c_nhapxuat_id)
                                    && p.dongia.Equals(listDongXuat[i].dongia)
                                    && p.c_dongdonhang_id.Equals(listDongXuat[i].c_dongdonhang_id)
                                    && p.c_dongnhapxuat_id.Equals(listDongXuat[i].c_dongnhapxuat_id)
                                );
                        dnx.slthuc_nhapxuat += listDongXuat[i].slthuc_nhapxuat;
                        dnx.slphai_nhapxuat += listDongXuat[i].slphai_nhapxuat;
                        db.SubmitChanges();
                    }
                }



                //string getsct = db.c_nhapxuats.Single(xk=>xk.c_nhapxuat_id.Equals(obj.c_nhapxuat_id)).sophieu;
                msg = "Tạo phiếu xuất thành công! Số PX: " + obj.sophieu;
            }
            else
            {
                msg = "Không thể tạo phiếu xuất từ các phiếu nhập không cùng 1 khách hàng!";
            }
        }
        return msg;
    }

    public static string getPhieuC(LinqDBDataContext db)
    {
        string sphieu_id = "6075512b0ec3145bc86241ab1d7f510b", sphieu = "", tiento = "T"; // table hotro
        hotro ht = null;
        ht = db.hotros.Where(s => s.c_chitietthuchi_id == sphieu_id).FirstOrDefault();
        md_sochungtu sochungtu = db.md_sochungtus.Single(s => s.tiento == tiento);
        if (ht != null)
        {
            if (ht.ngaymoinhat.Value.Year == DateTime.Now.Year)
            {
                if (ht.ngaymoinhat.Value.Month != DateTime.Now.Month)
                {
                    sochungtu.so_duocgan = 1;
                }
                sphieu = sochungtu.so_duocgan + sochungtu.tiento + "/" + sochungtu.hauto;
                sochungtu.so_duocgan = sochungtu.so_duocgan + sochungtu.buocnhay;
            }
            else
            {
                sphieu = sochungtu.so_duocgan + sochungtu.tiento + "/" + sochungtu.hauto;
                sochungtu.so_duocgan = sochungtu.so_duocgan + sochungtu.buocnhay;
            }
        }
        else
        {
            sphieu = sochungtu.so_duocgan + sochungtu.tiento + "/" + sochungtu.hauto;
            sochungtu.so_duocgan = sochungtu.so_duocgan + sochungtu.buocnhay;
        }

        return sphieu;
    }

    public static string add_CTPT(
        LinqDBDataContext db, 
        HttpContext context, 
        string istiencoc,
        string c_thuchi_id,
        c_thuchi thuchi,
        string tk_no,
        string tk_co,
        string sotien,
        string diengiai,
        string c_donhang_id,
        string c_packinginvoice_id,
        string loaithanhtoan,
        string kt_tienve_phanbo_id
        )
    {
        string msg = "";
        string sphieu_id = "6075512b0ec3145bc86241ab1d7f510b", sphieu = "", tiento = "T"; // table hotro
        hotro ht = null;
        ht = db.hotros.Where(s => s.c_chitietthuchi_id == sphieu_id).FirstOrDefault();
        md_sochungtu sochungtu = db.md_sochungtus.Single(s => s.tiento == tiento);
        if (ht != null)
        {
            if (ht.ngaymoinhat.Value.Year == DateTime.Now.Year)
            {
                if (ht.ngaymoinhat.Value.Month != DateTime.Now.Month)
                {
                    sochungtu.so_duocgan = 1;
                }
                sphieu = sochungtu.so_duocgan + sochungtu.tiento + "/" + sochungtu.hauto;
                sochungtu.so_duocgan = sochungtu.so_duocgan + sochungtu.buocnhay;
            }
            else
            {
                sphieu = sochungtu.so_duocgan + sochungtu.tiento + "/" + sochungtu.hauto;
                sochungtu.so_duocgan = sochungtu.so_duocgan + sochungtu.buocnhay;
            }
        }
        else
        {
            sphieu = sochungtu.so_duocgan + sochungtu.tiento + "/" + sochungtu.hauto;
            sochungtu.so_duocgan = sochungtu.so_duocgan + sochungtu.buocnhay;
        }
        string tc = istiencoc.removeAllSpaceOrTrimText(false).ToLower();
        bool isdatcoc = tc == "on" | tc == "true";

        if(thuchi == null)
            thuchi = db.c_thuchis.FirstOrDefault(c => c.c_thuchi_id == c_thuchi_id);

        if (thuchi.md_trangthai_id == Helper.SOANTHAO)
        {
            var mnu = new c_chitietthuchi
            {
                c_chitietthuchi_id = Helper.getNewId(),
                c_thuchi_id = c_thuchi_id,
                so_c = sphieu,
                tk_no = tk_no.ToNullableInt(),
                tk_co = tk_co.ToNullableInt(),
                sotien = sotien.ToNullableDecimal(),
                quydoi = thuchi.tygia.Value * sotien.ToNullableDecimal(),
                diengiai = diengiai,
                c_donhang_id = c_donhang_id,
                c_packinginvoice_id = c_packinginvoice_id,
                isdatcoc = isdatcoc,
                loaiphieu = loaithanhtoan,
                kt_tienve_phanbo_id = kt_tienve_phanbo_id,
                //mota = context.Request.Form["mota"],
                hoatdong = true,
                ngaytao = DateTime.Now,
                ngaycapnhat = DateTime.Now,
                nguoitao = UserUtils.getUser(context),
                nguoicapnhat = UserUtils.getUser(context)
            };
            db.c_chitietthuchis.InsertOnSubmit(mnu);

            ht = db.hotros.Where(s => s.c_chitietthuchi_id == sphieu_id).FirstOrDefault();
            if (ht == null)
            {
                ht = new hotro();
                ht.hotro_id = Helper.getNewId();
                ht.c_chitietthuchi_id = sphieu_id;
                ht.ngaymoinhat = DateTime.Now;
                ht.hoatdong = true;
                ht.ngaytao = DateTime.Now;
                ht.ngaycapnhat = DateTime.Now;
                ht.nguoitao = UserUtils.getUser(context);
                ht.nguoicapnhat = UserUtils.getUser(context);
                db.hotros.InsertOnSubmit(ht);
            }
            else
            {
                ht.ngaymoinhat = DateTime.Now;
                ht.hoatdong = true;
                ht.nguoicapnhat = UserUtils.getUser(context);
                ht.ngaycapnhat = DateTime.Now;
            }

            db.SubmitChanges();
        }
        else
        {
            msg = "Không thể thêm chi tiết khi phiếu thu đã hiệu lực!";
        }

        return msg;
    }

    public static Dictionary<string, object> convertCmToInch(string mota, List<string> masterSize, string tenKT)
    {
        if (tenKT == "inch")
        {
            var tyle = 0.3937;
            var posSize = mota.LastIndexOf("- Size ");
            string motaKT = mota.Substring(posSize + 6).Trim();
            motaKT = motaKT.Remove(motaKT.Length - 5);
            var lstSize = motaKT.Split(new string[] { "H/" }, StringSplitOptions.None).ToList();

            string motaInch = mota.Substring(0, posSize + 7);
            for (var i = 0; i < lstSize.Count; i++)
            {
                var row = lstSize[i];
                var arr = row.Split('x');
                for (var iR = 0; iR < arr.Length; iR++)
                {
                    try
                    {
                        var iRinch = double.Parse(arr[iR]) * tyle;
                        motaInch += iRinch.ToString("#.0") + "x";
                    }
                    catch
                    {
                        throw new ArgumentNullException("Err: " + arr[iR]);
                    }
                }
                motaInch = motaInch.Remove(motaInch.Length - 1) + "H/ ";
            }

            masterSize[0] = (double.Parse(masterSize[0]) * tyle).ToString("#.00");
            masterSize[1] = (double.Parse(masterSize[1]) * tyle).ToString("#.00");
            masterSize[2] = (double.Parse(masterSize[2]) * tyle).ToString("#.00");

            motaInch = motaInch.Remove(motaInch.Length - 2);
            mota = string.Format(@"{0}({1})", motaInch, tenKT);
        }

        return new Dictionary<string, object>
        {
            { "mota", mota },
            { "masterSize", masterSize }
        };
    }

    public static Dictionary<string, object> convertKgToPound(string weight, string NWmaster, string GWmaster, string tenTL)
    {
        if (tenTL == "pound")
        {
            var tyle = 0.4535;
            weight = (double.Parse(weight) / tyle).ToString("#.00");
            NWmaster = (double.Parse(NWmaster) / tyle).ToString("#.00");
            GWmaster = (double.Parse(GWmaster) / tyle).ToString("#.00");
        }

        return new Dictionary<string, object>
        {
            { "weight", weight },
            { "NWmaster", NWmaster },
            { "GWmaster", GWmaster }
        };
    }

    public static string ketThucTienVe(LinqDBDataContext db, string tvid)
    {
        var cttvs = db.kt_tienve_phanbos.Where(s => s.kt_tienve_id == tvid).OrderByDescending(s => s.ngaytao).ToList();
        var motas = new List<string>();
        foreach (var cttv in cttvs)
        {
            if (cttv.loaihd == "IN")
            {
                motas.Add($@"Thanh toán INV: {cttv.sctlienquan} = {cttv.sotien.DropTrailingZeros()}");
            }
            else if (cttv.loaihd == "PO")
            {
                motas.Add($@"Tiền cọc cho số PO: {cttv.sctlienquan} = {cttv.sotien.DropTrailingZeros()}");
            }
            else if (cttv.loaihd == "CK")
            {
                motas.Add($@"Chi tiền cho INV: {cttv.sctlienquan} = {cttv.sotien.DropTrailingZeros()}");
            }
        }
        if (motas.Count > 0)
            return "\n\n" + string.Join("\n", motas);
        else
            return "";
    }

    public static string triggerDonHang(LinqDBDataContext db, c_donhang dh, string c_donhang_id = "", bool update = false)
    {
        string msg = "";
        try
        {
            decimal totalQuantity = 0, totalSalary = 0, totalCbm = 0, totalCbf = 0;
            decimal phicong = 0, phitru = 0;

            if(dh == null)
                dh = db.c_donhangs.FirstOrDefault(d => d.c_donhang_id.Equals(c_donhang_id));
            
            if (dh != null)
            {
                var ddh = from c in db.c_dongdonhangs where c.c_donhang_id.Equals(dh.c_donhang_id) select c;
                var phiDH = db.c_phidonhangs.Where(phi => phi.c_donhang_id.Equals(dh.c_donhang_id)
                    && !phi.daphanbo.GetValueOrDefault(false));

                totalQuantity = ddh.Sum(p => p.soluong).GetValueOrDefault(0);
                phicong = phiDH.Where(p => p.phitang.Equals(true)).ToList().Sum(s => s.phi.GetValueOrDefault(0));
                phitru = phiDH.Where(p => p.phitang.Equals(false)).ToList().Sum(s => s.phi.GetValueOrDefault(0));

                if (dh.phanbodiscount.GetValueOrDefault(false))
                {
                    totalSalary = ddh.ToList().Sum(p => p.soluong.GetValueOrDefault(0) * UserUtils.getGiaHopDongPO(dh, p, 2, true)).DecRound(2);
                }
                else
                {
                    if (dh.discount > 0)
                    {
                        totalSalary = ddh.ToList().Sum(p => p.soluong.GetValueOrDefault(0) * UserUtils.getGiaHopDongPO(dh, p, 2, false)).DecRound(2);
                        decimal discountVal = (totalSalary * dh.discount.Value / 100).DecRound(2);
                        totalSalary = totalSalary - discountVal;
                    }
                    else
                    {
                        var ddhs = ddh.Select(s => new { cl = s.code_cl, dc = s.discount ?? 0, st = (s.soluong ?? 0) * (s.giahopdong ?? 0) }).ToList();
                        var ddh2s = ddhs
                                .GroupBy(s => new { s.cl, s.dc })
                                .Select(s => new { s.Key.cl, s.Key.dc, st = s.Sum(t => t.st) })
                                .ToList();

                        totalSalary = 0;
                        foreach (var ddh2 in ddh2s)
                        {
                            totalSalary += ddh2.st - Math.Round(ddh2.st * (decimal)ddh2.dc / 100, 2, MidpointRounding.AwayFromZero);
                        }
                    }
                }

                decimal hscbf = decimal.Parse("35.31466672");
                totalSalary = totalSalary + phicong - phitru;
                totalCbm = Math.Round(ddh.ToList().Sum(s => s.v2.GetValueOrDefault(0)), 3, MidpointRounding.AwayFromZero);
                totalCbf = Math.Round(totalCbm * hscbf, MidpointRounding.AwayFromZero);
                if (update)
                {
                    dh.amount = totalSalary;
                    dh.totalcbm = totalCbm;
                    dh.totalcbf = totalCbf;
                    db.SubmitChanges();
                }

                msg = string.Format("Đơn hàng:{0}, CBM:{1:#,##0.000}, Amount:{2:#,##0.00}, Quantity:{3:#,##0}, Đặt cọc: {4:#,##0.00}", dh.sochungtu, totalCbm, totalSalary, totalQuantity, dh.datcoc.GetValueOrDefault(0));
            }
            else
            {
                msg = "Đơn hàng này đã bị xóa, hãy thử làm mới dữ liệu.";
            }
        }
        catch (Exception e)
        {
            msg = e.Message;
        }

        return msg;
    }

    public static List<nhanvien> layTruongBoPhan(LinqDBDataContext db, string tenbp)
    {
        var tbps = (from a in db.nhanviens
                    join b in db.vaitros on a.mavt equals b.mavt
                    join c in db.vaitro2s on a.vaitro2_id equals c.vaitro2_id
                    where b.tenvt == tenbp && c.ma_vt2 == Helper.MACV_TruongBoPhan
                    orderby a.manv
                    select a).ToList();

        return tbps;
    }

    public static string getLoaiCont(string loaicont, bool gapdoidaunhay = false)
    {
        switch (loaicont)
        {
            case "CONT20":
                loaicont = "1x20'";
                break;
            case "CONT40":
                loaicont = "1x40DC";
                break;
            case "40HC":
                loaicont = "1x40hc'";
                break;
            case "LE":
                loaicont = "1xLCL'";
                break;
            case "CONT45":
                loaicont = "1x45'";
                break;
            default:
                loaicont = "";
                break;
        }

        if (gapdoidaunhay)
            loaicont = loaicont.Replace("'", "''");
        return loaicont;
    }
}
