using System;
using System.Collections.Generic;

// Regression/spec tests (chưa có runner mặc định trong repository WebForms).
// Phần mã C# này có thể gọi từ runner test độc lập; không chạy trên production.
public static class BoCaiPieceCountTests
{
    private static string ProductCode(string boCaiCode)
    {
        return "PRODUCT00" + boCaiCode + "TAIL"; // ký tự thứ 10-11 là mã Bộ/Cái
    }

    private static void Expect(string code, int expected, IDictionary<string, int> xCounts)
    {
        int actual = BoCaiPieceCount.GetPiecesPerUnit(ProductCode(code), xCounts);
        if (actual != expected)
            throw new Exception("Mã " + code + ": expected " + expected + ", actual " + actual);
    }

    public static void RunAll()
    {
        // Dữ liệu mô phỏng số DÒNG chi tiết mã cái của từng X thuộc bộ S bất kỳ.
        var xCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) {
            { "X1", 2 }, { "X2", 2 }, { "X3", 2 },
            { "X4", 3 }, { "X5", 3 }, { "X6", 4 }
        };

        // Các mã Cái 01-07 vẫn quy đổi 1.
        for (int i = 1; i <= 7; i++)
            Expect(i.ToString("00"), 1, xCounts);

        // Chỉ S/L/B theo quy tắc cũ giữ giá trị số trong mã.
        foreach (char prefix in new[] { 'S', 'L', 'B' })
            for (int i = 1; i <= 7; i++)
                Expect(prefix.ToString() + i, i, xCounts);

        // X1 thuộc S6 có hai dòng 02,03 với cột số lượng trống: 2 cái.
        // X1 thuộc S4 hoặc S5 cũng không cần biết chỉ số S để tra số dòng.
        Expect("X1", 2, xCounts);
        Expect("X2", 2, xCounts);
        Expect("X3", 2, xCounts);
        Expect("X4", 3, xCounts);
        Expect("X5", 3, xCounts);
        Expect("X6", 4, xCounts);

        // Số cái X lấy từ số dòng dữ liệu, KHÔNG được gán cứng 2/3/4:
        xCounts["X1"] = 3;
        Expect("X1", 3, xCounts);
        xCounts["X1"] = 2;

        Expect("ZZ", 1, xCounts);
        if (BoCaiPieceCount.GetPiecesPerUnit(null, xCounts) != 1
            || BoCaiPieceCount.GetPiecesPerUnit("SHORT", xCounts) != 1)
            throw new Exception("Mã rỗng/ngắn phải trả hệ số mặc định 1.");

        if (BoCaiPieceCount.GetTotalPieces(ProductCode("X1"), 10, xCounts) != 20
            || BoCaiPieceCount.GetTotalPieces(ProductCode("X6"), 10, xCounts) != 40
            || BoCaiPieceCount.GetTotalPieces(ProductCode("01"), 10, xCounts) != 10)
            throw new Exception("Công thức tổng số lượng cái sai.");

        // Không đoán hệ số nếu thiếu hoặc không có dòng chi tiết.
        xCounts.Remove("X2");
        bool missingRaised = false;
        try { BoCaiPieceCount.GetPiecesPerUnit(ProductCode("X2"), xCounts); }
        catch (InvalidOperationException) { missingRaised = true; }
        if (!missingRaised)
            throw new Exception("X2 thiếu cấu tạo phải báo lỗi, không gán hệ số cứng.");
    }
}
