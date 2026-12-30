using System;
using System.Collections.Generic;

namespace Sqen
{
    /// <summary>主人公が受けるダメージの軽減と無効。軽減は乗算で重なる。</summary>
    public sealed class DamageGuard
    {
        sealed class Status
        {
            public decimal Multiplier;
            public int NullifyCount;
            public int Turns;
        }

        readonly List<Status> statuses = new();

        public decimal Multiplier
        {
            get
            {
                decimal result = 1m;
                foreach (Status status in statuses) result *= status.Multiplier;
                return result;
            }
        }

        public int NullifyCount
        {
            get
            {
                int result = 0;
                foreach (Status status in statuses) result += status.NullifyCount;
                return result;
            }
        }

        public void AddReduction(float multiplier, int turns) =>
            statuses.Add(new Status { Multiplier = (decimal)multiplier, Turns = turns });

        public void AddNullify(int count, int turns) =>
            statuses.Add(new Status { Multiplier = 1m, NullifyCount = count, Turns = turns });

        /// <summary>軽減後のダメージを返す。無効が残っていれば1回分を使って 0 にする。</summary>
        public int Absorb(int damage)
        {
            if (damage <= 0) return 0;
            Status nullify = statuses.Find(s => s.NullifyCount > 0);
            if (nullify != null)
            {
                nullify.NullifyCount--;
                return 0;
            }
            return (int)Math.Floor(damage * Multiplier);
        }

        public void EndTurn()
        {
            foreach (Status status in statuses) status.Turns--;
            statuses.RemoveAll(s => s.Turns <= 0);
        }
    }
}
