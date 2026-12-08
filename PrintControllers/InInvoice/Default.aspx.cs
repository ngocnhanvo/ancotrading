using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.UI.WebControls;
using System.IO;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.SS.Util;
using System.Data;

public partial class PrintControllers_InInvoice_Default : System.Web.UI.Page
{
    protected void Page_Load(object sender, EventArgs e)
    {
        //try
        //{
        String c_pkivn_id = Request.QueryString["c_packinglist_id"];
        String select = String.Format(@"select cpk.so_pkl, cpk.etd, dt.ten_dtkd, dt.diachi, dt.tel, dt.fax,
		                                            cpk.mv, cb.ten_cangbien, cpk.noiden, cpk.blno, cpk.commodity, diengiaicong_po, giatricong_po, diengiaitru_po, giatritru_po, cpk.ngaytao
                                            from c_packinginvoice cpk, md_doitackinhdoanh dt, md_cangbien cb
                                            where cpk.noidi = cb.md_cangbien_id
	                                            and cpk.md_doitackinhdoanh_id = dt.md_doitackinhdoanh_id
	                                            and cpk.c_packinginvoice_id ='" + c_pkivn_id + "'"); //c_pkivn_id

        DataTable dt = mdbc.GetData(select);

        String selChungTuDH = $@"
            select top (1) 
                dh.sochungtu, 
                dh.ngaylap, 
                dh.customer_order_no, 
                ngh.thongtin, 
                pmt.ma_paymentterm, 
                pmt.ten_paymentterm, 
                spd.Consignee, 
                dh.payer,
                cb.ten_cangbien,
                spd.POD
            from 
                c_donhang dh
                left join c_dongpklinv dpkl on dh.c_donhang_id = dpkl.c_donhang_id
                left join md_paymentterm pmt on pmt.md_paymentterm_id = dh.md_paymentterm_id
                left join md_nganhang ngh on ngh.md_nganhang_id = dh.md_nganhang_id
                left join md_cangbien cb on cb.md_cangbien_id = dh.md_cangbien_id
                outer apply (select top 1 Consignee, Forwarder, POD from c_donhang_spd where c_donhang_id = dh.c_donhang_id and trangthai = 'DAGUI' order by ngaytao desc) spd
            where 
                1=1
                AND dpkl.c_packinginvoice_id = N'{c_pkivn_id}'
            order by 
                dh.ngaytao asc
        ";

        DataTable dtChungTuDH = mdbc.GetData(selChungTuDH);
        string chungTuDH = dtChungTuDH.Rows[0][0].ToString();
        var ngayLapDH = (dtChungTuDH.Rows[0][1] as DateTime?).Value;
        string customerNo = dtChungTuDH.Rows[0][2].ToString();
        string nganhang = dtChungTuDH.Rows[0][3].ToString();
        string ma_paymentterm = dtChungTuDH.Rows[0][4].ToString();
        string paymentterm = dtChungTuDH.Rows[0][5].ToString();
        string Consignee = dtChungTuDH.Rows[0][6].ToString();
        string payer = dtChungTuDH.Rows[0][7].ToString();
        string from = dtChungTuDH.Rows[0][8].ToString();
        string to = dtChungTuDH.Rows[0][9].ToString();


        String selDonHang = String.Format(@"select 
                                        distinct dh.sochungtu 
                                   from 
                                        c_donhang dh, c_dongpklinv dpkl
                                   where
                                        dpkl.c_donhang_id = dh.c_donhang_id
                                        AND dpkl.c_packinginvoice_id = N'{0}'", c_pkivn_id);
        DataTable dtChungTuDonHang = mdbc.GetData(selDonHang);
        String chungTuDonHang = "";

        foreach (DataRow item in dtChungTuDonHang.Rows)
        {
            chungTuDonHang += String.Format(", {0}", item[0].ToString());
        }

        chungTuDonHang = chungTuDonHang.Substring(2);

        if (dt.Rows.Count != 0)
        {
            HSSFWorkbook hssfworkbook = this.CreateWorkBookPO(dt, paymentterm, nganhang, chungTuDonHang, from, to, customerNo);
            String saveAsFileName = String.Format("Invoice-{0}.xls", DateTime.Now);
            this.SaveFile(hssfworkbook, saveAsFileName);
        }
        else
        {
            Response.Write("<h3>PackingList/Invoice không có dữ liệu</h3>");
        }
        //}
        //catch (Exception ex)
        //{
        //Response.Write(String.Format("<h3>Quá trình chiếc xuất xảy ra lỗi {0}</h3>", ex.Message));
        //}
    }

    public HSSFWorkbook CreateWorkBookPO(DataTable dt, String paymentterm, String nganhang, String chungtudonhang, string from, string to, string customerNo)
    {
        LinqDBDataContext db = new LinqDBDataContext();
        String c_pkivn_id = Request.QueryString["c_packinglist_id"];
        var pdkInvoice = db.c_packinginvoices.Single(inv => inv.c_packinginvoice_id.Equals(c_pkivn_id));
        var lstPO = new List<int>();
        var lstDVTs = new List<string>();
        HSSFWorkbook hssfworkbook = new HSSFWorkbook();
        ISheet s1 = hssfworkbook.CreateSheet("Sheet1");

        IFont font12 = hssfworkbook.CreateFont();
        font12.FontHeightInPoints = 12;

        IFont font12Bold = hssfworkbook.CreateFont();
        font12Bold.FontHeightInPoints = 12;
        font12Bold.Boldweight = (short)NPOI.SS.UserModel.FontBoldWeight.Bold;

        IFont font16Bold = hssfworkbook.CreateFont();
        font16Bold.FontHeightInPoints = 16;
        font16Bold.Boldweight = (short)NPOI.SS.UserModel.FontBoldWeight.Bold;

        IFont font12BoldItalic = hssfworkbook.CreateFont();
        font12BoldItalic.FontHeightInPoints = 12;
        font12BoldItalic.Boldweight = (short)NPOI.SS.UserModel.FontBoldWeight.Bold;
        font12BoldItalic.IsItalic = true;

        IFont font22Bold = hssfworkbook.CreateFont();
        font22Bold.FontHeightInPoints = 22;
        font22Bold.Boldweight = (short)NPOI.SS.UserModel.FontBoldWeight.Bold;

        IFont font14Bold = hssfworkbook.CreateFont();
        font14Bold.FontHeightInPoints = 13;
        font14Bold.Boldweight = (short)NPOI.SS.UserModel.FontBoldWeight.Bold;

        IFont font18Bold = hssfworkbook.CreateFont();
        font18Bold.FontHeightInPoints = 18;
        font18Bold.Boldweight = (short)NPOI.SS.UserModel.FontBoldWeight.Bold;

        // Cell Style 
        ICellStyle styleCenter18Bold = hssfworkbook.CreateCellStyle();
        styleCenter18Bold.SetFont(font18Bold);
        styleCenter18Bold.VerticalAlignment = VerticalAlignment.Top;
        styleCenter18Bold.Alignment = HorizontalAlignment.Center;
        styleCenter18Bold.WrapText = true;

        ICellStyle styleTop14Bold = hssfworkbook.CreateCellStyle();
        styleTop14Bold.SetFont(font14Bold);
        styleTop14Bold.VerticalAlignment = VerticalAlignment.Top;
        styleTop14Bold.WrapText = true;

        ICellStyle styleCenter22Bold = hssfworkbook.CreateCellStyle();
        styleCenter22Bold.SetFont(font22Bold);
        styleCenter22Bold.VerticalAlignment = VerticalAlignment.Top;
        styleCenter22Bold.Alignment = HorizontalAlignment.Center;
        styleCenter22Bold.WrapText = true;

        ICellStyle styleCenter12Bold = hssfworkbook.CreateCellStyle();
        styleCenter12Bold.SetFont(font12Bold);
        styleCenter12Bold.VerticalAlignment = VerticalAlignment.Top;
        styleCenter12Bold.Alignment = HorizontalAlignment.Center;
        styleCenter12Bold.WrapText = true;

        ICellStyle styleCenter16Bold = hssfworkbook.CreateCellStyle();
        styleCenter16Bold.SetFont(font16Bold);
        styleCenter16Bold.VerticalAlignment = VerticalAlignment.Top;
        styleCenter16Bold.Alignment = HorizontalAlignment.Center;
        styleCenter16Bold.WrapText = true;

        ICellStyle styleRight12Bold = hssfworkbook.CreateCellStyle();
        styleRight12Bold.SetFont(font12Bold);
        styleRight12Bold.VerticalAlignment = VerticalAlignment.Top;
        styleRight12Bold.Alignment = HorizontalAlignment.Right;
        styleRight12Bold.WrapText = true;

        ICellStyle styleCenterBorder12Bold = hssfworkbook.CreateCellStyle();
        styleCenterBorder12Bold.SetFont(font12Bold);
        styleCenterBorder12Bold.VerticalAlignment = VerticalAlignment.Top;
        styleCenterBorder12Bold.Alignment = HorizontalAlignment.Center;
        styleCenterBorder12Bold.WrapText = true;
        styleCenterBorder12Bold.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
        styleCenterBorder12Bold.BorderTop = NPOI.SS.UserModel.BorderStyle.Thin;
        styleCenterBorder12Bold.BorderRight = NPOI.SS.UserModel.BorderStyle.Thin;
        styleCenterBorder12Bold.BorderLeft = NPOI.SS.UserModel.BorderStyle.Thin;

        ICellStyle styleBorder12Bold = hssfworkbook.CreateCellStyle();
        styleBorder12Bold.SetFont(font12Bold);
        styleBorder12Bold.VerticalAlignment = VerticalAlignment.Top;
        styleBorder12Bold.WrapText = true;
        styleBorder12Bold.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
        styleBorder12Bold.BorderTop = NPOI.SS.UserModel.BorderStyle.Thin;
        styleBorder12Bold.BorderRight = NPOI.SS.UserModel.BorderStyle.Thin;
        styleBorder12Bold.BorderLeft = NPOI.SS.UserModel.BorderStyle.Thin;

        ICellStyle styleBorder12Bold_noWrap = hssfworkbook.CreateCellStyle();
        styleBorder12Bold_noWrap.SetFont(font12Bold);
        styleBorder12Bold_noWrap.VerticalAlignment = VerticalAlignment.Top;
        styleBorder12Bold_noWrap.WrapText = false;
        styleBorder12Bold_noWrap.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
        styleBorder12Bold_noWrap.BorderTop = NPOI.SS.UserModel.BorderStyle.Thin;
        styleBorder12Bold_noWrap.BorderRight = NPOI.SS.UserModel.BorderStyle.Thin;
        styleBorder12Bold_noWrap.BorderLeft = NPOI.SS.UserModel.BorderStyle.Thin;

        ICellStyle styleCenterBorderBottom12 = hssfworkbook.CreateCellStyle();
        styleCenterBorderBottom12.SetFont(font12);
        styleCenterBorderBottom12.VerticalAlignment = VerticalAlignment.Top;
        styleCenterBorderBottom12.Alignment = HorizontalAlignment.Center;
        styleCenterBorderBottom12.WrapText = true;
        styleCenterBorderBottom12.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;

        ICellStyle style12BoldItalic = hssfworkbook.CreateCellStyle();
        style12BoldItalic.SetFont(font12BoldItalic);
        style12BoldItalic.VerticalAlignment = VerticalAlignment.Top;
        style12BoldItalic.WrapText = true;

        ICellStyle styleCenter12 = hssfworkbook.CreateCellStyle();
        styleCenter12.SetFont(font12);
        styleCenter12.VerticalAlignment = VerticalAlignment.Top;
        styleCenter12.Alignment = HorizontalAlignment.Center;
        styleCenter12.WrapText = true;

        ICellStyle style12 = hssfworkbook.CreateCellStyle();
        style12.SetFont(font12);
        style12.VerticalAlignment = VerticalAlignment.Top;
        style12.WrapText = true;

        ICellStyle style12_nowrap = hssfworkbook.CreateCellStyle();
        style12_nowrap.SetFont(font12);
        style12_nowrap.VerticalAlignment = VerticalAlignment.Top;
        style12_nowrap.WrapText = false;

        ICellStyle style12Bold = hssfworkbook.CreateCellStyle();
        style12Bold.SetFont(font12Bold);
        style12Bold.VerticalAlignment = VerticalAlignment.Top;
        style12Bold.WrapText = true;

        ICellStyle style12TopBold = hssfworkbook.CreateCellStyle();
        style12TopBold.SetFont(font12Bold);
        style12TopBold.VerticalAlignment = VerticalAlignment.Top;
        style12TopBold.WrapText = true;

        ICellStyle style12Top = hssfworkbook.CreateCellStyle();
        style12Top.SetFont(font12);
        style12Top.VerticalAlignment = VerticalAlignment.Top;
        style12Top.WrapText = true;

        ICellStyle styleBorder12 = hssfworkbook.CreateCellStyle();
        styleBorder12.SetFont(font12);
        styleBorder12.VerticalAlignment = VerticalAlignment.Top;
        styleBorder12.WrapText = true;
        styleBorder12.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
        styleBorder12.BorderTop = NPOI.SS.UserModel.BorderStyle.Thin;
        styleBorder12.BorderRight = NPOI.SS.UserModel.BorderStyle.Thin;
        styleBorder12.BorderLeft = NPOI.SS.UserModel.BorderStyle.Thin;

        ICellStyle styleBorderCenter12 = hssfworkbook.CreateCellStyle();
        styleBorderCenter12.SetFont(font12);
        styleBorderCenter12.VerticalAlignment = VerticalAlignment.Top;
        styleBorderCenter12.Alignment = HorizontalAlignment.Center;
        styleBorderCenter12.WrapText = true;
        styleBorderCenter12.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
        styleBorderCenter12.BorderTop = NPOI.SS.UserModel.BorderStyle.Thin;
        styleBorderCenter12.BorderRight = NPOI.SS.UserModel.BorderStyle.Thin;
        styleBorderCenter12.BorderLeft = NPOI.SS.UserModel.BorderStyle.Thin;

        ICellStyle styleNumber0Border12 = hssfworkbook.CreateCellStyle();
        styleNumber0Border12.DataFormat = NPOIUtils.GetDataFormat(hssfworkbook, "#,#0");
        styleNumber0Border12.SetFont(font12);
        styleNumber0Border12.VerticalAlignment = VerticalAlignment.Top;
        styleNumber0Border12.Alignment = HorizontalAlignment.Right;
        styleNumber0Border12.WrapText = true;
        styleNumber0Border12.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
        styleNumber0Border12.BorderTop = NPOI.SS.UserModel.BorderStyle.Thin;
        styleNumber0Border12.BorderRight = NPOI.SS.UserModel.BorderStyle.Thin;
        styleNumber0Border12.BorderLeft = NPOI.SS.UserModel.BorderStyle.Thin;


        ICellStyle styleNumber0i0Border12 = hssfworkbook.CreateCellStyle();
        styleNumber0i0Border12.DataFormat = NPOIUtils.GetDataFormat(hssfworkbook, "#,#0.0");
        styleNumber0i0Border12.SetFont(font12);
        styleNumber0i0Border12.VerticalAlignment = VerticalAlignment.Top;
        styleNumber0i0Border12.Alignment = HorizontalAlignment.Right;
        styleNumber0i0Border12.WrapText = true;
        styleNumber0i0Border12.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
        styleNumber0i0Border12.BorderTop = NPOI.SS.UserModel.BorderStyle.Thin;
        styleNumber0i0Border12.BorderRight = NPOI.SS.UserModel.BorderStyle.Thin;
        styleNumber0i0Border12.BorderLeft = NPOI.SS.UserModel.BorderStyle.Thin;


        ICellStyle styleNumber0i00Border12 = hssfworkbook.CreateCellStyle();
        styleNumber0i00Border12.DataFormat = NPOIUtils.GetDataFormat(hssfworkbook, "#,#0.00");
        styleNumber0i00Border12.SetFont(font12);
        styleNumber0i00Border12.VerticalAlignment = VerticalAlignment.Top;
        styleNumber0i00Border12.Alignment = HorizontalAlignment.Right;
        styleNumber0i00Border12.WrapText = true;
        styleNumber0i00Border12.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
        styleNumber0i00Border12.BorderTop = NPOI.SS.UserModel.BorderStyle.Thin;
        styleNumber0i00Border12.BorderRight = NPOI.SS.UserModel.BorderStyle.Thin;
        styleNumber0i00Border12.BorderLeft = NPOI.SS.UserModel.BorderStyle.Thin;


        ICellStyle styleNumber0i000Border12 = hssfworkbook.CreateCellStyle();
        styleNumber0i000Border12.DataFormat = NPOIUtils.GetDataFormat(hssfworkbook, "#,#0.000");
        styleNumber0i000Border12.SetFont(font12);
        styleNumber0i000Border12.VerticalAlignment = VerticalAlignment.Top;
        styleNumber0i000Border12.Alignment = HorizontalAlignment.Right;
        styleNumber0i000Border12.WrapText = true;
        styleNumber0i000Border12.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
        styleNumber0i000Border12.BorderTop = NPOI.SS.UserModel.BorderStyle.Thin;
        styleNumber0i000Border12.BorderRight = NPOI.SS.UserModel.BorderStyle.Thin;
        styleNumber0i000Border12.BorderLeft = NPOI.SS.UserModel.BorderStyle.Thin;



        ICellStyle styleNumber012 = hssfworkbook.CreateCellStyle();
        styleNumber012.DataFormat = NPOIUtils.GetDataFormat(hssfworkbook, "#,#0");
        styleNumber012.SetFont(font12);
        styleNumber012.VerticalAlignment = VerticalAlignment.Top;
        styleNumber012.Alignment = HorizontalAlignment.Right;
        styleNumber012.WrapText = true;


        ICellStyle styleNumber0i012 = hssfworkbook.CreateCellStyle();
        styleNumber0i012.DataFormat = NPOIUtils.GetDataFormat(hssfworkbook, "#,#0.0");
        styleNumber0i012.SetFont(font12);
        styleNumber0i012.VerticalAlignment = VerticalAlignment.Top;
        styleNumber0i012.Alignment = HorizontalAlignment.Right;
        styleNumber0i012.WrapText = true;


        ICellStyle styleNumber0i0012 = hssfworkbook.CreateCellStyle();
        styleNumber0i0012.DataFormat = NPOIUtils.GetDataFormat(hssfworkbook, "#,#0.00");
        styleNumber0i0012.SetFont(font12);
        styleNumber0i0012.VerticalAlignment = VerticalAlignment.Top;
        styleNumber0i0012.Alignment = HorizontalAlignment.Right;
        styleNumber0i0012.WrapText = true;

        ICellStyle styleNumber0i00012 = hssfworkbook.CreateCellStyle();
        styleNumber0i00012.DataFormat = NPOIUtils.GetDataFormat(hssfworkbook, "#,#0.000");
        styleNumber0i00012.SetFont(font12);
        styleNumber0i00012.VerticalAlignment = VerticalAlignment.Top;
        styleNumber0i00012.Alignment = HorizontalAlignment.Right;
        styleNumber0i00012.WrapText = true;


        ICellStyle styleNumber012Bold = hssfworkbook.CreateCellStyle();
        styleNumber012Bold.DataFormat = NPOIUtils.GetDataFormat(hssfworkbook, "#,#0");
        styleNumber012Bold.SetFont(font12Bold);
        styleNumber012Bold.VerticalAlignment = VerticalAlignment.Top;
        styleNumber012Bold.Alignment = HorizontalAlignment.Right;
        styleNumber012Bold.WrapText = true;


        ICellStyle styleNumber0i012Bold = hssfworkbook.CreateCellStyle();
        styleNumber0i012Bold.DataFormat = NPOIUtils.GetDataFormat(hssfworkbook, "#,#0.0");
        styleNumber0i012Bold.SetFont(font12Bold);
        styleNumber0i012Bold.VerticalAlignment = VerticalAlignment.Top;
        styleNumber0i012Bold.Alignment = HorizontalAlignment.Right;
        styleNumber0i012Bold.WrapText = true;


        ICellStyle styleNumber0i0012Bold = hssfworkbook.CreateCellStyle();
        styleNumber0i0012Bold.DataFormat = NPOIUtils.GetDataFormat(hssfworkbook, "#,#0.00");
        styleNumber0i0012Bold.SetFont(font12Bold);
        styleNumber0i0012Bold.VerticalAlignment = VerticalAlignment.Top;
        styleNumber0i0012Bold.Alignment = HorizontalAlignment.Right;
        styleNumber0i0012Bold.WrapText = true;

        ICellStyle styleNumber0i00012Bold = hssfworkbook.CreateCellStyle();
        styleNumber0i00012Bold.DataFormat = NPOIUtils.GetDataFormat(hssfworkbook, "#,#0.000");
        styleNumber0i00012Bold.SetFont(font12Bold);
        styleNumber0i00012Bold.VerticalAlignment = VerticalAlignment.Top;
        styleNumber0i00012Bold.Alignment = HorizontalAlignment.Right;
        styleNumber0i00012Bold.WrapText = true;


        s1.SetMargin(MarginType.RightMargin, (double)0.5);
        s1.SetMargin(MarginType.TopMargin, (double)0.6);
        s1.SetMargin(MarginType.LeftMargin, (double)0.4);
        s1.SetMargin(MarginType.BottomMargin, (double)0.3);
        s1.FitToPage = true;

        IPrintSetup print = s1.PrintSetup;
        print.PaperSize = (short)PaperSize.A4;
        print.Scale = (short)80;
        print.FitWidth = (short)1;
        print.FitHeight = (short)0;

        s1.SetColumnWidth(0, 5000);
        s1.SetColumnWidth(1, 3500);
        s1.SetColumnWidth(2, 10000);
        s1.SetColumnWidth(3, 3000);
        s1.SetColumnWidth(4, 3000);
        s1.SetColumnWidth(5, 3800);
        s1.SetColumnWidth(6, 4000);
        s1.SetColumnWidth(8, 0);
        s1.SetColumnWidth(11, 0);

        int rowVNN = 0;
        s1.CreateRow(rowVNN).CreateCell(0).SetCellValue("ANCO COMPANY LIMITED");
        s1.GetRow(rowVNN).GetCell(0).CellStyle = styleCenter18Bold;
        s1.AddMergedRegion(new CellRangeAddress(rowVNN, rowVNN, 0, 6));
        s1.GetRow(rowVNN).HeightInPoints = 30;
        rowVNN++;

        s1.CreateRow(rowVNN).CreateCell(0).SetCellValue(Public.diaChiNoTA);
        s1.GetRow(rowVNN).GetCell(0).CellStyle = styleCenter12;
        s1.AddMergedRegion(new CellRangeAddress(rowVNN, rowVNN, 0, 6));
        s1.GetRow(rowVNN).HeightInPoints = 22;
        rowVNN++;

        s1.CreateRow(rowVNN).CreateCell(0).SetCellValue("Tel.: (84-274) 3740 973   Fax:  (84-274) 3740 621  Email: anco@ancopottery.com");
        s1.GetRow(rowVNN).GetCell(0).CellStyle = styleCenterBorderBottom12;
        s1.GetRow(rowVNN).CreateCell(1).CellStyle = styleCenterBorderBottom12;
        s1.GetRow(rowVNN).CreateCell(2).CellStyle = styleCenterBorderBottom12;
        s1.GetRow(rowVNN).CreateCell(3).CellStyle = styleCenterBorderBottom12;
        s1.GetRow(rowVNN).CreateCell(4).CellStyle = styleCenterBorderBottom12;
        s1.GetRow(rowVNN).CreateCell(5).CellStyle = styleCenterBorderBottom12;
        s1.GetRow(rowVNN).CreateCell(6).CellStyle = styleCenterBorderBottom12;
        s1.AddMergedRegion(new CellRangeAddress(rowVNN, rowVNN, 0, 6));
        s1.GetRow(rowVNN).HeightInPoints = 22;
        rowVNN++;

        s1.CreateRow(rowVNN).CreateCell(0).SetCellValue("COMMERCIAL INVOICE");
        s1.GetRow(rowVNN).GetCell(0).CellStyle = styleCenter18Bold;
        s1.AddMergedRegion(new CellRangeAddress(rowVNN, rowVNN, 0, 6));
        s1.GetRow(rowVNN).HeightInPoints = 30;
        rowVNN++;

        s1.CreateRow(rowVNN).CreateCell(3).SetCellValue("No.:");
        s1.GetRow(rowVNN).GetCell(3).CellStyle = style12Bold;
        s1.GetRow(rowVNN).CreateCell(4).SetCellValue(dt.Rows[0]["so_pkl"].ToString());
        s1.GetRow(rowVNN).GetCell(4).CellStyle = style12Bold;
        s1.AddMergedRegion(new CellRangeAddress(rowVNN, rowVNN, 4, 6));
        s1.GetRow(rowVNN).HeightInPoints = 22;
        rowVNN++;

        s1.CreateRow(rowVNN).CreateCell(3).SetCellValue("Date:");
        s1.GetRow(rowVNN).GetCell(3).CellStyle = style12Bold;
        s1.GetRow(rowVNN).CreateCell(4).SetCellValue(DateTime.Parse(dt.Rows[0]["ngaytao"].ToString()).ToString("dd-MMM-yyyy"));
        s1.GetRow(rowVNN).GetCell(4).CellStyle = style12Bold;
        s1.AddMergedRegion(new CellRangeAddress(rowVNN, rowVNN, 4, 6));
        s1.GetRow(rowVNN).HeightInPoints = 22;
        rowVNN++;




        string dc_kh = dt.Rows[0]["ten_dtkd"].ToString()
            + "\nAddress: " + dt.Rows[0]["diachi"].ToString();
            //+ "\nTel: " + dt.Rows[0]["tel"].ToString()
            //+ "\nFax: " + dt.Rows[0]["fax"].ToString();

        s1.CreateRow(rowVNN).CreateCell(0).SetCellValue("For the account & risk of the buyer:");
        s1.GetRow(rowVNN).GetCell(0).CellStyle = style12;

        s1.GetRow(rowVNN).CreateCell(2).SetCellValue(dc_kh);
        s1.GetRow(rowVNN).GetCell(2).CellStyle = styleTop14Bold;

        s1.AddMergedRegion(new CellRangeAddress(rowVNN, rowVNN, 2, 6));
        s1.GetRow(rowVNN).HeightInPoints = 95;

        rowVNN++;




        //s1.CreateRow(rowVNN).CreateCell(0).SetCellValue("For the account & risk of the buyer:");
        //s1.GetRow(rowVNN).GetCell(0).CellStyle = style12;
        //s1.AddMergedRegion(new CellRangeAddress(rowVNN, rowVNN, 0, 6));
        //s1.GetRow(rowVNN).HeightInPoints = 22;

        //rowVNN++;
        //rowVNN++;
        //string dc_kh = "";
        //dc_kh = dt.Rows[0]["ten_dtkd"].ToString() + " \nAddress:" + dt.Rows[0]["diachi"].ToString() + "\nTel:" + dt.Rows[0]["tel"].ToString() + "\nFax:" + dt.Rows[0]["fax"].ToString();
        //HSSFRichTextString rich = new HSSFRichTextString(dc_kh);
        //s1.CreateRow(rowVNN).CreateCell(2).SetCellValue(rich);
        //s1.GetRow(rowVNN).GetCell(2).CellStyle = styleTop14Bold;
        //s1.GetRow(rowVNN).HeightInPoints = 95;
        //s1.AddMergedRegion(new CellRangeAddress(rowVNN, rowVNN, 2, 6));
        //s1.CreateRow(rowVNN).CreateCell(0).SetCellValue("M/V:");
        //s1.GetRow(rowVNN).GetCell(0).CellStyle = style12;
        //s1.GetRow(rowVNN).CreateCell(2).SetCellValue(dt.Rows[0]["mv"].ToString());
        //s1.GetRow(rowVNN).GetCell(2).CellStyle = style12_nowrap;
        //s1.GetRow(rowVNN).HeightInPoints = 22;
        //rowVNN++;





        //rowVNN++;
        //rowVNN++;

        //string dc_kh = "";
        //dc_kh = dt.Rows[0]["ten_dtkd"].ToString()
        //    + "\nAddress: " + dt.Rows[0]["diachi"].ToString()
        //    + "\nTel: " + dt.Rows[0]["tel"].ToString()
        //    + "\nFax: " + dt.Rows[0]["fax"].ToString();

        //HSSFRichTextString rich = new HSSFRichTextString(dc_kh);

        //s1.CreateRow(rowVNN).CreateCell(0).SetCellValue(rich);
        //s1.GetRow(rowVNN).GetCell(0).CellStyle = styleTop14Bold;
        //s1.GetRow(rowVNN).HeightInPoints = 95;
        //s1.AddMergedRegion(new CellRangeAddress(rowVNN, rowVNN, 0, 6));
        //rowVNN++;

        //// M/V xuống dòng mới
        //s1.CreateRow(rowVNN).CreateCell(0).SetCellValue("M/V:");
        //s1.GetRow(rowVNN).GetCell(0).CellStyle = style12;
        //s1.GetRow(rowVNN).CreateCell(2).SetCellValue(dt.Rows[0]["mv"].ToString());
        //s1.GetRow(rowVNN).GetCell(2).CellStyle = style12_nowrap;
        //s1.GetRow(rowVNN).HeightInPoints = 22;
        //rowVNN++;




        s1.CreateRow(rowVNN).CreateCell(0).SetCellValue("From:");
        s1.GetRow(rowVNN).GetCell(0).CellStyle = style12;
        s1.GetRow(rowVNN).CreateCell(2).SetCellValue(from);
        s1.GetRow(rowVNN).GetCell(2).CellStyle = style12_nowrap;
        s1.GetRow(rowVNN).HeightInPoints = 22;
        //s1.AddMergedRegion(new CellRangeAddress(rowVNN, rowVNN, 2, 6));
        rowVNN++;

        s1.CreateRow(rowVNN).CreateCell(0).SetCellValue("To:");
        s1.GetRow(rowVNN).GetCell(0).CellStyle = style12;
        //s1.GetRow(rowVNN).CreateCell(2).SetCellValue(to);
        s1.GetRow(rowVNN).CreateCell(2).SetCellValue(dt.Rows[0]["noiden"].ToString()); // #vothanhsang

        s1.GetRow(rowVNN).GetCell(2).CellStyle = style12_nowrap;
        s1.GetRow(rowVNN).HeightInPoints = 22;
        //s1.AddMergedRegion(new CellRangeAddress(rowVNN, rowVNN, 2, 6));
        rowVNN++;

        s1.CreateRow(rowVNN).CreateCell(0).SetCellValue("Order no.:");
        s1.GetRow(rowVNN).GetCell(0).CellStyle = style12;
        s1.GetRow(rowVNN).CreateCell(2).SetCellValue(customerNo);
        s1.GetRow(rowVNN).GetCell(2).CellStyle = style12_nowrap;
        s1.GetRow(rowVNN).HeightInPoints = 22;
        //s1.AddMergedRegion(new CellRangeAddress(rowVNN, rowVNN, 2, 6));
        rowVNN++;

        s1.CreateRow(rowVNN).CreateCell(0).SetCellValue("B/L No.:");
        s1.GetRow(rowVNN).GetCell(0).CellStyle = style12;
        s1.GetRow(rowVNN).CreateCell(2).SetCellValue(dt.Rows[0]["blno"].ToString());
        s1.GetRow(rowVNN).GetCell(2).CellStyle = style12_nowrap;
        s1.GetRow(rowVNN).HeightInPoints = 22;
        rowVNN++;

        s1.CreateRow(rowVNN).CreateCell(0).SetCellValue("Commodity:");
        s1.GetRow(rowVNN).GetCell(0).CellStyle = style12;
        s1.GetRow(rowVNN).CreateCell(2).SetCellValue((dt.Rows[0]["commodity"].ToString() + " wares").ToUpper());
        s1.GetRow(rowVNN).GetCell(2).CellStyle = style12;
        s1.GetRow(rowVNN).Height = -1;
        //s1.AddMergedRegion(new CellRangeAddress(rowVNN, rowVNN, 2, 6));
        rowVNN++;

        s1.CreateRow(rowVNN).CreateCell(2).SetCellValue(String.Format("AS PER PROFORMA INVOICE NO. : {0}", chungtudonhang));
        s1.GetRow(rowVNN).GetCell(2).CellStyle = style12;
        s1.GetRow(rowVNN).Height = -1;
        //s1.AddMergedRegion(new CellRangeAddress(rowVNN, rowVNN, 2, 6));
        rowVNN++;

        // table
        s1.CreateRow(rowVNN).CreateCell(0).SetCellValue("Seller's Article");
        s1.GetRow(rowVNN).CreateCell(1).SetCellValue("Buyer's Article");
        s1.GetRow(rowVNN).CreateCell(2).SetCellValue("Description of goods");
        s1.GetRow(rowVNN).CreateCell(3).SetCellValue("Quantity (pcs,sets)");
        s1.GetRow(rowVNN).CreateCell(4).SetCellValue("");
        s1.GetRow(rowVNN).CreateCell(5).SetCellValue("Unit price (USD/pc,set)");
        s1.GetRow(rowVNN).CreateCell(6).SetCellValue("Amount (USD)");
        s1.GetRow(rowVNN).GetCell(0).CellStyle = styleCenterBorder12Bold;
        s1.GetRow(rowVNN).GetCell(1).CellStyle = styleCenterBorder12Bold;
        s1.GetRow(rowVNN).GetCell(2).CellStyle = styleCenterBorder12Bold;
        s1.GetRow(rowVNN).GetCell(3).CellStyle = styleCenterBorder12Bold;
        s1.GetRow(rowVNN).GetCell(4).CellStyle = styleCenterBorder12Bold;
        s1.GetRow(rowVNN).GetCell(5).CellStyle = styleCenterBorder12Bold;
        s1.GetRow(rowVNN).GetCell(6).CellStyle = styleCenterBorder12Bold;
        s1.AddMergedRegion(new CellRangeAddress(rowVNN, rowVNN, 3, 4));
        rowVNN++;

        string sql_group = string.Format(@"
            select distinct 
                dpk.c_donhang_id, 
                dh.sochungtu as sodh,
                po.discountPO as discount,
                po.hehang_value as discount_hehang_value,
                cnx.container, 
                cnx.soseal, cb.ten_cangbien, cnx.c_nhapxuat_id,
                isnull(cnx.loaicont, 0) as loaicont
            from 
                c_dongpklinv dpk, 
                c_packinginvoice cpk, 
                c_donhang dh outer APPLY (select * from dbo.ftbl_getInfoPO(dh.phanbodiscount, dh.discount, null, dh.discount_hehang_value)) as po, 
                c_dongnhapxuat dnx, 
                c_nhapxuat cnx, 
                md_cangbien cb
            where 
                dpk.c_packinginvoice_id = '{0}'
                and dpk.c_donhang_id = dh.c_donhang_id
		        and dpk.c_dongnhapxuat_id = dnx.c_dongnhapxuat_id
		        and dnx.c_nhapxuat_id = cnx.c_nhapxuat_id
                and dpk.c_packinginvoice_id = cpk.c_packinginvoice_id
		        and cpk.noidi = cb.md_cangbien_id"
        , c_pkivn_id);

        DataTable dt_g = mdbc.GetData(sql_group);

        string dh_ = string.Format(@"
            select distinct 
                c_donhang_id, 
                sodh, 
                discount_hehang_value,
                container, 
                soseal, 
                ten_cangbien, 
			    convert(decimal(18,2), discount) as discount, 
			    discount as discount1,
			    c_nhapxuat_id,  
                loaicont 
            from ({0}) as tmp 
            order by 
                container asc, 
                sodh asc 
            ", sql_group);
        DataTable data_dh = mdbc.GetData(dh_);
        int g_line = 0;
        int r = rowVNN;

        int countDonHang = data_dh.Rows.Count;
        List<int> lstQuantity = new List<int>();
        List<int> lstTotalSalary = new List<int>();
        List<int> lstDiscount = new List<int>();
        double sumDiscount = 0;
        int count = 1;
        string funcDiscount = "";
        int rDiscount = 0;
        foreach (DataRow g_it in data_dh.Rows)
        {
            string discount_hehang_value = g_it["discount_hehang_value"].ToString();
            var nnl = string.IsNullOrEmpty(discount_hehang_value) ? null : Newtonsoft.Json.JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(discount_hehang_value);

           
            /*decimal cont20, cont40, cont40hc, contle, cont45;
            cont20 = decimal.Parse(g_it["cont20"].ToString());
            cont40 = decimal.Parse(g_it["cont40"].ToString());
            cont40hc = decimal.Parse(g_it["cont40hc"].ToString());
            contle = decimal.Parse(g_it["contle"].ToString());
            cont45 = decimal.Parse(g_it["cont45"].ToString());*/
            string loaicont = Public.getLoaiCont(g_it["loaicont"].ToString());
            s1.CreateRow(r).CreateCell(0).SetCellValue("Container/Seal No.: " + g_it["container"].ToString() + "/" + g_it["soseal"].ToString() + " " + loaicont);


            if (g_line == 0)
            {
                s1.GetRow(r).CreateCell(3).SetCellValue("FOB " + g_it["ten_cangbien"].ToString());
            }
            else
            {
                s1.GetRow(r).CreateCell(3).SetCellValue("");
            }
            g_line++;

            s1.GetRow(r).GetCell(0).CellStyle = styleBorder12Bold_noWrap;
            s1.GetRow(r).CreateCell(1).CellStyle = styleBorder12Bold_noWrap;
            s1.GetRow(r).CreateCell(2).CellStyle = styleBorder12Bold_noWrap;
            s1.GetRow(r).GetCell(3).CellStyle = styleBorder12Bold_noWrap;
            s1.GetRow(r).CreateCell(4).CellStyle = styleBorder12Bold_noWrap;
            s1.GetRow(r).CreateCell(5).CellStyle = styleBorder12Bold_noWrap;
            s1.GetRow(r).CreateCell(6).CellStyle = styleBorder12Bold_noWrap;
            s1.GetRow(r).HeightInPoints = 22;

            //s1.AddMergedRegion(new CellRangeAddress(r, r, 0, 2));
            //s1.AddMergedRegion(new CellRangeAddress(r, r, 3, 6));

            r++;
            s1.CreateRow(r).CreateCell(0).SetCellValue("P/I No. " + g_it["sodh"].ToString());//

            s1.GetRow(r).GetCell(0).CellStyle = styleBorder12Bold_noWrap;
            s1.GetRow(r).CreateCell(1).CellStyle = styleBorder12Bold_noWrap;
            s1.GetRow(r).CreateCell(2).CellStyle = styleBorder12Bold_noWrap;
            s1.GetRow(r).CreateCell(3).CellStyle = styleBorder12Bold_noWrap;
            s1.GetRow(r).CreateCell(4).CellStyle = styleBorder12Bold_noWrap;
            s1.GetRow(r).CreateCell(5).CellStyle = styleBorder12Bold_noWrap;
            s1.GetRow(r).CreateCell(6).CellStyle = styleBorder12Bold_noWrap;
            s1.GetRow(r).HeightInPoints = 22;

            //s1.AddMergedRegion(new CellRangeAddress(r, r, 0, 2));
            //s1.AddMergedRegion(new CellRangeAddress(r, r, 3, 6));

            string sql_de = string.Format(@"
                            select sp.ma_sanpham
                                , cdd.ma_sanpham_khach
                                , dpk.soluong
                                , dpk.gia
                                , dpk.thanhtien
							    , dpk.mota_tienganh
                                , dvt.ten_dvt
							from c_dongpklinv dpk left join md_sanpham sp on dpk.md_sanpham_id = sp.md_sanpham_id
								left join c_dongnhapxuat cdnx on dpk.c_dongnhapxuat_id = cdnx.c_dongnhapxuat_id
								left join c_dongdonhang cdd on cdd.c_dongdonhang_id = cdnx.c_dongdonhang_id
								left join md_donvitinhsanpham dvt on sp.md_donvitinhsanpham_id = dvt.md_donvitinhsanpham_id
							where dpk.c_donhang_id = '{0}'
								and c_packinginvoice_id = '{1}'
								and cdnx.c_nhapxuat_id ='{2}'
								order by sp.ma_sanpham asc", g_it["c_donhang_id"], c_pkivn_id, g_it["c_nhapxuat_id"]);
            DataTable dt_d = mdbc.GetData(sql_de);

            //create detail group
            var startRowHH = -1;
            var lstHH = new List<int>();
            for (var i = 0; i < dt_d.Rows.Count; i++)
            {
                r++;
                DataRow g_dt = dt_d.Rows[i];
                var msp = g_dt["ma_sanpham"].ToString();
                var chungloai = msp.Substring(0, 2);
                var chungloaiTT = i == dt_d.Rows.Count - 1 ? chungloai : dt_d.Rows[i + 1]["ma_sanpham"].ToString().Substring(0, 2);
                if (startRowHH == -1)
                    startRowHH = r;

                IRow ir = s1.CreateRow(r);
                ir.CreateCell(0).SetCellValue(g_dt["ma_sanpham"].ToString());
                ir.GetCell(0).CellStyle = styleBorder12;

                ir.CreateCell(1).SetCellValue(g_dt["ma_sanpham_khach"].ToString());
                ir.GetCell(1).CellStyle = styleBorder12;

                ir.CreateCell(2).SetCellValue(
                    AncoPrintProductHelper.RemovePrintedNameJoinPlus(
                        g_dt["mota_tienganh"].ToString()));
                ir.GetCell(2).CellStyle = styleBorder12;

                ir.CreateCell(3).SetCellValue(double.Parse(g_dt["soluong"].ToString()));
                ir.GetCell(3).CellStyle = styleNumber0Border12;

                string tendvt = g_dt["ten_dvt"].ToString() + "s";
                ir.CreateCell(4).SetCellValue(tendvt);
                lstDVTs.Add(tendvt);
                ir.GetCell(4).CellStyle = styleBorder12;

                ir.CreateCell(5).SetCellValue(double.Parse(g_dt["gia"].ToString()));
                ir.GetCell(5).CellStyle = styleNumber0i00Border12;

                ir.CreateCell(6).CellFormula = String.Format("D{0}*F{0}", r + 1);
                //ir.CreateCell(6).SetCellValue(double.Parse(g_dt["thanhtien"].ToString()));
                ir.GetCell(6).CellStyle = styleNumber0i00Border12;

                ir.CreateCell(8).SetCellValue(double.Parse(g_it["discount1"].ToString()));
                ir.GetCell(8).CellStyle = styleNumber0i0012;

                
                if ((chungloai != chungloaiTT & i < dt_d.Rows.Count - 1) | i == dt_d.Rows.Count - 1)
                {
                    if (nnl != null)
                    {
                        string gthh = nnl == null ? "0" : nnl.Where(s => s["hehang"].ToString() == chungloai).Select(s => s["giatri"].ToString()).FirstOrDefault();
                        var rowHeight = gthh == "0" ? 0 : 20;
                        r++;
                        var rowToTalHeHang = s1.CreateRow(r);
                        rowToTalHeHang.HeightInPoints = rowHeight;
                        rowToTalHeHang.CreateCell(2).SetCellValue(string.Format("Sub Total ({0}):", lstHH.Count + 1));
                        rowToTalHeHang.GetCell(2).CellStyle = style12Bold;
                        s1.AddMergedRegion(new CellRangeAddress(r, r, 0, 1));
                        string fmlSum = string.Format(@"SUM(VNN{0}:VNN{1})", startRowHH + 1, r);
                        rowToTalHeHang.CreateCell(3).CellFormula = string.Format("{0}", fmlSum.Replace("VNN", "D"));
                        rowToTalHeHang.GetCell(3).CellStyle = styleNumber012Bold;
                        rowToTalHeHang.CreateCell(4).SetCellValue("pcs/sets");
                        rowToTalHeHang.GetCell(4).CellStyle = style12Bold;
                        rowToTalHeHang.CreateCell(6).CellFormula = string.Format("{0}", fmlSum.Replace("VNN", "G"));
                        rowToTalHeHang.GetCell(6).CellStyle = styleNumber0i0012Bold;
                        r++;

                        var rowDisHeHang = s1.CreateRow(r);
                        rowDisHeHang.HeightInPoints = rowHeight;
                        rowDisHeHang.CreateCell(2).SetCellValue(string.Format(@"Discount ({0}%):", gthh));
                        rowDisHeHang.GetCell(2).CellStyle = style12Bold;
                        s1.AddMergedRegion(new CellRangeAddress(r, r, 0, 1));
                        rowDisHeHang.CreateCell(6).CellFormula = string.Format("ROUND(G{0}*{1}/100, 2)", r, gthh);
                        rowDisHeHang.GetCell(6).CellStyle = styleNumber0i0012Bold;
                        r++;

                        var rowTotalHeHang = s1.CreateRow(r);
                        rowTotalHeHang.HeightInPoints = rowHeight;
                        rowTotalHeHang.CreateCell(2).SetCellValue(string.Format("Total ({0}):", lstHH.Count + 1));
                        rowTotalHeHang.GetCell(2).CellStyle = style12Bold;
                        s1.AddMergedRegion(new CellRangeAddress(r, r, 0, 1));
                        rowTotalHeHang.CreateCell(3).CellFormula = string.Format("D{0}", r - 1);
                        rowTotalHeHang.GetCell(3).CellStyle = styleNumber012Bold;
                        rowTotalHeHang.CreateCell(6).CellFormula = string.Format("G{0} - G{1}", r - 1, r);
                        rowTotalHeHang.GetCell(6).CellStyle = styleNumber0i0012Bold;

                        lstHH.Add(r);
                        startRowHH = r + 1;
                    }
                }
            }

            string sumQuantityPO = "", sumSubToTalPO = "";
            if (nnl != null)
            {
                for (var iHH = 0; iHH < lstHH.Count; iHH++)
                {
                    var rowHH = lstHH[iHH];
                    sumQuantityPO += string.Format(@"D{0}+", rowHH + 1);
                    sumSubToTalPO += string.Format(@"G{0}+", rowHH + 1);
                }
                sumQuantityPO += "0";
                sumSubToTalPO += "0";
            }
            else
            {
                sumQuantityPO += string.Format(@"SUM(D{0}:D{1})", startRowHH + 1, r + 1);
                sumSubToTalPO += string.Format(@"SUM(G{0}:G{1})", startRowHH + 1, r + 1);
            }
            r++;
            s1.CreateRow(r).CreateCell(2).SetCellValue(String.Format("Sub Total:", countDonHang > 1 ? " (" + count.ToString() + ")" : ""));
            s1.GetRow(r).GetCell(2).CellStyle = style12Bold;

            // total quantity
            s1.GetRow(r).CreateCell(3).CellFormula = sumQuantityPO;
            s1.GetRow(r).GetCell(3).CellStyle = styleNumber012Bold;
            lstQuantity.Add(r + 1);

            s1.GetRow(r).CreateCell(4).SetCellValue("pcs/sets");
            s1.GetRow(r).GetCell(4).CellStyle = style12Bold;

            //total salary
            s1.GetRow(r).CreateCell(6).CellFormula = sumSubToTalPO;
            s1.GetRow(r).GetCell(6).CellStyle = styleNumber0i0012Bold;
            lstTotalSalary.Add(r + 1);

            // discount hidden
            s1.GetRow(r).CreateCell(11).SetCellValue(double.Parse(g_it["discount1"].ToString()));
            s1.GetRow(r).GetCell(11).CellStyle = styleNumber0i0012Bold;
            // total discount
			double dsc1 = double.Parse(g_it["discount1"].ToString());
            if (dsc1 == 0) 
				s1.GetRow(r).HeightInPoints = 0;
            r++;
			
			string str_dsc1 = dsc1.ToString();

            var discountPO = g_it["discount"].ToString() + "";
            discountPO = discountPO.Replace(".00", "");
            s1.CreateRow(r).CreateCell(2).SetCellValue(String.Format("Discount ({0}%):", discountPO));
            s1.GetRow(r).GetCell(2).CellStyle = style12Bold;
			
			//if(str_dsc1.Contains(".")) {
			//	string dot1 = str_dsc1.Split('.')[1];
			//	if(dot1.Length > 2) {
			//		funcDiscount = "G{0}*L{0}/100";
			//	}
			//	else {
			//		funcDiscount = "ROUND(G{0}*L{0}/100,2)";
			//	}
			//}
			//else {
			funcDiscount = "ROUND(G{0}*L{0}/100,2)";
			//}
			
			rDiscount = r;
			s1.GetRow(r).CreateCell(6).CellFormula = String.Format(funcDiscount, r);
            s1.GetRow(r).GetCell(6).CellStyle = styleNumber0i0012Bold;

            s1.GetRow(r).GetCell(2).CellStyle = style12Bold;
            lstDiscount.Add(r + 1);

            sumDiscount += double.Parse(discountPO);

            if (double.Parse(discountPO) == 0) s1.GetRow(r).HeightInPoints = 0;

            r++;
            s1.CreateRow(r).CreateCell(2).SetCellValue(String.Format("Total{0}:", countDonHang > 1 ? " (" + count.ToString() + ")" : ""));
            s1.GetRow(r).GetCell(2).CellStyle = style12Bold;

            s1.GetRow(r).CreateCell(6).CellFormula = String.Format("G{0}-G{1}", r - 1, r);
            s1.GetRow(r).GetCell(6).CellStyle = styleNumber0i0012Bold;

            s1.GetRow(r).GetCell(2).CellStyle = style12Bold;

            // total quantity
            s1.GetRow(r).CreateCell(3).CellFormula = String.Format("D{0}", r - 1);
            s1.GetRow(r).GetCell(3).CellStyle = styleNumber012Bold;

            r++;
            count++;
            lstPO.Add(r);
        }

        s1.CreateRow(r).CreateCell(2).SetCellValue("(+)" + pdkInvoice.diengiai_cong + ":");
        s1.GetRow(r).GetCell(2).CellStyle = style12Bold;

        s1.GetRow(r).CreateCell(6).SetCellValue(double.Parse(pdkInvoice.giatri_cong.Value.ToString()));
        s1.GetRow(r).GetCell(6).CellStyle = styleNumber0i0012Bold;

        if (pdkInvoice.giatri_cong.Value == 0) s1.GetRow(r).HeightInPoints = 0;

        r++;
        s1.CreateRow(r).CreateCell(2).SetCellValue("(-)" + pdkInvoice.diengiai_tru + ":");
        s1.GetRow(r).GetCell(2).CellStyle = style12Bold;

        s1.GetRow(r).CreateCell(6).SetCellValue(double.Parse(pdkInvoice.giatri_tru.Value.ToString()));
        s1.GetRow(r).GetCell(6).CellStyle = styleNumber0i0012Bold;
        if (pdkInvoice.giatri_tru.Value == 0) s1.GetRow(r).HeightInPoints = 0;

        r++;
        s1.CreateRow(r).CreateCell(2).SetCellValue(pdkInvoice.diengiaicong_po + ":");
        s1.GetRow(r).GetCell(2).CellStyle = style12Bold;

        s1.GetRow(r).CreateCell(6).SetCellValue(double.Parse(pdkInvoice.giatricong_po.Value.ToString()));
        s1.GetRow(r).GetCell(6).CellStyle = styleNumber0i0012Bold;
        if (pdkInvoice.giatricong_po.Value == 0) s1.GetRow(r).HeightInPoints = 0;

        r++;
        s1.CreateRow(r).CreateCell(2).SetCellValue(pdkInvoice.diengiaitru_po + ":");
        s1.GetRow(r).GetCell(2).CellStyle = style12Bold;

        s1.GetRow(r).CreateCell(6).SetCellValue(double.Parse(pdkInvoice.giatritru_po.Value.ToString()));
        s1.GetRow(r).GetCell(6).CellStyle = styleNumber0i0012Bold;
        if (pdkInvoice.giatritru_po.Value == 0) s1.GetRow(r).HeightInPoints = 0;

        r++;
        String strCount = "";
        for (int i = 1; i < count; i++)
        {
            strCount += " + " + i;
        }
        strCount = strCount.Substring(3);

        s1.CreateRow(r).CreateCell(2).SetCellValue(String.Format("Total{0}:", countDonHang > 1 ? " (" + strCount + ")" : ""));
        s1.GetRow(r).GetCell(2).CellStyle = style12Bold;

        // total quantity
        string fQuantity = "", fSalary = "", fDiscount = "";

        foreach (int item in lstQuantity)
        {
            fQuantity += String.Format("+ D{0} ", item);
        }
        fQuantity = fQuantity.Substring(1);

        //total discount
        foreach (int item in lstDiscount)
        {
            fDiscount += String.Format("+ G{0} ", item);
        }
        fDiscount = fDiscount.Substring(1);


        //total salary
        foreach (int item in lstTotalSalary)
        {
            fSalary += String.Format("+ G{0} ", item);
        }
        fSalary = fSalary.Substring(1);

        s1.GetRow(r).CreateCell(3).SetCellFormula(fQuantity);
        s1.GetRow(r).GetCell(3).CellStyle = styleNumber012Bold;

        //s1.GetRow(r).CreateCell(6).SetCellFormula(String.Format("({0}) - ({1}) + G{2} - G{3} + G{4} - G{5}", fSalary, fDiscount, r - 3, r - 2, r - 1, r));
        string sumToTalPO = "";
        for (var iPO = 0; iPO < lstPO.Count; iPO++)
        {
            var row = lstPO[iPO];
            sumToTalPO += string.Format(@"G{0}+", row);
        }
        sumToTalPO += "0";
        s1.GetRow(r).CreateCell(6).CellFormula = string.Format("{0} + G{1} - G{2} + G{3} - G{4}", sumToTalPO, r - 3, r - 2, r - 1, r);
        s1.GetRow(r).GetCell(6).CellStyle = styleNumber0i0012Bold;



        HSSFFormulaEvaluator formula = new HSSFFormulaEvaluator(hssfworkbook);
        CellValue cValue = formula.Evaluate(s1.GetRow(r).GetCell(6));
        double doctien = cValue.NumberValue;

        s1.GetRow(rDiscount).GetCell(6).SetCellFormula(string.Format(funcDiscount, rDiscount));

        s1.GetRow(r).HeightInPoints = 0;

        if ((countDonHang > 1) || (sumDiscount > 0 && countDonHang > 1) || (pdkInvoice.giatri_cong > 0) || (pdkInvoice.giatri_tru > 0) || (pdkInvoice.giatricong_po > 0) || (pdkInvoice.giatritru_po > 0))
        {
            s1.GetRow(r).HeightInPoints = 22;
        }


        //create end page

        r++;
        ReadMoney.NumberToEnglish convert = new ReadMoney.NumberToEnglish();
        double total__ = Convert.ToDouble(pdkInvoice.totalgross.Value);
        String m = MoneyToWord.ConvertMoneyToText(total__.ToString()).Replace("Dollars", "");

        int j = m.LastIndexOf("and");

        if (m.Contains("Cents") | m.Contains("Cent"))
        {
            m = m.Replace("Cents", "").Replace("Cent", "");
            m = m.Insert(j + 4, "cents ");
        }
        else
        {
            m = m.Replace("Cents", "").Replace("Cent", "");
        }

        s1.CreateRow(r).CreateCell(0).SetCellValue("Say: USD " + m);


        s1.GetRow(r).GetCell(0).CellStyle = styleRight12Bold;
        s1.GetRow(r).HeightInPoints = 22;
        s1.AddMergedRegion(new CellRangeAddress(r, r, 0, 6));


        r++;

        s1.CreateRow(r).CreateCell(0).SetCellValue(@"Please arrange the payment to our account with banking details as follows:");
        s1.GetRow(r).GetCell(0).CellStyle = style12;
        s1.GetRow(r).HeightInPoints = 22;

        s1.AddMergedRegion(new CellRangeAddress(r, r, 0, 6));


        r++;
        s1.CreateRow(r).CreateCell(0).SetCellValue(@"Infavour of:");
        s1.GetRow(r).GetCell(0).CellStyle = style12;

        s1.GetRow(r).CreateCell(1).SetCellValue(@"ANCO COMPANY LTD.");
        s1.GetRow(r).GetCell(1).CellStyle = style12;
        s1.AddMergedRegion(new CellRangeAddress(r, r, 1, 6));

        s1.GetRow(r).HeightInPoints = 22;


        r++;
        s1.CreateRow(r).CreateCell(0).SetCellValue(@"Add:");
        s1.GetRow(r).GetCell(0).CellStyle = style12;

        s1.GetRow(r).CreateCell(1).SetCellValue(Public.diaChiNoTA);
        s1.GetRow(r).GetCell(1).CellStyle = style12;

        s1.GetRow(r).HeightInPoints = 22;
        s1.AddMergedRegion(new CellRangeAddress(r, r, 1, 6));


        r++;

        s1.CreateRow(r).CreateCell(1).SetCellValue(new HSSFRichTextString("Account no.:" + nganhang));
        s1.GetRow(r).GetCell(1).CellStyle = style12;
        s1.GetRow(r).HeightInPoints = 70;
        s1.AddMergedRegion(new CellRangeAddress(r, r, 1, 6));

        r++;
        s1.CreateRow(r).CreateCell(3).SetCellValue(@"ANCO COMPANY LTD");
        s1.GetRow(r).GetCell(3).CellStyle = styleCenter16Bold;
        s1.GetRow(r).HeightInPoints = 22;
        s1.AddMergedRegion(new CellRangeAddress(r, r, 3, 6));

        string dvts = string.Join(",", lstDVTs.Distinct().OrderBy(s => s));
        s1.GetRow(rowVNN - 1).GetCell(3).SetCellValue($"Quantity {dvts}");
        s1.GetRow(rowVNN - 1).GetCell(5).SetCellValue($"Unit price (USD/{dvts})");

        return hssfworkbook;
    }

    public void SaveFile(HSSFWorkbook hsswb, String saveAsFileName)
    {
        MemoryStream exportData = new MemoryStream();
        hsswb.Write(exportData);

        Response.ContentType = "application/vnd.ms-excel";
        Response.AddHeader("Content-Disposition", string.Format("attachment;filename={0}", saveAsFileName));
        Response.Clear();
        Response.BinaryWrite(exportData.GetBuffer());
        Response.End();


    }

    public IFont CreateFontSize(HSSFWorkbook hsswb, short size)
    {
        IFont font = hsswb.CreateFont();
        font.FontHeightInPoints = size;
        return font;
    }
}
