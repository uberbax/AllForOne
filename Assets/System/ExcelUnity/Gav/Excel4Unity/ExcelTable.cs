using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using OfficeOpenXml;
using System.Text;
using System.Globalization;

public class ExcelTable
{
    private Dictionary <int, Dictionary<int, ExcelTableCell>> cells = new Dictionary<int, Dictionary<int, ExcelTableCell>>();

    public string TableName;
    public int NumberOfRows;
    public int NumberOfColumns;

    public Vector2 Position;

    public ExcelTable()
    {

    }

    public ExcelTable(ExcelWorksheet sheet)
    {
        TableName = sheet.Name;
	if (sheet.Dimension != null)
	{
		NumberOfRows = sheet.Dimension.Rows;
		NumberOfColumns = sheet.Dimension.Columns;
	}
	else
	{
		//empty Sheet
		NumberOfRows = 0;
		NumberOfColumns = 0;
	}
        for (int row = 1; row <= NumberOfRows; row++)
        {
            var rowCells = new Dictionary<int, ExcelTableCell>(NumberOfColumns);
            for (int column = 1; column <= NumberOfColumns; column++)
            {
                object value = sheet.GetValue(row, column);
                string text = value is double number
                    ? number.ToString(CultureInfo.InvariantCulture)
                    : value?.ToString() ?? string.Empty;
                rowCells.Add(column, new ExcelTableCell(row, column, text));
            }
            cells.Add(row, rowCells);
        }
    }

    public ExcelTableCell SetValue(int row, int column, string value)
    {
		CorrectSize(row, column);
        if (!cells.ContainsKey(row))
        {
            cells[row] = new Dictionary<int, ExcelTableCell>();
        }
        if (cells[row].ContainsKey(column))
        {
            cells[row][column].Value = value;

            return cells[row][column];
        }
        else
        {
            ExcelTableCell cell = new ExcelTableCell(row, column, value);
            cells[row][column] = cell;
            return cell;
        }
    }

    public object GetValue(int row, int column)
    {
        ExcelTableCell cell = GetCell(row, column);
        if (cell != null)
        {
            return cell.Value;
        }
        else
        {
            return SetValue(row, column, "").Value;
        }
    }

    public ExcelTableCell GetCell(int row, int column)
    {
        if (cells.ContainsKey(row))
        {
            if (cells[row].ContainsKey(column))
            {
                return cells[row][column];
            }
        }
        return null;
    }

    public void CorrectSize(int row, int column)
    {
        NumberOfRows = Mathf.Max(row, NumberOfRows);
        NumberOfColumns = Mathf.Max(column, NumberOfColumns);
    }

    public void SetCellTypeRow(int rowIndex, ExcelTableCellType type)
    {
        for (int column = 1; column <= NumberOfColumns; column++)
        {
            ExcelTableCell cell = GetCell(rowIndex, column);
            if (cell != null)
            {
                cell.Type = type;
            }
        }
    }

    public void SetCellTypeColumn(int columnIndex, ExcelTableCellType type, List<string> values = null)
    {
        for (int row = 1; row <= NumberOfRows; row++)
        {
            ExcelTableCell cell = GetCell(row, columnIndex);
            if (cell != null)
            {
                cell.Type = type;
                if (values != null)
                {
                    cell.ValueSelected = values;
                }
            }
        }
    }

    public void ShowLog() {
        string msg = "";
        for (int row = 1; row <= NumberOfRows; row++)
        {
            for (int column = 1; column <= NumberOfColumns; column++)
            {
                msg += string.Format("{0} ", GetValue(row, column));
            }
            msg += "\n";
        }
        Debug.Log(msg);
    }

    public string ToTSV()
    {

        var res = new StringBuilder();
        
        for (int row = 1; row <= NumberOfRows; row++)
        {
            for (int column = 1; column <= NumberOfColumns; column++)
            {
                var yy = GetValue(row, column);
                
                if ((yy == null || yy.ToString() == "") && column == 1)
                    break;
                
                //if (yy == null || yy.ToString() == "")
                //    continue;
                
                if (column != 1)
                    res.Append('\t');
                
                res.AppendFormat("{0}", yy);
            }
            res.Append('\n');
        }
        
        

        return res.ToString();
    }


}
