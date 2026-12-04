using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.SS.Util;
using NPOI.XSSF.UserModel;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Web;
using Newtonsoft.Json;

namespace OfficeToPDF
{
    /// <summary>
    /// Summary description for Objects
    /// </summary>
    public class ExportData
    {
        public string title { get; set; }
        public string fileNameTemp { get; set; }
        public string DisplayName { get; set; }
        public string sqlRun { get; set; }
        public bool? compineF { get; set; }
        public DataTable dt { get; set; }
        public DevExpress.XtraReports.Web.ReportViewer viewer { get; set; }

        public List<AvariablePrj.lstImage> lstImage = new List<AvariablePrj.lstImage>();
        public List<AvariablePrj.lstTextReplace> lstTextReplace = new List<AvariablePrj.lstTextReplace>();
        public List<AvariablePrj.lstFormula> lstFormula = new List<AvariablePrj.lstFormula>();
        public List<AvariablePrj.lstFontSize> lstFontSize = new List<AvariablePrj.lstFontSize>();
        public List<ICell> lstRemoveComment = new List<ICell>();
        public List<int> lstAutoSizeColumn = new List<int>();
        public List<int> lstCopyColumn = new List<int>();

        public ExportData()
        {

        }

        public void exec(string type)
        {
            var context = HttpContext.Current;
            var sothapphan = PrintAnco2.GetDecimal(context.Request.QueryString["stp"], 0);
            sothapphan = PrintAnco2.Replace0ToHyphen2(sothapphan);
            var config = PrintAnco2.GetInfoPrint();
            string url = ExcuteSignalRStatic.mapPathSignalR("~/" + PrintAnco2.GetStore(true, fileNameTemp));
            var urlFontPDF = url.Substring(0, url.LastIndexOf(".")) + ".pdf.xls";

            if (File.Exists(urlFontPDF) & type == "pdf")
                url = urlFontPDF;

            title = url.Substring(url.LastIndexOf("\\") + 1);

            HSSFWorkbook hssfwb;
            using (var file = new FileStream(url, FileMode.Open, FileAccess.Read))
            {
                hssfwb = new HSSFWorkbook(file);
                file.Close();
                file.Dispose();
            }

            string tungay = context.Request.QueryString["tu"];
            string denngay = context.Request.QueryString["den"];

            string tu = string.IsNullOrWhiteSpace(tungay) ? "" : DateTime.ParseExact(tungay, "dd-MM-yyyy", null).ToString("dd/MM/yyyy");
            string den = string.IsNullOrWhiteSpace(denngay) ? "" : DateTime.ParseExact(denngay, "dd-MM-yyyy", null).ToString("dd/MM/yyyy");
            string donhang = context.Request.QueryString["donhang"];
            string masp = context.Request.QueryString["masp"];

            donhang = string.IsNullOrEmpty(donhang) ? "" : string.Format(@"and dsdh.so_po like N'{0}'", donhang);
            masp = string.IsNullOrEmpty(masp) ? "" : string.Format(@"and sp.ma_sanpham like N'{0}'", masp);

            string sql = string.Format(
                sqlRun,
                tu,
                den,
                donhang,
                masp
            );

            //var dt = mdbc.GetData(sql);

            if (dt.Rows.Count > 0)
            {

                foreach (DataColumn column in dt.Columns)
                {
                    DisplayName = DisplayName.Replace("{" + column.ColumnName + "}", dt.Rows[0][column.ColumnName].ToString());

                    lstTextReplace.Add(new AvariablePrj.lstTextReplace()
                    {
                        oldT = "{" + column.ColumnName + "}",
                        newT = dt.Rows[0][column.ColumnName].ToString()
                    });

                    if (
                        column.DataType == Type.GetType("System.Double") |
                        column.DataType == Type.GetType("System.Decimal") |
                        column.DataType == Type.GetType("System.Int16") |
                        column.DataType == Type.GetType("System.Int32") |
                        column.DataType == Type.GetType("System.Int64")
                        )
                    {
                        lstTextReplace.Add(new AvariablePrj.lstTextReplace()
                        {
                            oldT = "{#" + column.ColumnName + "}",
                            newT = dt.Rows[0][column.ColumnName].ToString()
                        });
                    }
                }

                var s1 = hssfwb.GetSheetAt(0);

                // Mẫu Book Container cũ ghi "CRD" nhưng đây là ngày hoàn tất hàng
                // do xưởng cung cấp (trường NXH). Đổi tiêu đề khi xuất để người dùng
                // nhìn đúng ý nghĩa nghiệp vụ, vẫn giữ nguyên placeholder {NXH}.
                if (string.Equals(fileNameTemp, "(CT) Book Container.xls", StringComparison.OrdinalIgnoreCase))
                {
                    for (int rowIndex = s1.FirstRowNum; rowIndex <= s1.LastRowNum; rowIndex++)
                    {
                        var headerRow = s1.GetRow(rowIndex);
                        if (headerRow == null) continue;

                        for (int cellIndex = headerRow.FirstCellNum; cellIndex < headerRow.LastCellNum; cellIndex++)
                        {
                            var headerCell = headerRow.GetCell(cellIndex);
                            if (headerCell != null && headerCell.CellType == CellType.String &&
                                string.Equals(headerCell.StringCellValue.Trim(), "CRD:", StringComparison.OrdinalIgnoreCase))
                            {
                                headerCell.SetCellValue("CRD:");
                            }
                        }
                    }
                }

				var nPOIM = new NPOIM(hssfwb, s1);
				
                var cellRangeAddressAll = new List<CellRangeAddress>();
                for (int m = 0; m < s1.NumMergedRegions; m++)
                {
                    cellRangeAddressAll.Add(s1.GetMergedRegion(m));
                }

                var infoExcel = new PrintAnco2.InfoExcel();


                // Một số mẫu .xls cũ có thể bị mất vùng in khi được cập nhật.
                // Không để báo cáo lỗi 500 chỉ vì thiếu Print Area; lấy cột cuối đang dùng làm dự phòng.
                var area = hssfwb.GetPrintArea(0);
                var columnText = "";
                if (!String.IsNullOrWhiteSpace(area) && area.Contains(":"))
                    columnText = area.Split(':')[1].Replace("$", "").Trim();

                var maxColumn = Array.IndexOf(infoExcel.Alphabet, columnText);
                if (maxColumn < 0)
                {
                    maxColumn = 0;
                    for (var rowIndex = s1.FirstRowNum; rowIndex <= s1.LastRowNum; rowIndex++)
                    {
                        var row = s1.GetRow(rowIndex);
                        if (row != null)
                            maxColumn = Math.Max(maxColumn, Math.Max(0, row.LastCellNum - 1));
                    }
                }

                lstTextReplace.Add(new AvariablePrj.lstTextReplace()
                {
                    oldT = "{totalPage}",
                    newT = "{totalPage}"
                });

                lstTextReplace.Add(new AvariablePrj.lstTextReplace()
                {
                    oldT = "{dd}",
                    newT = config.dd
                });

                lstTextReplace.Add(new AvariablePrj.lstTextReplace()
                {
                    oldT = "{MM}",
                    newT = config.MM
                });

                lstTextReplace.Add(new AvariablePrj.lstTextReplace()
                {
                    oldT = "{yyyy}",
                    newT = config.yyyy
                });

                var findlogo = false;
                foreach (var item in cellRangeAddressAll)
                {
                    var cell = s1.GetRow(item.FirstRow).GetCell(item.FirstColumn);
                    if (cell.CellType == CellType.String)
                    {
                        if (cell.StringCellValue.StartsWith("{logo}"))
                        {
                            lstImage.Add(new AvariablePrj.lstImage()
                            {
                                column = item.FirstColumn,
                                columnLast = item.LastColumn,
                                row = item.FirstRow,
                                rowLast = item.LastRow,
                                link = context.Server.MapPath(config.logo.Substring(0, config.logo.LastIndexOf("?")))
                            });
                            findlogo = true;
                        }

                        if (cell.StringCellValue.StartsWith("{picture_"))
                        {
                            var a = cell.StringCellValue.Substring(1, cell.StringCellValue.Length - 2);
                            var link = ExcuteSignalRStatic.mapPathSignalR("~/" + dt.Rows[0][a].ToString());
                            if (lstImage.Where(s => s.link == link).Count() <= 0)
                            {
                                if (File.Exists(link))
                                {
                                    lstImage.Add(new AvariablePrj.lstImage()
                                    {
                                        column = item.FirstColumn,
                                        columnLast = item.LastColumn,
                                        row = item.FirstRow,
                                        rowLast = item.LastRow,
                                        keepSize = true,
                                        link = link
                                    });
                                }
                                else
                                {
                                    cell.SetCellValue("");
                                    cell.SetCellType(CellType.Blank);
                                }
                            }
                        }
                    }
                }

                for (var i = 0; i <= s1.LastRowNum; i++)
                {
                    string comment = "";
                    var rowI = s1.GetRow(i);

                    if (rowI != null)
                    {
                        var cellI0 = rowI.GetCell(0);
                        if (cellI0 != null)
                        {
                            if (cellI0.CellComment != null)
                            {
                                comment = cellI0.CellComment.String.String;
                            }
                        }

                        for (var col = 0; col <= maxColumn; col++)
                        {
                            var cell = rowI.GetCell(col);

                            if (cell != null)
                            {
                                if (i == 0)
                                {
                                    string commentCol = "";
                                    try
                                    {
                                        commentCol = cell.CellComment.String.String;
                                    }
                                    catch { }

                                    if (commentCol.StartsWith("autoFit"))
                                    {
                                        lstAutoSizeColumn.Add(col);
                                        cell.RemoveCellComment();
                                    }

                                    if (commentCol.StartsWith("copyColumn"))
                                    {
                                        lstCopyColumn.Add(col);
                                    }
                                }
                                else
                                {
                                    string commentCol = "";
                                    if (cell.CellComment != null)
                                    {
                                        commentCol = cell.CellComment.String.String;
                                    }

                                    if (commentCol.StartsWith("wrap"))
                                    {
                                        var itemRP = lstTextReplace.Where(s => s.oldT == cell.StringCellValue.removeAllSpaceOrTrimText(true)).FirstOrDefault();
                                        if (itemRP != null)
                                        {
                                            itemRP.wrap_Mer = true;
                                            itemRP.column_Mer = commentCol.Substring(4).ToNullableInt();
                                        }
                                        cell.RemoveCellComment();
                                    }
                                }

                                if (cell.CellType == CellType.String)
                                {
                                    if (!findlogo)
                                    {

                                        var cellTxt = cell.StringCellValue;
                                        if (cellTxt.StartsWith("{logo}"))
                                        {
                                            lstImage.Add(new AvariablePrj.lstImage()
                                            {
                                                column = col,
                                                columnLast = col,
                                                row = i,
                                                rowLast = i,
                                                link = context.Server.MapPath(config.logo.Substring(0, config.logo.LastIndexOf("?")))
                                            });
                                            findlogo = true;
                                        }
                                    }

                                    if (
                                        cell.StringCellValue.LastIndexOf("{!") > -1
                                        & cell.StringCellValue.LastIndexOf("{!!") <= -1
                                        & !new string[] { "{!SUMGROUP}", "{!SUMREPORT}" }.Contains(cell.StringCellValue)
                                        )
                                    {
                                        string cellFormula = cell.StringCellValue.Replace("{!", "").Replace("}", "");
                                        if (!cellFormula.Contains("[0]"))
                                        {
                                            lstFormula.Add(new AvariablePrj.lstFormula()
                                            {
                                                row = i + 1,
                                                col = col + 1,
                                                levelFML = 0,
                                                formula = cellFormula
                                            });
                                        }
                                    }
                                    else if (cell.StringCellValue.StartsWith("{picture_"))
                                    {
                                        var a = cell.StringCellValue.Substring(1, cell.StringCellValue.Length - 2);
                                        var link = ExcuteSignalRStatic.mapPathSignalR("~/" + dt.Rows[0][a].ToString());
                                        if (lstImage.Where(s => s.link == link).Count() <= 0)
                                        {
                                            if (File.Exists(link))
                                            {
                                                lstImage.Add(new AvariablePrj.lstImage()
                                                {
                                                    column = col,
                                                    columnLast = col,
                                                    row = i,
                                                    rowLast = i,
                                                    keepSize = true,
                                                    link = link
                                                });
                                            }
                                            else
                                            {
                                                cell.SetCellValue("");
                                                cell.SetCellType(CellType.Blank);
                                            }
                                        }
                                    }

                                    var itemReps = lstTextReplace.Where(s => cell.StringCellValue.Contains(s.oldT)).ToList();
                                    foreach (var itemRep in itemReps)
                                    {
                                        if (itemRep.row == null)
                                        {
                                            itemRep.row = i;
                                            itemRep.column = col;
                                        }
                                        else
                                        {
                                            var cp = itemRep.Clone();
                                            cp.row = i;
                                            cp.column = col;
                                            lstTextReplace.Add(cp);
                                        }
                                    }
                                }
                            }
                        }
                    }

                    if (comment.StartsWith("sizePDF:"))
                    {
                        infoExcel.sizePDF = true;
                        s1.GetRow(i).GetCell(0).RemoveCellComment();
                    }
                    if (comment == "detail")
                    {
                        infoExcel.detail = i;
                        infoExcel.startSumReport = i;
                        s1.GetRow(i).GetCell(0).RemoveCellComment();
                    }
                    if (comment == "rptFooter")
                    {
                        infoExcel.rptFooter = i;
                        s1.GetRow(i).GetCell(0).RemoveCellComment();
                    }
                    if (comment.StartsWith("rptGroupHeader"))
                    {
                        var strCm = comment.Replace("rptGroupHeader", "");

                        var avas = strCm.Replace("[", "").Replace("]", "").Split(',').ToList();

                        infoExcel.rptGroupHeader = new PrintAnco2.RptGroupHeader()
                        {
                            start = i,
                            end = i,
                            arrAva = avas,
                            key = ""
                        };
                        s1.GetRow(i).GetCell(0).RemoveCellComment();
                    }
                    if (comment.StartsWith("rptGroupFooter"))
                    {
                        infoExcel.rptGroupFooter = i;
                    }

                    if (infoExcel.detail != null & infoExcel.rptFooter != null & infoExcel.rptGroupHeader != null & infoExcel.rptGroupFooter != null)
                        break;
                }
                
                var excelH = new ExcelHelper(hssfwb, s1);
                var maxcolumn2 = maxColumn;
                foreach (var cpc in lstCopyColumn)
                {
                    var cell = s1.GetRow(0).GetCell(cpc);
                    var valCell = cell.CellComment.String.String;
                    cell.RemoveCellComment();
                    valCell = valCell.Replace("copyColumn", "");
                    var dic = JsonConvert.DeserializeObject<Dictionary<string, string>>(valCell);

                    string keyCol = dic["keyCol"];
                    string keyRow = dic["keyRow"];

                    int rowCol = int.Parse(dic["rowCol"]);
                    int rowRow = int.Parse(dic["rowRow"]);

                    int minCol = int.Parse(dic["minCol"]);
                    var merge = dic["merge"] == "1";

                    var keys = dt.AsEnumerable().Select(s => s.Field<string>(keyCol)).FirstOrDefault().Split(new string[] { "(##)" }, StringSplitOptions.None);
                    var keyCount = keys.Length;
                    keyCount = keyCount > minCol ? keyCount : minCol;

                    for (var numI = 0; numI < minCol; numI++)
                        excelH.deleteColumn(0, cpc + 1);

                    for (var numI = 0; numI < keyCount - 1; numI++)
                    {
                        excelH.insertNewColumnBefore(0, cpc);
                    }

                    for (var numI = 0; numI < keyCount; numI++)
                    {
                        //Tieu de
                        var cellNumI = s1.GetRow(rowCol - 1).GetCell(cpc + numI);
                        var cellNumIVal = cellNumI.StringCellValue;
                        if (cellNumIVal.StartsWith("#"))
                        {
                            cellNumI.SetCellValue(int.Parse(keys[numI]));
                            cellNumI.SetCellType(CellType.Numeric);
                        }
                        else
                        {
                            cellNumI.SetCellValue(keys[numI]);
                            cellNumI.SetCellType(CellType.String);
                        }
                        //Noi dung
                        cellNumI = s1.GetRow(rowRow - 1).GetCell(cpc + numI);
                        cellNumIVal = cellNumI.StringCellValue;
                        cellNumIVal = cellNumIVal.Replace(keyCol, keys[numI]);
                        cellNumI.SetCellValue(cellNumIVal);
                    }

                    if (merge == true)
                    {
                        for (int m = s1.NumMergedRegions - 1; m >= 0; m--)
                        {
                            var range = s1.GetMergedRegion(m);
                            if (range.FirstColumn <= cpc & range.LastColumn >= cpc)
                            {
                                s1.RemoveMergedRegion(m);
                                s1.AddMergedRegion(new CellRangeAddress(range.FirstRow, range.LastRow, range.FirstColumn, range.LastColumn + keyCount - minCol));
                            }
                        }
                    }

                    maxcolumn2 = maxcolumn2 + keyCount - minCol;
                }

                if (maxcolumn2 != maxColumn)
                {
                    maxColumn = maxcolumn2;
                    hssfwb.SetPrintArea(0, 0, maxColumn, 0, s1.LastRowNum);
                }

                lstFormula = lstFormula.OrderBy(s => s.levelFML).ToList();

                var printCf = new PrintAnco2();
                printCf.isPDF = type == "pdf";
                PrintAnco2.IRowICellCopy rowDTCP = null;
                if (infoExcel.detail != null)
                    rowDTCP = createIrowICell(s1, infoExcel.detail.GetValueOrDefault(0), maxColumn, cellRangeAddressAll);

                PrintAnco2.IRowICellCopy rowFTCP = null;
                if (infoExcel.rptFooter != null)
                    rowFTCP = createIrowICell(s1, infoExcel.rptFooter.GetValueOrDefault(0), maxColumn, cellRangeAddressAll);

                var rptGroupHeader = infoExcel.rptGroupHeader;
                if (rptGroupHeader != null)
                {
                    rptGroupHeader.end = rptGroupHeader.start + (infoExcel.detail - rptGroupHeader.end - 1);
                    rptGroupHeader.rows = new List<PrintAnco2.IRowICellCopy>();
                    for (var iGH = rptGroupHeader.start.Value; iGH <= rptGroupHeader.end.Value; iGH++)
                    {
                        var item = createIrowICell(s1, iGH, maxColumn, cellRangeAddressAll);
                        rptGroupHeader.rows.Add(item);
                    }
                }

                var rowGFTCP = rptGroupHeader != null ? createIrowICell(s1, infoExcel.rptGroupFooter.GetValueOrDefault(0), maxColumn, cellRangeAddressAll) : null;

                if (infoExcel.rptGroupFooter == null)
                    rowGFTCP = null;

                var rowsAboveFooter = new List<float>();
                if (rowFTCP != null)
                {
                    for (var iGH = rowFTCP.row.RowNum + 1; iGH <= s1.LastRowNum; iGH++)
                    {
                        var rowIGH = s1.GetRow(iGH);
                        if (rowIGH != null)
                            rowsAboveFooter.Add(s1.GetRow(iGH).HeightInPoints);
                    }
                }

                int rowAddGHeader = 0, totalRow = 0;
                var countDT = dt.Rows.Count;
                var countGroup = 0;
                for (var iR = 0; iR < countDT; iR++)
                {
                    if (rptGroupHeader != null)
                    {
                        var keyStr = "";
                        foreach (var item in rptGroupHeader.arrAva)
                        {
                            keyStr += dt.Rows[iR][item].ToString();
                        }

                        if (rptGroupHeader.key != keyStr)
                        {
                            countGroup++;
                            rptGroupHeader.key = keyStr;
                        }
                    }
                }

                if (rptGroupHeader != null)
                {
                    rowAddGHeader = rptGroupHeader.end.Value - rptGroupHeader.start.Value + 1;
                    totalRow += rowAddGHeader * (countGroup - 1);

                    if (rowGFTCP != null)
                    {
                        totalRow += countGroup - 1;
                    }
                    rptGroupHeader.key = "";
                }
                totalRow += countDT - 1;

                var lstFMLNotNull = lstFormula.Where(s => !string.IsNullOrEmpty(s.formula)).ToList();

                if (infoExcel.detail != null)
                {
                    var imageAfterDetails = lstImage.Where(s => s.row > infoExcel.detail.Value).ToList();
                    foreach (var imageAfterDetail in imageAfterDetails)
                    {
                        imageAfterDetail.row = imageAfterDetail.row + totalRow;
                        imageAfterDetail.rowLast = imageAfterDetail.rowLast + totalRow;
                    }

                    var fmlContainsLastRows = lstFMLNotNull.Where(s => s.formula.Contains("[lastRow]")).ToList();
                    var dtFN = totalRow + infoExcel.detail.GetValueOrDefault(0) + 1;
                    foreach (var fmlContainsLastRow in fmlContainsLastRows)
                    {
                        fmlContainsLastRow.formula = fmlContainsLastRow.formula.Replace("[lastRow]", dtFN.ToString());
                    }

                    var lstRPLNotNull = lstTextReplace.Where(s => s.row.GetValueOrDefault(0) > infoExcel.detail).ToList();
                    foreach (var rpl in lstRPLNotNull)
                        rpl.row = rpl.row.GetValueOrDefault(0) + totalRow;
                    s1.ShiftRows(infoExcel.detail.GetValueOrDefault(0), s1.LastRowNum, totalRow, true, false);
                }

                for (var iR = 0; iR < countDT; iR++)
                {
                    if (rptGroupHeader != null)
                    {
                        var keyStr = "";
                        foreach (var item in rptGroupHeader.arrAva)
                        {
                            keyStr += dt.Rows[iR][item].ToString();
                        }

                        if (rptGroupHeader.key != keyStr)
                        {
                            rptGroupHeader.moreVal += rptGroupHeader.key == "" ? 0 : rowAddGHeader;
                            var minIGH = rptGroupHeader.start.Value + iR + rptGroupHeader.moreVal;
                            var maxIGH = rptGroupHeader.end.Value + iR + rptGroupHeader.moreVal;
                            for (var iGH = minIGH; iGH <= maxIGH; iGH++)
                            {
                                var rowGHMau = rptGroupHeader.rows.Skip(iGH - minIGH).Take(1).FirstOrDefault();
                                var rowGHT = s1.GetRow(iGH);
                                if (rowGHT == null)
                                    rowGHT = s1.CreateRow(iGH);
                                var maxHeight3 = rowGHMau.defaultHeight.GetValueOrDefault(0);
                                foreach (var cell in rowGHMau.cells)
                                {
                                    var columnT = rowGHT.CreateCell(cell.ColumnIndex);
                                    columnT.CellStyle = cell.CellStyle;
                                    var colObj = setCell(columnT, cell, infoExcel, s1, dt, rowGHT, printCf, maxHeight3, hssfwb, iR, sothapphan, maxColumn, rowGHMau.mergeCells);
                                }

                                if (rowGHMau.row.ZeroHeight)
                                    rowGHT.ZeroHeight = true;
                                else
                                    rowGHT.HeightInPoints = nPOIM.CalculateRowHeight(s1, rowGHT.RowNum, maxHeight3);
                            }
                            rptGroupHeader.key = keyStr;
                            infoExcel.startSumGroup = maxIGH + 1;
                        }

                        var rowAtDetail = rptGroupHeader.start.Value + iR + rowAddGHeader + rptGroupHeader.moreVal;
                        var rowDT = s1.CreateRow(rowAtDetail);
                        var maxHeight = rowDTCP.defaultHeight.GetValueOrDefault(0);
                        foreach (var cell in rowDTCP.cells)
                        {
                            var columnT = rowDT.CreateCell(cell.ColumnIndex);
                            columnT.CellStyle = cell.CellStyle;
                            var colObj = setCell(columnT, cell, infoExcel, s1, dt, rowDT, printCf, maxHeight, hssfwb, iR, sothapphan, maxColumn, rowDTCP.mergeCells);
                        }
                        //rowDT.HeightInPoints = nPOIM.CalculateRowHeight(s1, rowDT.RowNum, maxHeight);

                        if (rowGFTCP != null)
                        {
                            var createGroupFooter = false;
                            if (iR == countDT - 1)
                                createGroupFooter = true;
                            else
                            {
                                var keyStrNext = "";
                                foreach (var item in rptGroupHeader.arrAva)
                                {
                                    keyStrNext += dt.Rows[iR + 1][item].ToString();
                                }

                                if (keyStr != keyStrNext)
                                    createGroupFooter = true;
                            }

                            if (createGroupFooter)
                            {
                                rptGroupHeader.moreVal += 1;
                                var rowGFT = s1.CreateRow(rowAtDetail + 1);
                                var maxHeight3 = rowFTCP.defaultHeight.GetValueOrDefault(0);
                                foreach (var cell in rowGFTCP.cells)
                                {
                                    var columnT = rowGFT.CreateCell(cell.ColumnIndex);
                                    columnT.CellStyle = cell.CellStyle;
                                    var colObj = setCell(columnT, cell, infoExcel, s1, dt, rowGFT, printCf, maxHeight3, hssfwb, iR, sothapphan, maxColumn, rowGFTCP.mergeCells);
                                }
                                //rowGFT.HeightInPoints = nPOIM.CalculateRowHeight(s1, rowGFT.RowNum, maxHeight3);
                            }
                        }
                    }
                    else if (rowDTCP != null)
                    {
                        var rowDT = s1.CreateRow(iR + infoExcel.detail.GetValueOrDefault(0));
                        var maxHeight = rowDTCP.defaultHeight.GetValueOrDefault(0);
                        rowDT.HeightInPoints = maxHeight;
                        foreach (var cell in rowDTCP.cells)
                        {
                            var columnT = rowDT.CreateCell(cell.ColumnIndex);
                            columnT.CellStyle = cell.CellStyle;
                            var colObj = setCell(columnT, cell, infoExcel, s1, dt, rowDT, printCf, maxHeight, hssfwb, iR, sothapphan, maxColumn, rowDTCP.mergeCells);
                        }
                        //rowDT.HeightInPoints = nPOIM.CalculateRowHeight(s1, rowDT.RowNum, maxHeight);
                    }
                }

                //rowAddGHeader = rowAddGHeader > 0 ? rowAddGHeader + 1 : 0;

                if (rowFTCP != null)
                {
                    infoExcel.rptFooter = infoExcel.rptFooter.GetValueOrDefault(0) + totalRow;
                    var rowRptFooter = s1.GetRow(infoExcel.rptFooter.GetValueOrDefault(0));
                    var maxHeight2 = rowFTCP.defaultHeight.GetValueOrDefault(0);
                    foreach (var cell in rowFTCP.cells)
                    {
                        var columnT = rowRptFooter.GetCell(cell.ColumnIndex);
                        var colObj = setCell(columnT, cell, infoExcel, s1, dt, rowRptFooter, printCf, maxHeight2, hssfwb, 0, sothapphan, maxColumn, rowFTCP.mergeCells);
                        columnT = colObj["cell"] as ICell;
                    }
                    //rowRptFooter.HeightInPoints = nPOIM.CalculateRowHeight(s1, rowDT.RowNum, maxHeight2);


                    var atFooter = infoExcel.rptFooter.GetValueOrDefault(0);
                    var roWsAboveAt = rowsAboveFooter.Count + atFooter;
                    for (var i = atFooter + 1; i <= roWsAboveAt; i++)
                    {
                        var rowI = s1.GetRow(i);
                        if (rowI != null)
                        {
                            var atPre = i - (atFooter + 1);
                            rowI.HeightInPoints = rowsAboveFooter[atPre];
                        }
                    }
                }
				
				foreach (var rmComment in lstRemoveComment)
                {
                    rmComment.RemoveCellComment();
                }

                lstFormula = lstFormula.OrderByDescending(s => s.levelFML).ToList();
                foreach (var fml in lstFormula)
                {
                    var cell = s1.GetRow(fml.row - 1).GetCell(fml.col - 1);
                    if (cell != null)
                    {
                        cell.SetCellFormula(fml.formula);
                        cell.SetCellType(CellType.Formula);
                    }
                }
                HSSFFormulaEvaluator.EvaluateAllFormulaCells(hssfwb);

                lstTextReplace = lstTextReplace.Where(s => s.row != null & s.column != null).ToList();
                lstImage = lstImage.Where(s => !string.IsNullOrWhiteSpace(s.link)).ToList();

                printCf.hssfworkbook = hssfwb;
                printCf.columnLast = maxColumn;
                s1 = printCf.PrintExcel((HSSFSheet)s1, type);
                var filename = Guid.NewGuid().ToString();
                filename = System.Text.RegularExpressions.Regex.Replace(filename, @"[^0-9a-zA-Z]+", "-");
                var urlExcel = ExcuteSignalRStatic.mapPathSignalR(string.Format("~/FileUpload/{0}.xls", filename));
                // Thư mục xuất file có thể chưa tồn tại khi triển khai mới hoặc sau khi dọn dữ liệu.
                // Tạo trước khi mở FileStream để mọi báo cáo Excel (bao gồm Book Container) đều xuất được.
                var excelDirectory = Path.GetDirectoryName(urlExcel);
                if (!String.IsNullOrWhiteSpace(excelDirectory) && !Directory.Exists(excelDirectory))
                    Directory.CreateDirectory(excelDirectory);

                using (var xfile = new FileStream(urlExcel, FileMode.Create, FileAccess.ReadWrite))
                {
                    hssfwb.Write(xfile);
                }

                var skipInter = viewer.Attributes != null ? viewer.Attributes["skipInterop"] == "1" : false;
                var urlPDF = urlExcel.Substring(0, urlExcel.LastIndexOf(".") + 1) + "pdf";
				string msg = "", urlFN = "";

                if (!skipInter)
                {
                    var excelConvert = new ExcelConverter();
                    excelConvert.lstText = null;
                    excelConvert.lstImage = lstImage;
                    excelConvert.lstTextReplace = lstTextReplace;
                    excelConvert.lstFormula = lstFormula;
                    excelConvert.lstAutoSizeColumn = lstAutoSizeColumn;

                    excelConvert.endRow = infoExcel.rptFooter;
                    excelConvert.endColumn = maxColumn;
                    urlFN = printCf.isPDF.GetValueOrDefault(false) ? urlPDF : urlExcel;
                    msg = excelConvert.ConvertInterop(urlExcel, urlFN, s1.LastRowNum, maxColumn);
                }

                if (msg.Length <= 0)
                {
                    var download = viewer.Attributes != null ? viewer.Attributes["download"] == "1" : false;
                    if (download)
                    {
                        context.Response.Clear();
                        context.Response.Write(urlFN);
                        context.Response.End();
                    }
                    else
                    {
                        if (printCf.isPDF.GetValueOrDefault(false))
                        {
                            context.Response.Redirect(string.Format("../../../ViewPDFPublic/index.aspx?urlpdf=../FileUpload/{0}.pdf&zoomprint=0.999&zoom=page-width&remove=true&namedown={1}", filename, DisplayName));
                        }
                        else
                        {
                            if (compineF.GetValueOrDefault(false))
                            {
                                var link = ExcuteSignalRStatic.mapPathSignalR(string.Format("~/FileUpload/Compine/{0}.xls", Guid.NewGuid().ToString()));
                                var combineDirectory = Path.GetDirectoryName(link);
                                if (!String.IsNullOrWhiteSpace(combineDirectory) && !Directory.Exists(combineDirectory))
                                    Directory.CreateDirectory(combineDirectory);
                                File.Move(urlExcel, link);
                                var dic = new Dictionary<string, string>();
                                dic["link"] = link;
                                dic["name"] = DisplayName;
                                context.Response.Clear();
                                context.Response.Write(Newtonsoft.Json.JsonConvert.SerializeObject(dic));
                                context.Response.Flush();
                                context.Response.SuppressContent = true;
                                context.ApplicationInstance.CompleteRequest();
                            }
                            else
                            {
                                var xfileRead = new FileStream(urlExcel, FileMode.Open, FileAccess.ReadWrite);
                                var memoryStream = new MemoryStream();
                                xfileRead.CopyTo(memoryStream);
                                xfileRead.Close();
                                xfileRead.Dispose();
                                File.Delete(urlExcel);

                                context.Response.ContentType = "application/vnd.ms-excel";
                                context.Response.AddHeader("Content-Disposition", string.Format("attachment;filename={0}.xls", DisplayName));
                                context.Response.Clear();
                                context.Response.BinaryWrite(memoryStream.ToArray());
                                context.Response.End();
                            }
                        }
                    }
                }
                else
                {
                    context.Response.Write(msg);
                }
            }
            else
            {
                context.Response.Write("<center><h1>Không có dữ liệu</h1></center>");
            }
        }

