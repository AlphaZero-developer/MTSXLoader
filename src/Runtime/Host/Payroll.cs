using System;
using System.Collections.Generic;
using Mgs.ModApi;

namespace Mgs.Host;

internal sealed partial class Company
{
    public BonusReview Review(int job, int below)
    {
        if (job < -1 || below < 1 || below > 100 || Snapshot() is not Budget budget
            || main.arrayCharactersScripts == null) return null;
        return new ReviewData(this, budget, job, below);
    }

    sealed class ReviewData : BonusReview
    {
        readonly Company owner;
        readonly Department target;
        readonly int job, below;
        readonly List<(characterScript Worker, float Motivation)> team = new();
        bool consumed;
        public override Budget Budget { get; }
        public override int Count => team.Count;
        public override float Mean { get; }
        public override float Lowest { get; }

        bool Eligible(characterScript e) => e && e.mS_ == owner.main && e.krank == 0
            && e.perks != null && e.perks.Length > 0 && (job < 0 || e.beruf == job)
            && e.s_motivation >= 0 && e.s_motivation < below && (!target.Valid || Matches(target, e));

        internal ReviewData(Company owner, Budget budget, int job, int below, Department target = default)
        {
            this.owner = owner;
            this.target = target;
            this.job = job;
            this.below = below;
            Budget = budget;
            double sum = 0;
            float min = 100;
            var ids = new HashSet<int>();
            foreach (var e in owner.main.arrayCharactersScripts)
            {
                if (!Eligible(e) || !ids.Add(e.myID)) continue;
                team.Add((e, e.s_motivation));
                min = Math.Min(min, e.s_motivation);
                sum += e.s_motivation;
            }
            Lowest = Count == 0 ? 0 : min;
            Mean = Count == 0 ? 0 : (float)(sum / Count);
        }

        public override bool TryAward(int boost, int cost, long reserve, long cap)
        {
            long total = (long)cost * Count;
            if (consumed || Count == 0 || boost < 1 || boost > 100 || cost <= 0
                || reserve < 0 || total > cap || Budget.Balance < total
                || Budget.Balance - total < reserve || !owner.CanPost(Budget, total, 4, false)
                || owner.main.arrayCharactersScripts == null) return false;
            var ids = new HashSet<int>();
            int i = 0;
            foreach (var e in owner.main.arrayCharactersScripts)
            {
                if (!Eligible(e) || !ids.Add(e.myID)) continue;
                if (i >= Count || e != team[i].Worker || e.s_motivation != team[i].Motivation)
                    return false;
                i++;
            }
            if (i != Count) return false;
            consumed = true;
            try
            {
                foreach (var member in team) member.Worker.AddMotivation(boost);
            }
            catch
            {
                foreach (var member in team)
                    if (member.Worker) member.Worker.s_motivation = member.Motivation;
                throw;
            }
            owner.main.Pay(total, (int)Expense.Payroll);
            return true;
        }
    }
}
