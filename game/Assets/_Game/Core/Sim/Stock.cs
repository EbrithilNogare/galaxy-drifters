using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>A heap of resources by id (the cargo, the salvage): a fixed list of ids, an amount for each. Plain data inside a component, so it hashes and shows in the state.</summary>
    public sealed class Stock
    {
        readonly string[] ids;
        readonly int[] amounts;

        public Stock(string[] ids)
        {
            this.ids = ids;
            amounts = new int[ids.Length];
        }

        public int Count => ids.Length;
        public string IdAt(int i) => ids[i];
        public int AmountAt(int i) => amounts[i];

        public int Total
        {
            get { var t = 0; foreach (var a in amounts) t += a; return t; }
        }

        /// <summary>How many of that id (0 when it is not in the list).</summary>
        public int Of(string id)
        {
            var i = System.Array.IndexOf(ids, id);
            return i < 0 ? 0 : amounts[i];
        }

        public void Add(string id, int n)
        {
            var i = System.Array.IndexOf(ids, id);
            if (i < 0) throw new System.ArgumentException($"no \"{id}\" in this stock");
            amounts[i] += n;
        }

        public void Clear() => System.Array.Clear(amounts, 0, amounts.Length);

        public ulong Hash(ulong h)
        {
            foreach (var a in amounts) h = SimHash.Mix(h, (ulong)(uint)a);
            return h;
        }

        public Json Describe()
        {
            var o = Json.Obj();
            for (int i = 0; i < ids.Length; i++) if (amounts[i] > 0) o.Add(ids[i], Json.Of(amounts[i]));
            return o;
        }
    }
}
