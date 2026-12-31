namespace PlotExpansion
{
    // Selected lines from dialogue 1dabe84. Unconfirmed variants retain their IDs.
    internal static class FridayText
    {
        internal static string[] Resolve(string id,int rank)
        {
            string text;
            switch(id)
            {
                case "[LEN-FRI-NIGHT-MAIN]": text=@"还记得上次我来找你买咖啡因药片吗？〈换句〉那天夜里还真碰上了几个闹事的。〈换句〉多亏了你的药片，我没打瞌睡，把他们逮了个正着。"; break;
                case "[LEN-FRI-NIGHT-SHORT]": text=@"还有上次值夜班抓到的那几个闹事的，也给我记了一功。"; break;
                case "[LEN-FRI-BATTERY-SHORT]": text=@"对了，上次幸好电棍换了电池，制止了几个抢劫的。"; break;
                case "[LEN-FRI-TURNIN-SHORT]": text=@"再加上你这段时间上缴的那些东西，差不多有500信用点，让我的业绩也好看多了。"; break;
                case "[LEN-FRI-PARTY-MAIN]": text=@"布歇警官退休派对的事，多亏了你。〈换句〉我刚进治安部那会儿，就是他带着我巡逻的。〈换句〉那老家伙成天念叨着，等退休了，一定要痛痛快快地吃顿烤肉。〈换句〉最后还是我在市场上挂了个委托，在下层区弄这么大一块肉可不容易。〈换句〉幸好有你帮忙。那老家伙走之前还跟上面引荐了我。"; break;
                case "[LEN-FRI-PARTY-SHORT]": text=@"还有给布歇警官办退休烧烤派对的事，多亏你帮我备齐了肉。"; break;
                case "[LEN-FRI-STABILITY-MAIN]": text=@"你猜怎么着？〈换句〉自从你这几天不卖武器，这片街区的治安一下子好了不少。〈换句〉上头还以为是我最近工作卖力。〈换句〉话说回来，治安部忙活了这么久……还不如你少做几天生意。"; break;
                case "[LEN-FRI-MERCHANT-MAIN-ALT]": text=@"还记得你举报的那个人吗？〈换句〉我们顺着他这条线查了一阵子。〈换句〉你还真没看走眼，这回缴获的违禁品可不少。"; break;
                case "[LEN-FRI-MERCHANT-SHORT-ALT]": text=@"你举报的那个人，我们也跟了一阵，缴获了不少违禁品。"; break;
                case "[LEN-FRI-RANK-W]": text=@"托你的福，上头给我升了一级。〈换句〉我现在可是 X 级治安官了。"; break;
                case "[LEN-FRI-RANK-G]": text=@"上头对我最近的工作挺满意。〈换句〉我现在已经是 X 级治安官了。"; break;
                case "[LEN-FRI-RANK-DOUBLE-W]": text=@"托你的福，上头一口气给我升了两级。〈换句〉我现在可是 X 级治安官了。"; break;
                case "[LEN-FRI-RANK-DOUBLE-G]": text=@"看来上头对我最近的工作相当满意。〈换句〉连升两级，我现在已经是 X 级治安官了。"; break;
                case "[LEN-FRI-RANK1-INFO]": text=@"现在我能提前看到治安部的盘查安排了。〈换句〉要是哪天轮到你这儿，我会提前告诉你的。〈换句〉当然，我相信你是个守法的好公民。"; break;
                case "[LEN-FRI-RANK1-INFO-G]": text=@"现在我能提前查阅盘查安排了。〈换句〉要是有人准备来查你的店，我会告诉你。〈换句〉至于剩下的，你得自己处理。"; break;
                case "[LEN-FRI-RANK2-INFO]": text=@"以后要是轮到你的店接受盘查，可以提前跟我打声招呼。〈换句〉我可以申请由我来负责。〈换句〉咱们认识这么久了，你店里什么情况，我还不清楚吗？〈换句〉到时候我过来转一圈就行。"; break;
                case "[LEN-FRI-RANK2-INFO-G]": text=@"以后要是担心治安部来盘查，可以来找我。〈换句〉我可以把这份差事揽过来。〈换句〉到时候，我就过来转一圈。〈换句〉你也别让我难做，把东西都藏好了。"; break;
                case "[LEN-FRI-RANK3-INFO]": text=@"你知道我们每次盘查都能收缴多少东西吗？〈换句〉有些东西最后也只能扔在仓库里吃灰。〈换句〉你要是有需要，我倒是可以给你留一些。〈换句〉不过，你得自己去垃圾场取。"; break;
                case "[LEN-FRI-RANK3-INFO-G]": text=@"我现在能接触到治安部收缴的那些东西了。〈换句〉里面偶尔也有些值钱的货。〈换句〉我想，你应该会感兴趣。"; break;
                case "[LEN-FRI-RANK4-INFO]": text=@"有件事，我本来不该跟你说的。〈换句〉现在有些档案，我能够亲自审查了。〈换句〉如果哪天你惹上了麻烦，我可以帮你处理掉一些对你不利的证据。〈换句〉不过，最好别让我为难。"; break;
                case "[LEN-FRI-RANK4-INFO-G]": text=@"治安部每天都要接收不少证据。〈换句〉少那么一两件，通常也没人会注意。〈换句〉……你明白我的意思吧？"; break;
                case "[LEN-FRI-RANK5-INFO]": text=@"以前只能给你弄些收缴来的东西。〈换句〉现在嘛……治安部自己的物资，我也能弄到一些。〈换句〉你要是有兴趣，我可以给你留一份。"; break;
                case "[LEN-FRI-RANK5-INFO-G]": text=@"我现在能接触到治安部内部的物资了。〈换句〉比那些收缴来的东西值钱得多。〈换句〉你要是有兴趣，可以来找我。"; break;
                case "[LEN-FRI-RECOVER-PRIOR]": text=@"以前为了弄到那些药，我答应过你一些超出我权限的事。〈换句〉以后恐怕不能再这么做了，希望你能理解。"; break;
                case "[LEN-FRI-RANK2-G-PRIOR]": text=@"以后要我替你安排盘查，直接跟我说一声就行。〈换句〉现在我有这个权限了。〈换句〉那些额外的东西……也不用准备了。"; break;
                case "[LEN-FRI-RANK2-GENERIC]": text=@"现在我可以直接申请负责你这家店的盘查了。〈换句〉有需要的话，提前跟我打声招呼。〈换句〉到时候我过来转一圈就行。"; break;
                case "[LEN-FRI-RANK3-G-PRIOR]": text=@"还记得之前你托我弄的那些收缴物资吗？〈换句〉以前我还得想办法绕过负责管这些东西的人。〈换句〉现在……负责的人就是我。"; break;
                case "[LEN-FRI-RANK3-W-PRIOR]": text=@"现在治安部收缴的物资，有些会经过我的手。〈换句〉你要是有兴趣，我可以给你留一些。"; break;
                case "[LEN-FRI-RANK3-GENERIC]": text=@"现在治安部收缴的物资，有些会经过我的手。〈换句〉你要是有兴趣，我可以给你留一些。"; break;
                case "[LEN-FRI-RANK4-G-PRIOR]": text=@"上回你托我处理证据，我还得绕个弯子。〈换句〉现在有些档案，我能够亲自审查了。〈换句〉以后会方便很多。"; break;
                case "[LEN-FRI-RANK4-W-PRIOR]": text=@"如果哪天惹上了麻烦，可以来找我。〈换句〉有些对你不利的证据，我现在有办法处理。"; break;
                case "[LEN-FRI-RANK5-G-PRIOR]": text=@"以前你托我弄治安部的物资，我还得另想办法。〈换句〉现在这事我自己就能办了。"; break;
                case "[LEN-FRI-RANK5-W-PRIOR]": text=@"现在我能经手一些治安部内部的物资了。〈换句〉你要是感兴趣，我可以替你留意一下。"; break;
                case "[LEN-FRI-RANK5-GENERIC]": text=@"现在我能经手一些治安部内部的物资了。〈换句〉你要是感兴趣，我可以替你留意一下。"; break;
                case "[LEN-FRI-PAIR12-W]": text=@"以后治安部要来盘查，我会提前告诉你的。〈换句〉你要是不放心，我还可以申请由我来负责。〈换句〉咱们认识这么久了，你店里什么情况，我还不清楚吗？〈换句〉到时候我过来转一圈就行。"; break;
                case "[LEN-FRI-PAIR12-G]": text=@"以后有人准备来盘查你的店，我会提前告诉你。〈换句〉有需要的话，我也可以把这份差事揽过来。〈换句〉到时候，我就过来转一圈。〈换句〉你也别让我难做，把东西都藏好了。"; break;
                case "[LEN-FRI-RANK2-BRIEF]": text=@"以后轮到你的店接受盘查，跟我说一声，我可以亲自来转一圈。"; break;
                case "[LEN-FRI-RANK2-BRIEF-G-PRIOR]": text=@"以后替你安排盘查，不用额外准备那些东西了。"; break;
                case "[LEN-FRI-RANK3-BRIEF]": text=@"收缴来的那些东西，你要是感兴趣，我可以给你弄一些。"; break;
                case "[LEN-FRI-RANK3-BRIEF-G-PRIOR]": text=@"以前你托我弄的那些收缴物资，现在归我管了。"; break;
                case "[LEN-FRI-RANK4-BRIEF]": text=@"要是哪天你惹上了麻烦，我可以帮你处理掉一些对你不利的证据。"; break;
                case "[LEN-FRI-RANK4-BRIEF-G-PRIOR]": text=@"现在有些档案归我审查，以后帮你处理证据就方便多了。"; break;
                default: return new[]{id};
            }
            return text.Replace(" X ", " "+rank+" ").Split(new[]{"〈换句〉"},System.StringSplitOptions.None);
        }
    }
}
