using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;

public static class AncoPrintProductHelper
{
    public static Dictionary<string, int> LoadPieceCountMap()
    {
        var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        string sql = @"
            select b.md_bo_id, b.ma_bo, count(ct.md_bo_chitiet_id) as so_cai
            from md_bo b
                inner join md_bo_chitiet ct on ct.md_bo_id = b.md_bo_id
            where isnull(b.hoatdong, 1) = 1
              and isnull(ct.hoatdong, 1) = 1
            group by b.md_bo_id, b.ma_bo
            order by b.ma_bo, b.md_bo_id";

        DataTable dt = mdbc.GetData(sql);
        foreach (DataRow row in dt.Rows)
        {
            string maBo = Normalize(row["ma_bo"]);
            if (maBo.Length == 0 || result.ContainsKey(maBo))
                continue;

            int count;
            if (int.TryParse(row["so_cai"].ToString(), out count) && count > 0)
                result.Add(maBo, count);
        }
        return result;
    }

    public static int GetPiecesPerProduct(string maSanPham, IDictionary<string, int> pieceCountMap)
    {
        string maBo = GetSetCode(maSanPham);
        if (maBo.Length == 0 || IsSinglePieceCode(maBo))
            return 1;

        int count;
        if (pieceCountMap != null && pieceCountMap.TryGetValue(maBo, out count) && count > 0)
            return count;

        return 1;
    }

    public static string BuildCustomsDescription(DataRow row)
    {
        var parts = new List<string>();
        Add(parts, row, "chucnang_tv");
        Add(parts, row, "chungloai_tv");
        Add(parts, row, "kieudang_tv");

        string phuKien = Value(row, "phukien_tv");
        string description = string.Join(" ", parts.ToArray());
        if (phuKien.Length > 0)
            description += (description.Length > 0 ? " + " : "") + phuKien;

        string maBo = GetSetCode(Value(row, "ma_sanpham"));
        if (!IsSinglePieceCode(maBo))
        {
            string boCai = Value(row, "bocai_tv");
            if (boCai.Length > 0)
                description += (description.Length > 0 ? " " : "") + boCai;
        }

        string kichThuoc = BuildSize(row);
        if (kichThuoc.Length > 0)
            description += (description.Length > 0 ? " " : "") + kichThuoc;

        const string suffix = "hàng mới 100% không nhãn hiệu";
        description += (description.Length > 0 ? " " : "") + suffix;
        return description.Trim();
    }

    public static string BuildInvoiceDescription(DataRow row)
    {
        var parts = new List<string>();
        Add(parts, row, "chucnang_tv");
        Add(parts, row, "chungloai_tv");

        string description = string.Join(" ", parts.ToArray());
        string phuKien = Value(row, "phukien_tv");
        if (phuKien.Length > 0)
            description += (description.Length > 0 ? " + " : "") + phuKien;

        return description.Trim();
    }

    private static string BuildSize(DataRow row)
    {
        decimal l, w, h;
        if (!TryDecimal(row, "l_cm", out l) && !TryDecimal(row, "w_cm", out w) && !TryDecimal(row, "h_cm", out h))
            return "";

        TryDecimal(row, "l_cm", out l);
        TryDecimal(row, "w_cm", out w);
        TryDecimal(row, "h_cm", out h);
        if (l == 0 && w == 0 && h == 0)
            return "";

        return string.Format(CultureInfo.InvariantCulture, "KT {0:0.0}x{1:0.0}x{2:0.0}H(cm)", l, w, h);
    }

    private static bool TryDecimal(DataRow row, string column, out decimal value)
    {
        value = 0;
        if (!row.Table.Columns.Contains(column) || row[column] == DBNull.Value)
            return false;
        return decimal.TryParse(row[column].ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value)
            || decimal.TryParse(row[column].ToString(), out value);
    }

    private static void Add(List<string> parts, DataRow row, string column)
    {
        string value = Value(row, column);
        if (value.Length > 0)
            parts.Add(value);
    }

    private static string Value(DataRow row, string column)
    {
        if (row == null || !row.Table.Columns.Contains(column) || row[column] == DBNull.Value)
            return "";
        return Normalize(row[column]);
    }

    private static string Normalize(object value)
    {
        return value == null ? "" : value.ToString().Trim();
    }

    private static string GetSetCode(string maSanPham)
    {
        if (string.IsNullOrWhiteSpace(maSanPham) || maSanPham.Length < 11)
            return "";
        return maSanPham.Substring(9, 2).Trim().ToUpperInvariant();
    }

    private static bool IsSinglePieceCode(string maBo)
    {
        int n;
        return int.TryParse(maBo, out n) && n >= 1 && n <= 7;
    }
}
