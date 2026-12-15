namespace Warehouse;

public static class Shelves
{
    // Finds the first free slot, row by row, and reports how many rows it looked at.
    public static string Report(bool[][] taken)
    {
        string first = "none";
        int rowsScanned = 0;
        bool found = false;
        for (int row = 0; row < taken.Length && !found; row++)
        {
            rowsScanned++;
            for (int slot = 0; slot < taken[row].Length; slot++)
            {
                if (!taken[row][slot])
                {
                    first = $"{row}/{slot}";
                    found = true;
                    break;
                }
            }
        }
        return $"first free: {first}, rows scanned: {rowsScanned}";
    }
}
