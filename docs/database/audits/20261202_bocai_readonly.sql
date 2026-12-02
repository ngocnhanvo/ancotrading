-- AncoTrading / DB TEST: khảo sát cấu tạo Bộ/Cái theo (ma_bo, ma_bo_cha).
-- Chỉ SELECT; KHÔNG thay đổi dữ liệu. Chưa chạy trực tiếp trên SQL Server test.
-- Nguồn nghiệp vụ: xác nhận của người quản lý từ màn hình Bộ/Cái 02/12/2026:
--    X1 thuộc S6 có hai dòng md_bo_detail '02', '03', soluong đang để trống.
--    Hai dòng này là 2 cái (không phải 0). X1 thuộc S5/S4 có bản ghi
--    master riêng; KHÔNG gộp chi tiết của các X1 thuộc bộ cha khác nhau.
-- Chi tiết trên màn hình Controllers/Md_bo_chitietController.ashx
-- lấy theo md_bo_id (cateId), không lọc hoatdong ở hàm load().
SET NOCOUNT ON;

-- 1. Bằng chứng cụ thể: X1/S6, X1/S5 và X1/S4 là các master riêng.
--    Cột so_luong_trong_db NULL được hiển thị rõ để phân biệt với 0.
SELECT b.md_bo_id,
       b.ma_bo,
       b.ma_bo_cha,
       b.ten_bo,
       d.md_bo_detail AS ma_cai,
       d.soluong AS so_luong_trong_db,
       d.hoatdong AS trang_thai_chi_tiet,
       CASE WHEN d.md_bo_chitiet_id IS NULL THEN 0
            WHEN d.soluong IS NULL THEN 1
            ELSE d.soluong END AS so_cai_theo_dong
FROM dbo.md_bo AS b
LEFT JOIN dbo.md_bo_chitiet AS d ON d.md_bo_id = b.md_bo_id
WHERE b.ma_bo = 'X1' AND b.ma_bo_cha IN ('S6', 'S5', 'S4')
ORDER BY b.ma_bo_cha DESC, b.md_bo_id, d.md_bo_detail;

-- 2. Thống kê TỪNG master. COUNT(d.id) đếm số dòng mã cái
--    kể cả d.soluong IS NULL. Không dùng SUM(ISNULL(d.soluong, 0))
--    vì sẽ cho kết quả 0 ở ví dụ X1/S6.
--    Hai số đo: tất cả dòng mà UI load() trả về, và dòng hoatdong=1.
SELECT b.md_bo_id,
       b.ma_bo,
       b.ma_bo_cha,
       b.ten_bo,
       COUNT(d.md_bo_chitiet_id) AS so_dong_ma_cai_ui,
       SUM(CASE WHEN d.md_bo_chitiet_id IS NOT NULL AND d.hoatdong = 1
                THEN 1 ELSE 0 END) AS so_dong_hoat_dong,
       SUM(CASE WHEN d.md_bo_chitiet_id IS NULL THEN 0
                WHEN d.soluong IS NULL THEN 1
                ELSE d.soluong END) AS tong_cai_moi_dong_null_la_1,
       SUM(CASE WHEN d.md_bo_chitiet_id IS NOT NULL AND d.soluong IS NULL
                THEN 1 ELSE 0 END) AS so_dong_soluong_null
FROM dbo.md_bo AS b
LEFT JOIN dbo.md_bo_chitiet AS d ON d.md_bo_id = b.md_bo_id
WHERE b.hoatdong = 1
GROUP BY b.md_bo_id, b.ma_bo, b.ma_bo_cha, b.ten_bo
ORDER BY b.ma_bo_cha, b.ma_bo, b.md_bo_id;

-- 3. So sánh cấu tạo cấp trực tiếp với hệ số trong BÁO GIÁ.
--    Đây chỉ là đối chiếu X1-X6: chưa tự động thay thế hệ số in bởi count.
--    Nếu có dòng d.soluong > 1 cần xác nhận cách tính trước khi triển khai.
WITH BoX AS (
    SELECT b.md_bo_id, b.ma_bo, b.ma_bo_cha, b.ten_bo,
           COUNT(d.md_bo_chitiet_id) AS so_dong,
           SUM(CASE WHEN d.md_bo_chitiet_id IS NULL THEN 0
                    WHEN d.soluong IS NULL THEN 1
                    ELSE d.soluong END) AS tong_cai,
           CASE WHEN b.ma_bo IN ('X1', 'X2', 'X3') THEN 2
                WHEN b.ma_bo IN ('X4', 'X5') THEN 3
                WHEN b.ma_bo = 'X6' THEN 4 END AS he_so_bao_gia
    FROM dbo.md_bo AS b
    LEFT JOIN dbo.md_bo_chitiet AS d ON d.md_bo_id = b.md_bo_id
    WHERE b.ma_bo IN ('X1', 'X2', 'X3', 'X4', 'X5', 'X6')
      AND b.hoatdong = 1
    GROUP BY b.md_bo_id, b.ma_bo, b.ma_bo_cha, b.ten_bo
)
SELECT md_bo_id, ma_bo, ma_bo_cha, ten_bo,
       so_dong, tong_cai, he_so_bao_gia,
       CASE WHEN tong_cai = he_so_bao_gia THEN 'KHOP'
            ELSE 'KHAC' END AS doi_chieu
FROM BoX
ORDER BY CASE WHEN tong_cai = he_so_bao_gia THEN 1 ELSE 0 END,
         ma_bo, ma_bo_cha, md_bo_id;

-- 4. Kiểm tra có nhiều master trùng đúng cặp (ma_bo, ma_bo_cha) hay không.
--    Trùng ma_bo NHƯNG KHÁC ma_bo_cha là hợp lệ theo quy tắc mới xác nhận.
SELECT ma_bo, ma_bo_cha, COUNT(*) AS so_master
FROM dbo.md_bo
WHERE hoatdong = 1
GROUP BY ma_bo, ma_bo_cha
HAVING COUNT(*) > 1
ORDER BY so_master DESC, ma_bo, ma_bo_cha;

-- 5. Phân bố mã Bộ/Cái ở vị trí 10-11 của mã sản phẩm.
--    Cách xác định ngữ cảnh S4/S5/S6 của mã hàng hiện CHƯA được kiểm chứng.
SELECT TOP (100)
       CASE WHEN LEN(sp.ma_sanpham) >= 11
            THEN UPPER(SUBSTRING(sp.ma_sanpham, 10, 2)) ELSE '(SHORT)' END AS code_bocai,
       COUNT(*) AS so_san_pham
FROM dbo.md_sanpham AS sp
WHERE sp.hoatdong = 1
GROUP BY CASE WHEN LEN(sp.ma_sanpham) >= 11
              THEN UPPER(SUBSTRING(sp.ma_sanpham, 10, 2)) ELSE '(SHORT)' END
ORDER BY so_san_pham DESC, code_bocai;