        public Dictionary<string, object> setCell(ICell columnT, ICell cell, PrintAnco2.InfoExcel infoExcel, ISheet s1, DataTable dt, IRow row
            , PrintAnco2 printCf, float maxHeight, HSSFWorkbook hssfwb, int iRow, string sothapphan, int columnMax, List<CellRangeAddress> merCell)
        {
            var StringCellValue = "";

            if (cell.CellType == CellType.Formula)
                StringCellValue = cell.CellFormula;
            else if (cell.CellType == CellType.Numeric)
                StringCellValue = cell.NumericCellValue.ToString();
            else
                StringCellValue = cell.StringCellValue;

            var isDate = StringCellValue.StartsWith("{$");
            var isNumber = StringCellValue.StartsWith("{#");
            var isFomula = StringCellValue.StartsWith("{!");
            var isImage = StringCellValue.StartsWith("{%");
            var isText = StringCellValue.StartsWith("{");

            var nameColumnData =
                isDate
                ?
                StringCellValue.Replace("{$", "").Replace("}", "")
                :
                isNumber
                ?
                StringCellValue.Replace("{#", "").Replace("}", "")
                :
                isFomula
                ?
                StringCellValue.Replace("{!", "").Replace("}", "")
                :
                isImage
                ?
                StringCellValue.Replace("{%", "").Replace("}", "")
                :
                isText
                ?
                StringCellValue.Replace("{", "").Replace("}", "")
                :
                StringCellValue;

            if (isDate)
            {
                var fmtORG = columnT.CellStyle.GetDataFormatString().Replace("\\{", "").Replace("\\}", "");
                var fmt = fmtORG.Replace("m", "M").Replace("p", "m");
                var data = dt.Rows[iRow][nameColumnData];
                try
                {
                    if (!object.Equals(data, null))
                    {
                        if (data != DBNull.Value)
                        {
                            columnT.SetCellValue(((DateTime)data).ToString(fmt));
                            columnT.CellStyle.DataFormat = HSSFUtils.CellDataFormat.GetDataFormat(hssfwb, fmtORG);
                        }
                        else
                        {
                            columnT.SetCellValue("");
                            columnT.SetCellType(CellType.Blank);
                        }
                    }
                }
                catch (Exception ex)
                {
                    throw new Exception(ex.ToString());
                }
            }
            else if (isNumber)
            {
                if (nameColumnData == "countRow")
                    columnT.SetCellValue(iRow + 1);
                else
                {
                    var numberData = dt.Rows[iRow][nameColumnData].ToString();
                    if (!string.IsNullOrWhiteSpace(numberData))
                        columnT.SetCellValue(double.Parse(numberData));
                    else
                        columnT.SetCellType(CellType.Blank);
                }
            }
            else if (isFomula)
            {
                var cellFormula = nameColumnData;
                if (nameColumnData == "SUMGROUP")
                {
                    cellFormula = string.Format("SUM({0}{1}:{0}{2})", infoExcel.Alphabet[columnT.ColumnIndex], infoExcel.startSumGroup + 1, row.RowNum);
                }
                else if (nameColumnData == "SUMREPORT")
                {
                    cellFormula = string.Format("SUM({0}{1}:{0}{2})/{3}", infoExcel.Alphabet[columnT.ColumnIndex], infoExcel.startSumReport + 1, row.RowNum, infoExcel.rptGroupFooter == null ? 1 : 2);
                }
                else
                {
                    cellFormula = cellFormula
                    .Replace("[0]", (row.RowNum + 1).ToString())
                    .Replace("[This]", infoExcel.Alphabet[columnT.ColumnIndex - 1])
                    ;
                }

                lstFormula.Add(new AvariablePrj.lstFormula()
                {
                    row = row.RowNum + 1,
                    col = columnT.ColumnIndex + 1,
                    formula = cellFormula
                });
            }
            else if (isImage)
            {
                var linkIMG_ = dt.Rows[iRow][nameColumnData].ToString();
                linkIMG_ = ExcuteSignalRStatic.mapPathSignalR("~/" + linkIMG_);
                float? top = null, left = null, width = null, height = null;
                if (cell.CellComment != null)
                {
                    var json = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(cell.CellComment.String.String);
                    if (json != null)
                    {
                        top = float.Parse(json["top"]);
                        left = float.Parse(json["left"]);
                        width = float.Parse(json["width"]);
                        height = float.Parse(json["height"]);
                    }

                    lstRemoveComment.Add(cell);
                }
                if (File.Exists(linkIMG_))
                {
                    lstImage.Add(new AvariablePrj.lstImage()
                    {
                        id = StringCellValue,
                        column = columnT.ColumnIndex,
                        columnLast = columnT.ColumnIndex,
                        row = row.RowNum,
                        rowLast = row.RowNum,
                        link = linkIMG_,
                        topIMG = top,
                        leftIMG = left,
                        widthIMG = width,
                        heightIMG = height
                    });
                }

                //cell.SetCellValue("");
            }
            else if (isText)
            {
                var strTxt = dt.Rows[iRow][nameColumnData].ToString();
                columnT.SetCellValue(strTxt);
                if (columnT.CellStyle.WrapText & !cell.IsMergedCell)
                {
                    var font = columnT.CellStyle.GetFont(hssfwb);
                    var widthColumn = s1.GetColumnWidth(columnT.ColumnIndex);
                    var widthOfVal = caculateWidthColumnOfValue(s1, columnT);
                    if (widthOfVal > widthColumn)
                        maxHeight = -1;
                }
            }
            else
            {
                if (cell.CellType == CellType.Formula)
                    columnT.SetCellFormula(StringCellValue);
                else
                    columnT.SetCellValue(StringCellValue);
            }

            if (cell.CellType == CellType.Formula)
                columnT.SetCellType(CellType.Formula);
            else
            {
                if (columnT.CellType != CellType.Blank)
                    columnT.SetCellType(isNumber ? CellType.Numeric : CellType.String);
            }

            if (columnT.CellStyle.GetDataFormatString() == "#####")
            {
                columnT.CellStyle.DataFormat = HSSFUtils.CellDataFormat.GetDataFormat(hssfwb, sothapphan);
            }

            if (columnT.ColumnIndex >= columnMax)
            {
                foreach (var item in merCell)
                {
                    s1.AddMergedRegion(new CellRangeAddress(row.RowNum, row.RowNum, item.FirstColumn, item.LastColumn));
                    var cellFirst = row.GetCell(item.FirstColumn);

                    if (cellFirst.CellStyle.WrapText)
                    {
                        int maxWidth = 0;
                        for (var cc = item.FirstColumn; cc <= item.LastColumn; cc++)
                            maxWidth += s1.GetColumnWidth(cc);


                        var cellCopyAt = item.FirstColumn + columnMax * 2 + 1;
                        var cellCopy = row.CreateCell(cellCopyAt);
                        cellCopy.SetCellType(cellFirst.CellType);
                        cellCopy.CellStyle = cellFirst.CellStyle;
                        cellCopy.SetCellValue(cellFirst.StringCellValue);
                        if (iRow == 0)
                        {
                            s1.SetColumnWidth(cellCopyAt, maxWidth);
                            s1.SetColumnHidden(cellCopyAt, true);
                        }

                        var font = cellFirst.CellStyle.GetFont(hssfwb);
                        //var defaultHeightMerge = printCf.GetHeight(row.HeightInPoints, maxWidth * PrintAnco2.hesoColumn, cellFirst.StringCellValue, font);
                        //if (defaultHeightMerge > row.HeightInPoints)
                        //    maxHeight = -1;
                    }
                }
            }

            return new Dictionary<string, object>()
            {
                { "cell", columnT },
                { "maxHeight", maxHeight }
            };
        }

