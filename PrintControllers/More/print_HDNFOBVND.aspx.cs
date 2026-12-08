using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class PrintControllers_More_print_HDNFOBVND : System.Web.UI.Page
{
    public string logo = "", sothapphan = "", inPDF = "";
    public InfoPrint infoPrint = PrintAnco2.GetInfoPrint();
    public HttpContext context = HttpContext.Current;
    protected void Page_Load(object sender, EventArgs e)
    {
        var context = HttpContext.Current;
        sothapphan = PrintAnco2.GetDecimal(context.Request.QueryString["stp"], 1);

        var maXuong = context.Request.QueryString["maXuong"];
        string nameTemp = "(KT) Hóa đơn nhập FOB - VND.xls";
        string nameRpt = "Hóa đơn nhập FOB - VND";
        string sql = CreateSql(context);

        inPDF = "2";
        var task = new System.Threading.Tasks.Task(() =>
        {
            viewReport(sql);
        });

        PrintAnco2.exportDataWithType(task, sql, inPDF, nameTemp, nameRpt, ReportViewer1, true);
    }

    public void viewReport(String SqlQuery)
    {
        decimal tongtien = 0, philamhang = 0, giamgia = 0, tienthue = 0;
        var tbl = ((DataSet)ReportViewer1.Report.DataSource).Tables[0];
        foreach (DataRow row in tbl.Rows)
        {
            row["ten_sanpham"] = AncoPrintProductHelper.BuildInvoiceDescription(row);
            tongtien += (decimal)row["thanhtien"];
            philamhang = (decimal)row["philamhang"];
            giamgia = (decimal)row["giamgia"];
            tienthue = (decimal)row["tienthue"];
            //var tongtien = (decimal)row["tongtien"];
            //row["tongtien_bangchu"] = MoneyToWord.ConvertMoneyToTextVND(tongtien);
        }

        var tuongduongVND = tongtien + philamhang - giamgia;
        tbl.Rows[0]["tuongduongVND"] = tuongduongVND;
        tbl.Rows[0]["tongtien"] = tuongduongVND + tienthue;
        tbl.Rows[0]["tongtien_bangchu"] = MoneyToWord.ConvertMoneyToTextVND(tuongduongVND + tienthue);
    }

    public string CreateSql(HttpContext context)
    {
        string id = context.Request.QueryString["id"];
        var ids = id.Split(',');
        string sql = string.Format(@"
            select 
	            hd.tiento + '/' + hd.sophieu as sophieu,
	            hd.ma_khachhang,
	            hd.ten_khachhang,
	            hd.diachi_khachhang,
	            hd.email_khachhang,
                hd.daidien_khachhang,
                hd.sotaikhoan_khachhang,
                hd.masothue_khachhang,
	            ct.ma_sanpham,
	            ct.ten_sanpham,
                cn.ten_tv as chucnang_tv,
                cl.tv_ngan as chungloai_tv,
                pk.tv_ngan as phukien_tv,
	            ct.ten_dvt,
	            ct.soluong,
	            round(ct.dongia * hd.tygia, -2) as dongia,
	            round(ct.dongia * hd.tygia, -2) * ct.soluong as thanhtien,
	            hd.thue_vat,
	            round(hd.tienthue, -2) as tienthue,
	            round(hd.tuongduongVND, -2) as tuongduongVND,
	            hd.hinhthucthanhtoan,
	            hd.tygia,
	            hd.tuongduongUSD,
	            hd.ngayhoadon,
	            hd.mauso,
	            hd.kyhieu,
	            hd.sohoadon,
	            hd.ngayphathanh,
	            hd.so_inv,
	            hd.sotokhai_inv,
                round(hd.tuongduongVND, -2) + round(hd.tienthue, -2) as tongtien,
	            '' as tongtien_bangchu,
                nh.thongtin as taikhoan_thanhtoan,
                '' as ghichu,
                round(isnull(hd.giamgia, 0) * hd.tygia, -2) as giamgia,
	            round(isnull(hd.philamhang, 0) * hd.tygia, -2) as philamhang
            from c_hoadon hd
                left join c_hoadon_ct ct on hd.c_hoadon_id = ct.c_hoadon_id
                left join md_sanpham sp on sp.md_sanpham_id = ct.md_sanpham_id
                left join md_chucnang cn on cn.md_chucnang_id = sp.md_chucnang_id
                left join md_chungloai cl on cl.md_chungloai_id = sp.md_chungloai_id
                left join md_phukien pk on pk.md_phukien_id = sp.md_phukien_id
                left join md_nganhang nh on nh.md_nganhang_id = hd.nganhang
            where hd.c_hoadon_id in ('{0}')
            order by ct.ma_sanpham
		"
        , string.Join("','", ids)
        );

        //throw new ArgumentNullException(sql);
        return sql;
    }
}