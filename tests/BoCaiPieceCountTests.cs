using System;

// Bộ test có thể gọi bằng một runner C# trên môi trường test.
// Repository WebForms cũ chưa có test runner mặc định; không gọi file này từ production.
public static class BoCaiPieceCountTests
{
    private static string ProductCode(string boCaiCode)
    {
        return "PRODUCT00" + boCaiCode + "TAIL"; // ký tự 10-11 là Bộ/Cái
    }

    private static void Expect(string code, int expected)
    {
        int actual = BoCaiPieceCount.GetPiecesPerUnit(ProductCode(code));
        if (actual != expected)
            throw new Exception("Mã " + code + ": expected " + expected + ", actual " + actual);
    }

    public static void RunAll()
    {
        // Hàng cái riêng lẻ: mã số 01-07 không đồng nghĩa bộ 2-7.
        for (int i = 1; i <= 7; i++)
            Expect(i.ToString("00"), 1);

        // S/L/B: đúng hệ số của quy tắc đã dùng trong mẫu Tờ khai.
        foreach (char prefix in new[] { 'S', 'L', 'B' })
            for (int i = 1; i <= 7; i++)
                Expect(prefix.ToString() + i, i);

        Expect("X1", 2);
        Expect("X2", 2);
        Expect("X3", 2);
        Expect("X4", 3);
        Expect("X5", 3);
        Expect("X6", 4);

        Expect("ZZ", 1);
        if (BoCaiPieceCount.GetPiecesPerUnit(null) != 1
            || BoCaiPieceCount.GetPiecesPerUnit("SHORT") != 1)
            throw new Exception("Mã rỗng/ngắn phải trả hệ số mặc định 1.");

        if (BoCaiPieceCount.GetTotalPieces(ProductCode("B3"), 10) != 30
            || BoCaiPieceCount.GetTotalPieces(ProductCode("X6"), 10) != 40
            || BoCaiPieceCount.GetTotalPieces(ProductCode("01"), 10) != 10)
            throw new Exception("Công thức tổng số lượng cái sai.");
    }
}
