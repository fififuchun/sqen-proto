using System;

namespace Sqen
{
    /// <summary>次の攻撃に乗るバフ。使った順番に関係なく 基礎→加算→乗算→連続発動 で計算する。</summary>
    public sealed class AttackBuff
    {
        // 1.1 倍などでも切り捨てがずれないよう decimal で持つ
        decimal multiplier = 1m;

        public int Addition { get; private set; }
        public decimal Multiplier => multiplier;
        public int RepeatCount { get; private set; } = 1;
        public bool HasRepeat => RepeatCount > 1;

        public void Add(int amount) => Addition += amount;
        public void Multiply(float rate) => multiplier *= (decimal)rate;
        public void SetRepeat(int count) => RepeatCount = count;

        /// <summary>1発ごとに切り捨ててから回数をかける。</summary>
        public int Calculate(int baseDamage) =>
            (int)Math.Floor((baseDamage + Addition) * multiplier) * RepeatCount;

        public void Clear()
        {
            Addition = 0;
            multiplier = 1m;
            RepeatCount = 1;
        }
    }
}
