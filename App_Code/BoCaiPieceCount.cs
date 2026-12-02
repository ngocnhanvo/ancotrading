using System;
using System.Collections.Generic;
using System.Data;

/// <summary>
/// Quy đổi số cái theo mã Bộ/Cái tại ký tự 10-11 của mã sản phẩm.
/// X1-X6: lấy số dòng Mã cái từ một cấu hình X tương ứng thuộc BẤT KỲ bộ S.
/// Không phân biệt S4/S5/S6, không cộng các bản ghi master cùng mã X,
/// và KHÔNG cộng cột md_bo_chitiet.soluong (cột này có thể để trống).
/// </summary>
public static class BoCaiPieceCount
{
    /// <summary>
    /// Nạp hệ số X1-X6 một lần cho mỗi bản in, không truy vấn SQL ở từng dòng hàng.
    /// Dùng một master X thuộc nhóm S có detail, chọn ổn định theo mã bộ cha/ID.
    /// Controller lưới chi tiết hiện không lọc trạng thái hoatdong; COUNT tương ứng
    /// tổng số dòng người dùng thấy khi chọn đúng master.
    /// </summary>
    public static Dictionary<string, int> LoadXPieceCountsUnderAnyS()
    {
        const string sql = @"
            WITH Bundles AS (
                SELECT b.ma_bo, b.md_bo_id,
                       ROW_NUMBER() OVER (
                           PARTITION BY b.ma_bo
                           ORDER BY CASE WHEN EXISTS (
                                    SELECT 1 FROM md_bo_chitiet d WHERE d.md_bo_id = b.md_bo_id
                                ) THEN 0 ELSE 1 END,
                                b.ma_bo_cha, b.md_bo_id
                       ) AS rn
                FROM md_bo b
                WHERE b.ma_bo IN ('X1','X2','X3','X4','X5','X6')
                  AND b.ma_bo_cha LIKE 'S%'
            )
            SELECT b.ma_bo, COUNT(d.md_bo_chitiet_id) AS so_dong_cai
            FROM Bundles b
            LEFT JOIN md_bo_chitiet d ON d.md_bo_id = b.md_bo_id
            WHERE b.rn = 1
            GROUP BY b.ma_bo";

        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        DataTable table = mdbc.GetData(sql);
        foreach (DataRow row in table.Rows)
        {
            counts[row["ma_bo"].ToString()] = Convert.ToInt32(row["so_dong_cai"]);
        }
        return counts;
    }

    public static int GetPiecesPerUnit(string maSanPham, IDictionary<string, int> xPieceCounts)
    {
        if (string.IsNullOrEmpty(maSanPham) || maSanPham.Length < 11)
            return 1;

        string ma = maSanPham.Substring(9, 2).ToUpperInvariant();

        // X1-X6: đếm đúng số dòng mã cái của một master X thuộc bộ S bất kỳ.
        if (ma[0] == 'X' && ma[1] >= '1' && ma[1] <= '6')
        {
            int count;
            if (xPieceCounts == null
                || !xPieceCounts.TryGetValue(ma, out count)
                || count <= 0)
            {
                throw new InvalidOperationException(
                    "Không tìm thấy cấu tạo Bộ/Cái có ít nhất một dòng Mã cái cho "
                    + ma + " thuộc bộ S. Cần kiểm tra danh mục Bộ/Cái trên DB test.");
            }
            return count;
        }

        // Các bộ S/L/B theo quy tắc cũ của Tờ khai HQ, không thay đổi ở bước này.
        if ((ma[0] == 'S' || ma[0] == 'B' || ma[0] == 'L')
            && ma[1] >= '1' && ma[1] <= '7')
            return ma[1] - '0';

        // Mã cái 01-07 và mã không được nhận diện: một cái.
        return 1;
    }

    public static double GetTotalPieces(string maSanPham, double soLuong,
                                        IDictionary<string, int> xPieceCounts)
    {
        return soLuong * GetPiecesPerUnit(maSanPham, xPieceCounts);
    }
}
