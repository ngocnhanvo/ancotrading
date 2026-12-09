<%@ WebHandler Language="C#" Class="TaoPackingListController" %>

using System;
using System.Web;
using System.Collections.Generic;
using System.Linq;
using System.Data;

public class TaoPackingListController : IHttpHandler
{
    LinqDBDataContext db = new LinqDBDataContext();

    public void ProcessRequest(HttpContext context)
    {
        try
        {
            String arrayPhieuXuat = context.Request.Form["p[arrayPhieuXuat]"].ToString();
            String txtNgayLap = context.Request.Form["p[txtNgayLap]"];
            var selTheoSCT = context.Request.Form["p[selTheoSCT]"] == "1";
            String selNoiDen = context.Request.Form["p[txtNoiDen]"];
            String txtDienGiaiCongThem = context.Request.Form["p[txtDienGiaiCongThem]"];
            String txtGiaTriCongThem = context.Request.Form["p[txtGiaTriCongThem]"];
            String txtDienGiaiTruLai = context.Request.Form["p[txtDienGiaiTruLai]"];
            String txtGiaTriTruLai = context.Request.Form["p[txtGiaTriTruLai]"];
            String txtNgayVanDon = context.Request.Form["p[txtNgayVanDon]"];
            String phieuxuatkho = "'" + arrayPhieuXuat.Replace(",", "','").Replace(" ", "") + "'";
            String txtSoTau = context.Request.Form["p[txtSoTau]"];
            String txtSCT_giucho = context.Request.Form["p[txtSCT_giucho]"];
            decimal totaldiscount = 0;
            decimal totalnet = 0;

            var lst = new List<c_dongpklinv>();
            var lstHD = new List<c_hoadon_ct>();
            String getAllLine = String.Format("SELECT (select c_donhang_id from c_dongdonhang where c_dongdonhang_id = dnx.c_dongdonhang_id) as c_donhang_id, nx.md_doitackinhdoanh_id, dnx.* " +
                " FROM c_nhapxuat nx, c_dongnhapxuat dnx " +
                " WHERE nx.c_nhapxuat_id = dnx.c_nhapxuat_id AND dnx.c_nhapxuat_id IN({0}) ", phieuxuatkho);

            int sothutu = 10;
            DataTable dt = mdbc.GetData(getAllLine);
            String c_dongdonhang_id = dt.Rows[0]["c_dongdonhang_id"].ToString();
            String c_donhang_id = db.c_dongdonhangs.FirstOrDefault(ddh => ddh.c_dongdonhang_id.Equals(c_dongdonhang_id)).c_donhang_id;
            var donhangM = db.c_donhangs.FirstOrDefault(dh => dh.c_donhang_id.Equals(c_donhang_id));
            String md_cangbien_id = donhangM.md_cangbien_id;
            String md_doitackinhdoanh_id = donhangM.md_doitackinhdoanh_id;
            var dtkd = db.md_doitackinhdoanhs.Where(s => s.md_doitackinhdoanh_id == md_doitackinhdoanh_id).FirstOrDefault();

            String txtSoInvoice = "";
            if (selTheoSCT)
                txtSoInvoice = jqGridHelper.Utils.taoChungTuXuatKho(dtkd, db, txtSCT_giucho);
            else
            {
                txtSoInvoice = context.Request.Form["p[txtSoInvoice]"].removeAllSpaceOrTrimText(true);
                if (txtSoInvoice.Length <= 0)
                {
                    throw new Exception("Phải điền số Invoice");
                }

                var inv = db.c_packinginvoices.Where(s => s.so_inv == txtSoInvoice).FirstOrDefault();
                if (inv != null)
                {
                    throw new Exception("Số Invoice đã được sử dụng trước đó");
                }
            }

            var cangbien = db.md_cangbiens.Where(s => s.md_cangbien_id == md_cangbien_id).FirstOrDefault();
            c_donhang_spd spd = null;
            var p = new c_packinginvoice();
            var hsct = db.c_donhangchungtus.Where(s => s.c_donhang_id == donhangM.c_donhang_id).FirstOrDefault();
            if (hsct != null)
            {
                if (string.IsNullOrWhiteSpace(hsct.dongghep))
                {
                    p.etd2 = hsct.ngayETD;
                    spd = db.c_donhang_spds.Where(s => s.c_donhang_id == hsct.c_donhang_id).FirstOrDefault();
                }
                else
                {
                    var dhut = db.c_donhangs.Where(s => s.sochungtu == hsct.dongghep).FirstOrDefault();
                    if (dhut != null)
                    {
                        hsct = db.c_donhangchungtus.Where(s => s.c_donhang_id == dhut.c_donhang_id).FirstOrDefault();
                        if (hsct != null)
                        {
                            p.etd2 = hsct.ngayETD;
                            spd = db.c_donhang_spds.Where(s => s.c_donhang_id == hsct.c_donhang_id).FirstOrDefault();
                        }
                    }
                }
            }

            p.c_packinginvoice_id = Helper.getNewId();
            if (spd != null)
            {
                p.POD = spd.POD;
                p.Forwarder = spd.Forwarder;
            }
            p.POL = cangbien == null ? "" : cangbien.ten_cangbien;
            p.so_pkl = txtSoInvoice;
            p.so_inv = p.so_pkl;
            p.soinv_theochuan = selTheoSCT;
            p.ngaylap = txtNgayLap.ToNullableDate();
            p.etd = txtNgayVanDon.ToNullableDate();
            p.noiden = selNoiDen;
            p.mv = txtSoTau;

            p.diengiai_cong = txtDienGiaiCongThem;
            p.diengiai_tru = txtDienGiaiTruLai;
            p.giatri_cong = decimal.Parse(txtGiaTriCongThem);
            p.giatri_tru = decimal.Parse(txtGiaTriTruLai);
            p.md_trangthai_id = Helper.SOANTHAO;
            p.thanhtoanxong = false;
            p.discount = UserUtils.getDiscountgPO(donhangM, null);
            p.totaldis = totalnet * p.discount / 100;
            p.ngay_phaitt = DateTime.Now;

            p.nguoitao = UserUtils.getUser(context);
            p.nguoicapnhat = UserUtils.getUser(context);
            p.ngaytao = DateTime.Now;
            p.ngaycapnhat = DateTime.Now;
            p.hoatdong = true;
            p.noidi = md_cangbien_id;

            var hoadon = new c_hoadon();
            hoadon.c_hoadon_id = Helper.getNewId();
            hoadon.sophieu = jqGridHelper.Utils.taoChungTuHoaDon(db);
            hoadon.c_packinginvoice_id = p.c_packinginvoice_id;
            hoadon.sotokhai_inv = "";
            hoadon.so_inv = p.so_inv;
            hoadon.md_doitackinhdoanh_id = donhangM.md_doitackinhdoanh_id;
            hoadon.ma_khachhang = dtkd == null ? "" : dtkd.ma_dtkd;
            hoadon.ten_khachhang = dtkd == null ? "" : dtkd.ten_dtkd;
            hoadon.diachi_khachhang = dtkd == null ? "" : dtkd.diachi;
            //hoadon.email_khachhang = dtkd == null ? "" : dtkd.email;
            hoadon.daidien_khachhang = dtkd == null ? "" : dtkd.daidien;
            hoadon.sotaikhoan_khachhang = dtkd == null ? "" : dtkd.so_taikhoan;
            hoadon.masothue_khachhang = dtkd == null ? "" : dtkd.masothue;
            hoadon.thue_vat = 0;
            hoadon.tienthue = 0;
            hoadon.hinhthucthanhtoan = "CK/TM";
            hoadon.tygia = 23060;
            hoadon.ngayhoadon = p.ngay_motokhai;
            hoadon.ngayphathanh = p.ngay_motokhai;
            hoadon.nguoitao = p.nguoitao;
            hoadon.nguoicapnhat = p.nguoicapnhat;
            hoadon.ngaytao = DateTime.Now;
            hoadon.ngaycapnhat = DateTime.Now;
            hoadon.hoatdong = true;
            hoadon.md_trangthai_id = Helper.SOANTHAO;

            var lstHH = new List<Dictionary<string, object>>();
            var lstDHs = new List<c_donhang>();
            foreach (DataRow item in dt.Rows)
            {
                String c_dongnhapxuat_id = item["c_dongnhapxuat_id"].ToString();
                c_dongpklinv line = new c_dongpklinv();
                c_dongnhapxuat dongnx = db.c_dongnhapxuats.Single(dnx => dnx.c_dongnhapxuat_id.Equals(c_dongnhapxuat_id));
                var nx = db.c_nhapxuats.Single(dnx => dnx.c_nhapxuat_id.Equals(dongnx.c_nhapxuat_id));
                var dongdonhang = db.c_dongdonhangs.Single(ddh => ddh.c_dongdonhang_id.Equals(item["c_dongdonhang_id"]));
                var donhang = db.c_donhangs.Single(dh => dh.c_donhang_id.Equals(dongdonhang.c_donhang_id));
                string c_danhsachdathang_id = db.c_dongdsdhs.Where(s => s.c_dongdsdh_id == dongnx.c_dongdsdh_id).Select(s => s.c_danhsachdathang_id).FirstOrDefault();
                if (lstDHs.Where(s => s.c_donhang_id == donhang.c_donhang_id).Count() <= 0)
                    lstDHs.Add(donhang);
                line.c_dongpklinv_id = Security.EncodeMd5Hash(DateTime.Now.ToString("yyyyMMddhhmmss") + item["c_dongnhapxuat_id"].ToString());
                line.c_packinginvoice_id = p.c_packinginvoice_id;
                line.c_donhang_id = dongdonhang.c_donhang_id;
                line.c_dongnhapxuat_id = item["c_dongnhapxuat_id"].ToString();
                line.md_doitackinhdoanh_id = donhang.md_doitackinhdoanh_id;
                p.md_doitackinhdoanh_id = donhang.md_doitackinhdoanh_id;
                line.md_sanpham_id = item["md_sanpham_id"].ToString();
                line.mota_tienganh = dongdonhang.mota_tienganh;
                line.mota_tiengviet = dongdonhang.mota_tiengviet;
                line.ma_sanpham_khach = dongdonhang.ma_sanpham_khach;
                line.soluong = decimal.Parse(item["slthuc_nhapxuat"].ToString());
                line.gia = dongnx.dongia;

                line.thanhtien = dongnx.slthuc_nhapxuat * dongnx.dongia;

                //discountHH += (double)line.thanhtien.GetValueOrDefault(0) * discountHH_DH / 100;

                var discountPO = UserUtils.getDiscountgPO(donhang, null, 0);
                var discountHH_DH = (double)UserUtils.getDiscountgPO(donhang, dongdonhang, 1);

                lstHH.Add(new Dictionary<string, object>() {
                    { "code_cl", dongdonhang.code_cl },
                    { "po", dongdonhang.c_donhang_id },
                    { "discount_hehang", donhang.discount_hehang.GetValueOrDefault(false) },
                    { "thanhtien", line.thanhtien  },
                    { "discountHH", discountHH_DH },
                    { "discountPO", discountPO },
                    { "containerSeal", nx.container + "/" + nx.soseal }
                });

                line.nhacungungid = dongdonhang.nhacungungid;
                line.v2 = dongdonhang.v2;
                line.soluong_ddh = dongdonhang.soluong;
                line.c_nhapxuat_id = dongnx.c_nhapxuat_id;
                line.c_danhsachdathang_id = c_danhsachdathang_id;


                //totaldiscount += Math.Round((line.thanhtien.Value * discountPO) / 100, 2);
                totalnet += line.thanhtien.Value;

                line.line = sothutu;
                line.nguoitao = UserUtils.getUser(context);
                line.nguoicapnhat = UserUtils.getUser(context);
                line.ngaytao = DateTime.Now;
                line.ngaycapnhat = DateTime.Now;
                line.hoatdong = true;
                lst.Add(line);

                var sp = db.md_sanphams.Where(s => s.md_sanpham_id == line.md_sanpham_id).FirstOrDefault();
                var chucnang = db.md_chucnangs.Where(s => s.md_chucnang_id == sp.md_chucnang_id).FirstOrDefault();
                var chungloai = db.md_chungloais.Where(s => s.md_chungloai_id == sp.md_chungloai_id).FirstOrDefault();
                var phukien = db.md_phukiens.Where(s => s.md_phukien_id == sp.md_phukien_id).FirstOrDefault();
                var dvt = db.md_donvitinhsanphams.Where(s => s.md_donvitinhsanpham_id == sp.md_donvitinhsanpham_id).FirstOrDefault();
                var dongHoaDon = new c_hoadon_ct();
                dongHoaDon.c_hoadon_ct_id = Helper.getNewId();
                dongHoaDon.c_hoadon_id = hoadon.c_hoadon_id;
                dongHoaDon.sothutu = sothutu;
                dongHoaDon.md_sanpham_id = line.md_sanpham_id;
                dongHoaDon.ma_sanpham = sp.ma_sanpham;
                dongHoaDon.ten_sanpham = AncoPrintProductHelper.BuildInvoiceDescription(
                    chucnang == null ? "" : chucnang.ten_tv,
                    chungloai == null ? "" : chungloai.tv_ngan,
                    phukien == null ? "" : phukien.tv_ngan);
                dongHoaDon.soluong = line.soluong;
                dongHoaDon.dongia = line.gia;
                dongHoaDon.thanhtien = dongHoaDon.dongia * dongHoaDon.soluong;
                var bocai = sp.ma_sanpham.Substring(9, 2);
                if (dvt.ma_edi == "set")
                {
                    var ten_bo = db.md_bos.Where(s => s.ma_bo == bocai & s.ten_bo != null).Select(s => s.ten_bo).FirstOrDefault();
                    dongHoaDon.ten_dvt = ten_bo;
                }
                else
                    dongHoaDon.ten_dvt = "Cái";

                lstHD.Add(dongHoaDon);

                sothutu += 10;
            }

			p.tiendatcocPO = 0;
			p.tiendatcoc = 0;
            var dhids = lstDHs.Select(s => s.c_donhang_id).ToList();
            var dongpkls = db.c_dongpklinvs.Where(s => dhids.Contains(s.c_donhang_id)).Select(s => s.c_donhang_id).ToList();
            lstDHs = lstDHs.Where(s => !dongpkls.Contains(s.c_donhang_id)).ToList();
            if (lstDHs.Count > 0)
            {
                p.tiendatcocPO = lstDHs.Select(s => s.datcoc.GetValueOrDefault(0)).Sum();
                // p.tiendatcoc = p.tiendatcocPO; // Giữ tiền cọc INV bằng 0 khi tạo; ghi nhận khi hiệu lực từ phân bổ PO.
            }

            //tao comudity tren packing-list/invoice
            string com_tv = "";
            string com_ta = "";
            string sql = @"select tv_ngan, ta_ngan
                        from md_chungloai where md_chungloai_id
                        in(
	                        select distinct ms.md_chungloai_id
	                        from c_dongnhapxuat cnx, md_sanpham ms 
	                        where ms.md_sanpham_id = cnx.md_sanpham_id and 
		                        c_nhapxuat_id in (" + phieuxuatkho + ")" +
                            ")order by code_cl";
            DataTable com = mdbc.GetData(sql);
            foreach (DataRow item in com.Rows)
            {
                com_tv += item[0].ToString() + ", ";
                com_ta += item[1].ToString() + ", ";
            }

            p.commodityvn = com_tv.Length > 1 ? com_tv.Substring(0, com_tv.Length - 2) : "";
            p.commodity = com_ta.Length > 1 ? com_ta.Substring(0, com_ta.Length - 2) : "";

            // tinh cac khoan phi phat sinh tren cac don hang
            decimal phi_tang = 0;
            decimal phi_giam = 0;
            string diendai_phitang = "";
            string diendai_phigiam = "";
            int check_phidh = 0;
            string sql_getdh = "select distinct c_donhang_id from (" + getAllLine + ") as tmp";
            DataTable dt_dh = mdbc.GetData(sql_getdh);
            string donhang_id = "";
            string consignee = "";
            foreach (DataRow rdh in dt_dh.Rows)
            {
                check_phidh = (int)mdbc.ExecuteScalar("select count(*) as count from c_dongpklinv where c_donhang_id ='" + rdh["c_donhang_id"].ToString() + "'");
                if (check_phidh == 0)
                {
                    phi_tang += ((decimal)mdbc.ExecuteScalar("select coalesce(sum(phi), 0) from c_phidonhang where phitang = 1 and isnull(daphanbo, 0) = 0 and c_donhang_id ='" + rdh["c_donhang_id"] + "'"));
                    phi_giam += ((decimal)mdbc.ExecuteScalar("select coalesce(sum(phi), 0) from c_phidonhang where phitang = 0 and isnull(daphanbo, 0) = 0 and c_donhang_id ='" + rdh["c_donhang_id"] + "'"));
                    diendai_phitang += ((string)mdbc.ExecuteScalar("select top(1) mota from c_phidonhang where c_donhang_id ='" + rdh["c_donhang_id"] + "' and phitang = 1 and isnull(daphanbo, 0) = 0"));
                    diendai_phigiam += ((string)mdbc.ExecuteScalar("select top(1) mota from c_phidonhang where c_donhang_id ='" + rdh["c_donhang_id"] + "' and phitang = 0 and isnull(daphanbo, 0) = 0"));
                }
                donhang_id = rdh["c_donhang_id"].ToString();
                string getConsignee = string.Format("select isnull('|| ' + isnull(mota,''), '') from c_donhang where c_donhang_id ='{0}'", rdh["c_donhang_id"]);
                consignee += (string)mdbc.ExecuteScalar(getConsignee);
            }
            p.consignee = consignee.Substring(2, consignee.Length - 2);
            p.giatricong_po = phi_tang;
            p.giatritru_po = phi_giam;
            p.diengiaicong_po = diendai_phitang;
            p.diengiaitru_po = diendai_phigiam;

            var lstHHStr = lstHH.Where(s => (bool)s["discount_hehang"]).Select(s => new
            {
                hh = s["code_cl"].ToString(),
                po = s["po"].ToString(),
                containerSeal = s["containerSeal"].ToString()
            }).Distinct();

            var lstPOStr = lstHH.Where(s => !(bool)s["discount_hehang"]).Select(
                s => new
                {
                    po = s["po"].ToString(),
                    containerSeal = s["containerSeal"].ToString()
                }
            ).Distinct();

            foreach (var hhPO in lstHHStr)
            {
                var rowHHs = lstHH.Where(s => s["code_cl"].ToString() == hhPO.hh & s["po"].ToString() == hhPO.po & s["containerSeal"].ToString() == hhPO.containerSeal);
                var tt = rowHHs.Sum(s => double.Parse(s["thanhtien"].ToString()));
                var discount = rowHHs.Select(s => double.Parse(s["discountHH"].ToString())).FirstOrDefault();
                totaldiscount = totaldiscount + (decimal)Math.Round(tt * discount / 100, 2);
            }

            foreach (var po in lstPOStr)
            {
                var rowHHs = lstHH.Where(s => s["po"].ToString() == po.po & s["containerSeal"].ToString() == po.containerSeal);
                var tt = rowHHs.Sum(s => double.Parse(s["thanhtien"].ToString()));
                var discount = rowHHs.Select(s => double.Parse(s["discountPO"].ToString())).FirstOrDefault();
                totaldiscount = totaldiscount + (decimal)Math.Round(tt * discount / 100, 2);
            }

            //totaldiscount = totaldiscount + (decimal)discountHH;
            p.totaldis = totaldiscount;
            p.totalnet = totalnet;
            p.totalgross = p.totalnet - p.totaldis + (p.giatri_cong + p.giatricong_po) - (p.giatri_tru + p.giatritru_po);

            //tinh hoa hong phai tra khi tao invoice
            string sql_hhdh = "select coalesce(hoahong, 0) from c_donhang where c_donhang_id = '" + donhang_id + "'";
            decimal phantramhh = (decimal)mdbc.ExecuteScalar(sql_hhdh);
            p.hoahongphaitra = Math.Round((p.totalgross.Value * phantramhh) / 100, 2);
            p.phantramhoahong = phantramhh;
            p.hoahongdatra = 0;

            hoadon.tuongduongUSD = p.totalgross.GetValueOrDefault(0);
            hoadon.tuongduongVND = p.totalgross.GetValueOrDefault(0) * hoadon.tygia.GetValueOrDefault(0);
            hoadon.giamgia = p.totaldis.GetValueOrDefault(0) + p.giatri_tru.GetValueOrDefault(0) + p.giatritru_po.GetValueOrDefault(0);
            hoadon.philamhang = p.handling_fee.GetValueOrDefault(0) + p.giatri_cong.GetValueOrDefault(0) + p.giatricong_po.GetValueOrDefault(0);
            hoadon.phicong = p.giatri_cong;
            hoadon.phitru = p.giatri_tru;

            try
            {
                int check = (from inv in db.c_packinginvoices
                             where inv.so_inv.Equals(txtSoInvoice)
                             select new { inv.so_inv }).Count();
                if (check == 0)
                {
                    db.c_dongpklinvs.InsertAllOnSubmit(lst);
                    db.c_packinginvoices.InsertOnSubmit(p);
                    db.c_hoadon_cts.InsertAllOnSubmit(lstHD);
                    db.c_hoadons.InsertOnSubmit(hoadon);
                    db.SubmitChanges();

                    var pk = db.c_packinginvoices.FirstOrDefault(pkl => pkl.c_packinginvoice_id.Equals(p.c_packinginvoice_id));
                    pk.hoatdong = true;
                    db.SubmitChanges();

                    context.Response.Write("Tạo " + txtSoInvoice + " thành công.!");
                }
                else
                {
                    context.Response.Write("Số Packing List/Invoice đã tồn tại trong chương trình.!");
                }
            }
            catch (Exception ex)
            {
                context.Response.Write(ex.Message);
            }
        }
        catch (Exception ex)
        {
            context.Response.Write(ex.Message);
        }
    }




    public bool IsReusable
    {
        get
        {
            return false;
        }
    }

}