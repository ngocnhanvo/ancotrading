-- AncoTrading / DB TEST: đối chiếu cấu tạo X1-X6 bằng số DÒNG Mã cái.
-- CHỈ SELECT. Chưa chạy trên SQL Server thực tế.
-- Quy tắc chủ hệ thống xác nhận 02/12/2026:
-- X1 thuộc S bất kỳ (S4, S5, S6...) đều được; không cần biết S mấy.
-- Lấy MỘT md_bo_id của ma_bo = 'X1' và ma_bo_cha LIKE 'S%'.
-- Hệ số số cái = COUNT(md_bo_chitiet_id) của đúng md_bo_id đó.
-- KHÔNG SUM(soluong); trường này trống nhưng dòng mã cái vẫn tính 1 cái.
-- Master/Detail hiện tại đều không lọc hoatdong ở hàm load(); giữ nguyên
-- điều kiện số dòng để khớp giao diện người dùng.
SET NOCOUNT ON;

-- 1. Nhìn rõ dữ liệu gốc X1 thuộc những bộ S nào và mã cái của từng master.
SELECT b.md_bo_id, b.ma_bo, b.ma_bo_cha, b.ten_bo,
       d.md_bo_chitiet_id, d.md_bo_detail AS ma_cai,
       d.soluong AS so_luong_trong_db,
       d.hoatdong AS hoatdong_chitiet
FROM dbo.md_bo AS b
LEFT JOIN dbo.md_bo_chitiet AS d ON d.md_bo_id = b.md_bo_id
WHERE b.ma_bo = 'X1' AND b.ma_bo_cha LIKE 'S%'
ORDER BY b.ma_bo_cha, b.md_bo_id, d.md_bo_detail;

-- 2. Đếm số dòng mã cái theo TỪNG master (để quan sát, không cộng các master).
SELECT b.ma_bo, b.ma_bo_cha, b.md_bo_id, b.ten_bo,
       COUNT(d.md_bo_chitiet_id) AS so_dong_ma_cai
FROM dbo.md_bo AS b
LEFT JOIN dbo.md_bo_chitiet AS d ON d.md_bo_id = b.md_bo_id
WHERE b.ma_bo IN ('X1','X2','X3','X4','X5','X6')
  AND b.ma_bo_cha LIKE 'S%'
GROUP BY b.ma_bo, b.ma_bo_cha, b.md_bo_id, b.ten_bo
ORDER BY b.ma_bo, b.ma_bo_cha, b.md_bo_id;

-- 3. Chính xác truy vấn mà helper dùng: lấy một master X thuộc S bất kỳ,
-- ưu tiên master có ít nhất 1 dòng, sau đó đếm số dòng detail của master đó.
WITH Bundles AS (
    SELECT b.ma_bo, b.md_bo_id, b.ma_bo_cha,
           ROW_NUMBER() OVER (
               PARTITION BY b.ma_bo
               ORDER BY CASE WHEN EXISTS (
                   SELECT 1 FROM dbo.md_bo_chitiet AS d WHERE d.md_bo_id = b.md_bo_id
               ) THEN 0 ELSE 1 END,
               b.ma_bo_cha, b.md_bo_id
           ) AS rn
    FROM dbo.md_bo AS b
    WHERE b.ma_bo IN ('X1','X2','X3','X4','X5','X6')
      AND b.ma_bo_cha LIKE 'S%'
)
SELECT b.ma_bo, b.ma_bo_cha, b.md_bo_id,
       COUNT(d.md_bo_chitiet_id) AS so_cai_mot_don_vi
FROM Bundles AS b
LEFT JOIN dbo.md_bo_chitiet AS d ON d.md_bo_id = b.md_bo_id
WHERE b.rn = 1
GROUP BY b.ma_bo, b.ma_bo_cha, b.md_bo_id
ORDER BY b.ma_bo;

-- 4. Chỉ để phát hiện sai lệch dữ liệu giữa các bộ S (không bắt buộc
-- ghép với S số mấy để tính khi các bộ S đều có cấu tạo giống nhau).
WITH Counts AS (
    SELECT b.ma_bo, b.ma_bo_cha, b.md_bo_id,
           COUNT(d.md_bo_chitiet_id) AS so_dong_ma_cai
    FROM dbo.md_bo AS b
    LEFT JOIN dbo.md_bo_chitiet AS d ON d.md_bo_id = b.md_bo_id
    WHERE b.ma_bo IN ('X1','X2','X3','X4','X5','X6')
      AND b.ma_bo_cha LIKE 'S%'
    GROUP BY b.ma_bo, b.ma_bo_cha, b.md_bo_id
)
SELECT ma_bo,
       MIN(so_dong_ma_cai) AS nho_nhat,
       MAX(so_dong_ma_cai) AS lon_nhat,
       COUNT(*) AS so_bo_S
FROM Counts
GROUP BY ma_bo
HAVING MIN(so_dong_ma_cai) <> MAX(so_dong_ma_cai);

-- 5. Phân bố mã Bộ/Cái lấy từ ký tự 10-11 của mã sản phẩm.
SELECT TOP (100)
       CASE WHEN LEN(sp.ma_sanpham) >= 11
            THEN UPPER(SUBSTRING(sp.ma_sanpham, 10, 2)) ELSE '(SHORT)' END AS code_bocai,
       COUNT(*) AS so_san_pham
FROM dbo.md_sanpham AS sp
WHERE sp.hoatdong = 1
GROUP BY CASE WHEN LEN(sp.ma_sanpham) >= 11
              THEN UPPER(SUBSTRING(sp.ma_sanpham, 10, 2)) ELSE '(SHORT)' END
ORDER BY so_san_pham DESC, code_bocai;
