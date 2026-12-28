using PlotExpansion.Core;

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static void TestS07Batch()
        {
            Section("S-07 批量上缴回归");
            var dust = new object();
            var pill = new object();
            var other = new object();
            string Id(object item) => item == dust ? "dream_dust" : item == pill ? "fanta_pill" : "cup_noodle";
            foreach (var row in new[] {
                (new[] { dust, dust, pill }, true, "both", 2),
                (new[] { dust }, true, "dust", 1),
                (new[] { pill }, true, "pill", 1),
                (new[] { other }, true, "ordinary", 1),
                (new[] { dust, pill }, false, "ordinary", 2)
            })
            {
                var batch = new S07Batch<object>();
                Check("确认 " + row.Item3, true, batch.Run(row.Item1, Id));
                Check("按已收且去重的物品计数", row.Item4, batch.Taken);
                Check("成功响应", row.Item3, batch.Feedback(row.Item2));
                Check("响应只取一次", null, batch.Feedback(row.Item2));
            }
            var partial = new S07Batch<object>();
            int calls = 0;
            bool reentry = true;
            partial.Run(new[] { dust, pill, other }, item => {
                calls++;
                reentry = partial.Run(new[] { other }, Id);
                return item == pill ? null : Id(item);
            });
            Check("重复回调被拒绝", false, reentry);
            Check("部分失败后停止处理剩余项", 2, calls);
            Check("只记录实际成功项", 1, partial.Taken);
            Check("部分失败已标记", true, partial.Failed);
            Check("批次不会重新扣物", false, partial.Run(new[] { dust }, Id));
            Check("部分失败无成功响应", null, partial.Feedback(true));
        }
    }
}
