using System;
namespace PlotExpansion
{
    // Selected service lines from ea43d0e.
    internal static class ServiceLines
    {
        internal static string Text(string id)
        {
            switch(id)
            {
                case "LEN-BUY-LABEL": return "公民，伪造商品标签可不是个好习惯。";
                case "LEN-BUY-PURITY": return "这点纯度应该起不到作用，拿回去吧。";
                case "LEN-SERVICE-STASH": return "我总不能穿着这身制服，抱着一堆东西送到你店里来吧？〈换句〉你去垃圾场找找，看看有没有什么隐蔽的地方能放东西。〈换句〉找到了再来跟我说。";
                case "LEN-SERVICE-DONE": return "我明白了。";
                case "LEN-SERVICE-PICKUP": return "我明白了。下周一，记得去垃圾场取东西。";
                case "LEN-CHECK-REPLACE-W": return "公民，例行盘查。〈换句〉……〈换句〉嗯，没发现什么问题。〈换句〉感谢你配合治安部的工作。";
                case "LEN-CHECK-REPLACE-G": return "例行盘查。〈换句〉……〈换句〉我什么都没看见。〈换句〉你继续做你的生意吧。";
                case "LEN-SEIZED-FIRST": return "按规定，收缴的物品是不能随便交给别人的。〈换句〉不过，规定里也没说你不能在垃圾场捡到它们。〈换句〉下周一，记得去垃圾场取东西。";
                case "LEN-SUPPLY-FIRST": return "我明白了。下周一，记得去垃圾场取东西。〈换句〉记住，这些东西都是你自己在垃圾场捡到的。〈换句〉跟治安部没关系。";
                case "LEN-EVIDENCE-FIRST-W": return "我明白了。〈换句〉有些证据，确实需要再审查一下。〈换句〉毕竟，我们也不能冤枉一个守法的公民，对吧？";
                case "LEN-EVIDENCE-FIRST-G": return "我明白了。〈换句〉明晚以后，有些东西就不会再出现在你的档案里了。〈换句〉至于剩下的，你自己想办法。";
                case "LEN-EVIDENCE-NIGHT": return "伦警官帮你处理掉了部分不利证据，你的犯罪嫌疑度有所降低。";
                default: throw new ArgumentException(nameof(id));
            }
        }
        internal static Dialogue Chain(string id,string name,Dialogue next)
        {
            var lines=Text(id).Split('〈');
            for(int i=lines.Length-1;i>=0;i--)
                next=new Dialogue().SetText(name,lines[i].Replace("换句〉","")).SetNextDialogue(next);
            return next;
        }
    }
}
