using System;

/// <summary>
/// Hệ số quy đổi số cái theo hai ký tự thứ 10-11 của mã hàng AncoTrading.
/// Đồng bộ với quy tắc đã dùng trong mẫu In Tờ khai Hải quan.
/// </summary>
public static class BoCaiPieceCount
{
    public static int GetPiecesPerUnit(string maSanPham)
    {
        if (string.IsNullOrEmpty(maSanPham) || maSanPham.Length < 11)
            return 1;

        string ma = maSanPham.Substring(9, 2).ToUpperInvariant();

        // Các mã cái đơn lẻ 01-07 và mã không được nhận diện: 1 cái.
        if ((ma[0] == 'S' || ma[0] == 'B' || ma[0] == 'L')
            && ma[1] >= '1' && ma[1] <= '7')
        {
            return ma[1] - '0';
        }

        switch (ma)
        {
            case "X1":
            case "X2":
            case "X3":
                return 2;
            case "X4":
            case "X5":
                return 3;
            case "X6":
                return 4;
            default:
                return 1;
        }
    }

    public static double GetTotalPieces(string maSanPham, double soLuong)
    {
        // Không làm tròn ngầm số lượng; giữ chính xác phép nhân theo dữ liệu nguồn.
        return soLuong * GetPiecesPerUnit(maSanPham);
    }
}
