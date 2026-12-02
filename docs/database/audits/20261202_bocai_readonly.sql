-- AncoTrading / DB test: đối chiếu danh mục Bộ/Cái với quy tắc in Hải quan.
-- Chỉ SELECT, không thay đổi dữ liệu. Chưa chạy trên database thật.
-- Giữ các truy vấn tách biệt: chưa xác nhận md_bo_detail luôn tham chiếu mã bộ con.
SET NOCOUNT ON;

-- 1. Tổng số thành phần cấp trực tiếp của từng bộ còn hoạt động.
-- Không được coi tổng này luôn là tổng số cái cuối cùng nếu bộ chứa bộ con.
SELECT TOP (200)
       b.md_bo_id,
       b.ma_bo,
       b.ma_bo_cha,
       b.ten_bo,
       COUNT(d.md_bo_chitiet_id) AS so_dong_thanh_phan_con_hoat_dong,
       SUM(CASE WHEN d.md_bo_chitiet_id IS NULL THEN 0 ELSE ISNULL(d.soluong, 0) END)
           AS tong_so_luong_cap_truc_tiep
FROM dbo.md_bo AS b
LEFT JOIN dbo.md_bo_chitiet AS d
    ON d.md_bo_id = b.md_bo_id AND d.hoatdong = 1
WHERE b.hoatdong = 1
GROUP BY b.md_bo_id, b.ma_bo, b.ma_bo_cha, b.ten_bo
ORDER BY b.ma_bo, b.ma_bo_cha;

-- 2. Mã bộ trùng trong master (nếu có, không được JOIN theo mã mà không giới hạn).
SELECT ma_bo, COUNT(*) AS so_dong
FROM dbo.md_bo
WHERE hoatdong = 1 AND NULLIF(LTRIM(RTRIM(ma_bo)), '') IS NOT NULL
GROUP BY ma_bo
HAVING COUNT(*) > 1
ORDER BY so_dong DESC, ma_bo;

-- 3. Khảo sát mã 'Thuộc bộ' có tồn tại trong danh mục mã bộ cha hay không.
-- Kết quả không đủ để khẳng định quan hệ lồng nhau có tính nhân số lượng.
SELECT TOP (100) b.ma_bo, b.ma_bo_cha, b.ten_bo
FROM dbo.md_bo AS b
WHERE b.hoatdong = 1
  AND NULLIF(LTRIM(RTRIM(b.ma_bo_cha)), '') IS NOT NULL
  AND NOT EXISTS (
      SELECT 1 FROM dbo.md_bo AS parent
      WHERE parent.hoatdong = 1 AND parent.ma_bo = b.ma_bo_cha
  )
ORDER BY b.ma_bo;

-- 4. Các mã 'Mã cái' có thể khớp với một mã bộ khác.
-- Chỉ là ứng viên quan hệ cấu tạo lồng, KHÔNG tự động nhân tổng hay sửa danh mục.
SELECT TOP (100)
       parent.ma_bo AS ma_bo_hien_tai,
       detail.md_bo_detail AS ma_cai_thanh_phan,
       detail.soluong,
       child.ma_bo AS ma_bo_trung_ma_cai
FROM dbo.md_bo_chitiet AS detail
INNER JOIN dbo.md_bo AS parent ON parent.md_bo_id = detail.md_bo_id
INNER JOIN dbo.md_bo AS child ON child.ma_bo = detail.md_bo_detail
WHERE detail.hoatdong = 1 AND parent.hoatdong = 1 AND child.hoatdong = 1
ORDER BY parent.ma_bo, detail.md_bo_detail;

-- 5. Phân bố mã Bộ/Cái tại ký tự thứ 10-11 của mã sản phẩm.
-- Đây là cách lấy mã của hàm LaySLCaiChoTungMaHang(); chưa khẳng định khớp md_bo.ma_bo.
SELECT TOP (100)
       CASE WHEN LEN(sp.ma_sanpham) >= 11
            THEN UPPER(SUBSTRING(sp.ma_sanpham, 10, 2)) ELSE '(SHORT)' END AS code_bocai,
       COUNT(*) AS so_san_pham
FROM dbo.md_sanpham AS sp
WHERE sp.hoatdong = 1
GROUP BY CASE WHEN LEN(sp.ma_sanpham) >= 11
              THEN UPPER(SUBSTRING(sp.ma_sanpham, 10, 2)) ELSE '(SHORT)' END
ORDER BY so_san_pham DESC, code_bocai;