        public int caculateWidthColumnOfValue(ISheet s1, ICell columnT)
        {
            var wrapTxt = columnT.CellStyle.WrapText;
            var indexCP = columnT.ColumnIndex + 53;
            var cellCP = columnT.CopyCellTo(indexCP);
            cellCP.CellStyle.WrapText = false;
            s1.AutoSizeColumn(indexCP);
            columnT.CellStyle.WrapText = wrapTxt;
            var cellCPWidth = s1.GetColumnWidth(indexCP);
            s1.GetRow(columnT.RowIndex).RemoveCell(s1.GetRow(columnT.RowIndex).GetCell(indexCP));

            return cellCPWidth;
        }

        public void setMaxHeight(IRow row, float maxHeight)
        {
            if (maxHeight > -1)
                row.HeightInPoints = maxHeight;
            else
                row.Height = -1;
        }

        public PrintAnco2.IRowICellCopy createIrowICell(ISheet s1, int row, int maxColumn, List<CellRangeAddress> cellRangeAddressAll)
        {
            var rowCP = new PrintAnco2.IRowICellCopy();
            rowCP.row = s1.GetRow(row);
            rowCP.mergeCells = cellRangeAddressAll.Where(s => s.FirstRow == row).ToList();
            rowCP.cells = new List<ICell>();
            for (var iCol = 0; iCol <= maxColumn; iCol++)
            {
                var cell = rowCP.row.GetCell(iCol);
                if (cell != null)
                    rowCP.cells.Add(cell);
            }
            var defaultHeightFT = rowCP.row.HeightInPoints;

            rowCP.defaultHeight = rowCP.row.HeightInPoints;
            return rowCP;
        }
    }
}
