using System;
using System.Collections.Generic;
using System.Data;

public static class AncoPrintProductHelper
{
    public static Dictionary<string, int> LoadPieceCountMap()
    {
        Dictionary<string, int> result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        DataTable dt = mdbc.GetData(@"
  select
      b.ma_bo,
      b.ma_bo_cha,
      b.md_bo_id,
      count(d.md_bo_chitiet_id) as so_cai
  from md_bo b
      left join md_bo_chitiet d on d.md_bo_id = b.md_bo_id
  group by
      b.ma_bo,
      b.ma_bo_cha,
      b.md_bo_id
  order by
      b.ma_bo,
      b.ma_bo_cha,
      b.md_bo_id
        ");

        foreach (DataRow row in dt.Rows)
        {
  string code = Safe(row["ma_bo"]);
  int count = 0;
  int.TryParse(Safe(row["so_cai"]), out count);

  if (code.Length > 0 && count > 0 && !result.ContainsKey(code))
      result.Add(code, count);
        }

        return result;
    }

    public static int GetPiecesPerProduct(
        string productCode,
        IDictionary<string, int> pieceCountBySet,
        string unitLabel)
    {
        if (IsPieceUnit(unitLabel))
  return 1;

        string setCode = GetProductUnitCode(productCode);
        int count;
        if (pieceCountBySet != null
  && pieceCountBySet.TryGetValue(setCode, out count)
  && count > 0)
        {
  return count;
        }

        return 1;
    }

    public static string BuildCustomsDescription(DataRow row)
    {
        string description = JoinParts(
  Value(row, "chucnang_tv"),
  Value(row, "chungloai_tv"),
  Value(row, "kieudang_tv"));

        string accessory = Value(row, "phukien_tv");
        if (accessory.Length > 0)
  description = Append(description, accessory);

        string unitLabel = Value(row, "bocai_tv");
        if (unitLabel.Length > 0 && !IsPieceUnit(unitLabel))
  description = Append(description, unitLabel.ToLowerInvariant());

        string size = Value(row, "kichthuoc_sp");
        if (size.Length > 0)
  description = Append(description, "KT " + size);

        return Append(description, "h\u00e0ng m\u1edbi 100%");
    }

    public static string BuildInvoiceDescription(DataRow row)
    {
        string description = JoinParts(
  Value(row, "chucnang_tv"),
  Value(row, "chungloai_tv"));

        string accessory = Value(row, "phukien_tv");
        if (accessory.Length > 0)
  description = Append(description, accessory);

        return description;
    }

    // Only strip a standalone '+' used as a separator between printed name parts.
    // Keep real product text such as A+B or C++, and never modify stored data.
    public static string RemovePrintedNameJoinPlus(string description)
    {
        return System.Text.RegularExpressions.Regex.Replace(
            description ?? string.Empty,
            @"(?<=\S)\s+\+\s+(?=\S)",
            " ");
    }

    private static bool IsPieceUnit(string unitLabel)
    {
        return string.Equals(
  Safe(unitLabel),
  "C\u00e1i",
  StringComparison.OrdinalIgnoreCase);
    }

    private static string GetProductUnitCode(string productCode)
    {
        string code = Safe(productCode);
        if (code.Length < 11)
  return string.Empty;

        return code.Substring(9, 2).ToUpperInvariant();
    }

    private static string Value(DataRow row, string columnName)
    {
        if (row == null
  || row.Table == null
  || !row.Table.Columns.Contains(columnName)
  || row.IsNull(columnName))
        {
  return string.Empty;
        }

        return Safe(row[columnName]);
    }

    private static string Safe(object value)
    {
        return value == null || value == DBNull.Value
  ? string.Empty
  : value.ToString().Trim();
    }

    private static string JoinParts(params string[] values)
    {
        string result = string.Empty;
        if (values == null)
  return result;

        foreach (string value in values)
  result = Append(result, Safe(value));

        return result;
    }

    private static string Append(string current, string value)
    {
        string clean = Safe(value);
        if (clean.Length == 0)
  return Safe(current);

        string prefix = Safe(current);
        return prefix.Length == 0 ? clean : prefix + " " + clean;
    }
}