namespace Inventory;

public class StockCounter
{
    private readonly object _sync = new();
    private int _total;

    public int Total
    {
        get { lock (_sync) { return _total; } }
    }

    public void Add(params int[] quantities)
    {
        lock (_sync)
        {
            foreach (var quantity in quantities) _total += quantity;
        }
    }
}
