#nullable enable
namespace Lib.Utils.Solids;

/// <summary>Groups of numbers that can be joined. The smallest number of a group stands for it.</summary>
internal sealed class DisjointSets
{
    public void Reset(int count)
    {
        if (_parents.Length < count)
            _parents = new int[count];

        for (var index = 0; index < count; index++)
            _parents[index] = index;
    }

    public int Find(int index)
    {
        while (_parents[index] != index)
        {
            _parents[index] = _parents[_parents[index]];
            index = _parents[index];
        }

        return index;
    }

    public void Join(int a, int b)
    {
        a = Find(a);
        b = Find(b);
        if (a < b)
        {
            _parents[b] = a;
        }
        else
        {
            _parents[a] = b;
        }
    }

    private int[] _parents = [];
}
