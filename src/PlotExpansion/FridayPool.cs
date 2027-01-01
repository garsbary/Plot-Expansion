using System.Linq;
using PlotExpansion.Core;

namespace PlotExpansion
{
    // Approved pools from f2c16e3. Rebuild from the run and opening, never from live addiction.
    internal static class FridayPool
    {
        private static readonly (string Id,string Text)[] Lines={
            ("LEN-FRI-WARN-DAYS","过 X 天，治安部要来你的店盘查。"),
            ("LEN-FRI-WARN-DAYS-G","X 天后有人来查你的店，提前准备一下。"),
            ("LEN-FRI-WARN-TOMORROW-W","明天治安部要来你的店盘查。"),
            ("LEN-FRI-WARN-TOMORROW-G","明天有人来查你的店，提前准备一下。"),
            ("LEN-FRI-WARN-REPLACE-DAYS","X 天后的盘查由我负责，我会来你这儿简单转一圈。"),
            ("LEN-FRI-WARN-REPLACE-TOMORROW","明天的盘查由我负责，我会来你这儿简单转一圈。"),
            ("LEN-FRI-HELLO-W-A1","又见面了，公民。"),
            ("LEN-FRI-HELLO-W-A3","路过你这儿，顺便进来看看。"),
            ("LEN-FRI-HELLO-W-A5","巡逻到你这儿，正好歇歇脚。"),
            ("LEN-FRI-HELLO-W-B1","放轻松，今天是来照顾你生意的。"),
            ("LEN-FRI-HELLO-W-B2","怎么样？这周没给我们治安部添麻烦吧？"),
            ("LEN-FRI-HELLO-W-B3","我都快成你这儿的老顾客了。"),
            ("LEN-FRI-HELLO-W-C2","每周巡逻，倒是越来越期待走到你这儿了。"),
            ("LEN-FRI-HELLO-G-A1","又见面了。"),
            ("LEN-FRI-HELLO-G-A2","我来买点东西。"),
            ("LEN-FRI-HELLO-G-A3","今天有什么新货？"),
            ("LEN-FRI-HELLO-G-A4","老样子。"),
            ("LEN-FRI-HELLO-G-A5","正好路过，进来看看。"),
            ("LEN-FRI-HELLO-G-B2","这星期过得可真慢。"),
            ("LEN-FRI-HELLO-G-B5","总算到周五了。"),
            ("LEN-FRI-BUY-W-01","今天有什么吃的？有烟的话也来点。"),
            ("LEN-FRI-BUY-W-02","给我看看今天有什么吃的，顺便再备点急救用品。"),
            ("LEN-FRI-BUY-W-03","有烟吗？再给我拿点路上吃的。"),
            ("LEN-FRI-BUY-W-04","我得补充些急救用品，吃的也看看。"),
            ("LEN-FRI-BUY-W-05","老样子，吃的、烟，还有些急救用品。"),
            ("LEN-FRI-BUY-G1-A","给我看看今天有什么吃的。烟酒也来点，顺便拿些止痛药。"),
            ("LEN-FRI-BUY-G1-B","吃的、烟酒都看看。还有……止痛药，有吗？"),
            ("LEN-FRI-BUY-G1-C","有什么吃的？对了，我还得买点止痛药。"),
            ("LEN-FRI-BUY-G2-A","先给我看看你这儿的止痛药。吃的、烟酒也要。"),
            ("LEN-FRI-BUY-G2-B","还有止痛药吗？再给我拿些烟酒和吃的。"),
            ("LEN-FRI-BUY-G2-C","止痛药还有吧？……顺便看看你今天有什么别的货。"),
            ("LEN-FRI-BUY-G3-A","药呢？先把药拿给我看看。"),
            ("LEN-FRI-BUY-G3-B","先给我拿药。其他的东西待会儿再说。"),
            ("LEN-FRI-BUY-G3-C","……你知道我要什么。先拿药吧。"),
            ("LEN-FRI-LEAVE","行，我接着巡逻去了。"),
            ("LEN-FRI-LEAVE-W2","那就好。下周五见。"),
            ("LEN-FRI-LEAVE-W4","行，有事下次再说。"),
            ("LEN-FRI-LEAVE-W5","那我就不耽误你做生意了。"),
            ("LEN-FRI-LEAVE-G1","行，我走了。"),
            ("LEN-FRI-LEAVE-G2","下周五见。"),
            ("LEN-FRI-LEAVE-G3","……那就这样吧。"),
            ("LEN-FRI-LEAVE-G4","还有巡逻任务，我先走了。"),
        };

        internal static string Warning(string id,int days) =>
            Lines.First(x=>x.Id=="LEN-FRI-WARN-"+id).Text.Replace("X",days.ToString());

        internal static string Pick(string run,FridayReport r,string pool)
        {
            bool grey=r.Line==LunLines.Grey;
            string prefix="LEN-FRI-"+pool+"-"+(grey?"G":"W");
            if(grey && pool=="BUY") prefix+=System.Math.Max(1,r.Tier);
            var options=Lines.Where(x=>x.Id.StartsWith(prefix,System.StringComparison.Ordinal) ||
                (pool=="LEAVE" && !grey && x.Id=="LEN-FRI-LEAVE")).ToArray();
            uint seed=17;
            foreach(char ch in run+prefix) seed=unchecked(seed*31+ch);
            return options[(seed+(uint)(r.Day/7))%options.Length].Text;
        }
    }
}
