using System.Globalization;
using System.Text;

namespace XUI.Grid;

public partial class XGrid
{
    /// <summary>
    /// Typed sort key: values extracted once into a primitive array (strings rank-compressed).
    /// </summary>
    private sealed partial class SortKey
    {
        private Kind _kind;
        private bool _desc;
        private long[]? _l;
        private double[]? _d;
        private decimal[]? _m;
        private bool[] _null = [];
        private object?[]? _o;
        public object?[]? Boxed;

        public static SortKey Build(int[] idx, int n, Func<int, object?> get, bool desc, bool keepBoxed)
        {
            var k = new SortKey
            {
                _desc = desc,
                _null = new bool[n]
            };
            var vals = new object?[n];
            Type? common = null;
            bool mixed = false;
            foreach (int i in idx)
            {
                var v = get(i);
                if (v == DBNull.Value)
                {
                    v = null;
                }

                vals[i] = v;
                if (v == null)
                {
                    k._null[i] = true;
                    continue;
                }

                var t = v.GetType();
                if (common == null)
                {
                    common = t;
                }
                else if (common != t)
                {
                    mixed = true;
                }
            }

            if (keepBoxed)
            {
                k.Boxed = vals;
            }

            if (mixed || common == null)
            {
                k._kind = Kind.Object;
                k._o = vals;
                return k;
            }

            if (common == typeof(string))
            {
                // rank compression: sort distinct strings once with the culture comparer, compare ints afterwards
                var cmp = StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true);
                var distinct = new HashSet<string>(StringComparer.Ordinal);
                foreach (int i in idx)
                {
                    if (vals[i] is string s)
                    {
                        distinct.Add(s);
                    }
                }

                var sorted = distinct.ToArray();
                Array.Sort(sorted, cmp);
                var rank = new Dictionary<string, long>(sorted.Length, StringComparer.Ordinal);
                long r = 0;
                for (int j = 0; j < sorted.Length; j++)
                {
                    if (j > 0 && cmp.Compare(sorted[j - 1], sorted[j]) != 0)
                    {
                        r++;
                    }

                    rank[sorted[j]] = r;
                }

                k._kind = Kind.Rank;
                k._l = new long[n];
                foreach (int i in idx)
                {
                    if (vals[i] is string s)
                    {
                        k._l[i] = rank[s];
                    }
                }
            }
            else if (common == typeof(double) || common == typeof(float))
            {
                k._kind = Kind.Double;
                k._d = new double[n];
                foreach (int i in idx)
                {
                    if (vals[i] != null)
                    {
                        k._d[i] = Convert.ToDouble(vals[i], CultureInfo.InvariantCulture);
                    }
                }
            }
            else if (common == typeof(decimal))
            {
                k._kind = Kind.Decimal;
                k._m = new decimal[n];
                foreach (int i in idx)
                {
                    if (vals[i] is decimal m)
                    {
                        k._m[i] = m;
                    }
                }
            }
            else if (common.IsEnum || common == typeof(int) || common == typeof(long) || common == typeof(short) || common == typeof(byte) || common == typeof(sbyte)
                     || common == typeof(uint) || common == typeof(ushort) || common == typeof(bool) || common == typeof(char))
            {
                k._kind = Kind.Long;
                k._l = new long[n];
                foreach (int i in idx)
                {
                    if (vals[i] != null)
                    {
                        k._l[i] = vals[i] is bool b
                            ? (b ? 1 : 0)
                            : vals[i] is char ch ? ch : Convert.ToInt64(vals[i], CultureInfo.InvariantCulture);
                    }
                }
            }
            else if (common == typeof(DateTime))
            {
                k._kind = Kind.Long;
                k._l = new long[n];
                foreach (int i in idx)
                {
                    if (vals[i] is DateTime dt)
                    {
                        k._l[i] = dt.Ticks;
                    }
                }
            }
            else
            {
                k._kind = Kind.Object;
                k._o = vals;
            }

            return k;
        }

        /// <summary>
        /// Single-key fast path: sorts a primitive key array natively (no delegate per comparison), then restores
        /// stability by ordering equal-key runs by row index. Nulls sort first ascending, last descending.
        /// </summary>
        public bool TrySortFast(int[] idx)
        {
            int n = idx.Length;
            if (n < 2)
            {
                return true;
            }

            switch (_kind)
            {
                case Kind.Long or Kind.Rank:
                    {
                        var k = new long[n];
                        for (int j = 0; j < n; j++)
                        {
                            int i = idx[j];
                            k[j] = _null[i] ? (_desc ? long.MaxValue : long.MinValue) : _desc ? -_l![i] : _l![i];
                        }

                        Array.Sort(k, idx);
                        Stabilize(k, idx);
                        return true;
                    }

                case Kind.Double:
                    {
                        var k = new double[n];
                        for (int j = 0; j < n; j++)
                        {
                            int i = idx[j];
                            k[j] = _null[i] ? (_desc ? double.MaxValue : double.MinValue) : _desc ? -_d![i] : _d![i];
                        }

                        Array.Sort(k, idx);
                        Stabilize(k, idx);
                        return true;
                    }

                case Kind.Decimal:
                    {
                        var k = new decimal[n];
                        for (int j = 0; j < n; j++)
                        {
                            int i = idx[j];
                            k[j] = _null[i] ? (_desc ? decimal.MaxValue : decimal.MinValue) : _desc ? -_m![i] : _m![i];
                        }

                        Array.Sort(k, idx);
                        Stabilize(k, idx);
                        return true;
                    }

                default:
                    return false;
            }
        }

        private static void Stabilize<T>(T[] keys, int[] idx) where T : IEquatable<T>
        {
            int start = 0;
            for (int j = 1; j <= keys.Length; j++)
            {
                if (j < keys.Length && keys[j].Equals(keys[start]))
                {
                    continue;
                }

                if (j - start > 1)
                {
                    Array.Sort(idx, start, j - start);
                }

                start = j;
            }
        }

        public int Compare(int a, int b)
        {
            bool na = _null[a];
            bool nb = _null[b];
            int r;
            if (na || nb)
            {
                r = na == nb ? 0 : na ? -1 : 1;
            }
            else
            {
                r = _kind switch
                {
                    Kind.Long or Kind.Rank => _l![a].CompareTo(_l[b]),
                    Kind.Double => _d![a].CompareTo(_d[b]),
                    Kind.Decimal => _m![a].CompareTo(_m[b]),
                    _ => CompareValues(_o![a], _o[b]),
                };
            }

            return _desc ? -r : r;
        }
    }
}
