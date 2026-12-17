using PolyglotWorld.Models;
using static PolyglotWorld.Data.Qb;
using static PolyglotWorld.Models.CourseLevel;

namespace PolyglotWorld.Data;

public static partial class ContentData
{
    private static IEnumerable<CourseDef> Chinese()
    {
        // same title as the existing demo course, so these lessons are added to it
        yield return Crs("zh", Beginner, "Chinese Basics: Hello 你好", "Greetings, numbers and family in Mandarin.",
            Les("Hello & Thank you 你好 谢谢",
                "你好 (nǐ hǎo) = hello\n谢谢 (xièxie) = thank you\n再见 (zàijiàn) = goodbye\n对不起 (duìbuqǐ) = sorry\n我叫小明 (wǒ jiào Xiǎo Míng) = my name is Xiao Ming",
                MC("What does 你好 mean?", "Hello", "Thank you", "Goodbye", "Sorry"),
                MC("How do you say 'thank you' in Chinese?", "谢谢", "再见", "对不起", "你好"),
                Li("你好,我叫小明。", "Listen. What is the speaker's name?", "Xiao Ming", "Xiao Hong", "Li Wei", "Wang Fang"),
                Li("谢谢你,再见!", "Listen. What does the speaker say?", "Thank you, goodbye!", "Hello, how are you?", "Sorry, see you tomorrow.", "Good morning!"),
                Wr("Write 'thank you' in Chinese characters.", "谢谢|謝謝"),
                Sp("Say 'hello' in Chinese.", "你好")),
            Les("Numbers & Family 数字和家人",
                "一 (1) 二 (2) 三 (3) 四 (4) 五 (5) 六 (6) 七 (7) 八 (8) 九 (9) 十 (10)\n爸爸 = father, 妈妈 = mother, 哥哥 = older brother, 姐姐 = older sister",
                MC("Which number is 三?", "3", "2", "5", "8"),
                MC("What does 妈妈 mean?", "Mother", "Father", "Sister", "Grandmother"),
                Li("我有两个哥哥。", "Listen. How many older brothers does the speaker have?", "2", "1", "3", "4"),
                Li("这是我的爸爸。", "Listen. Who is this?", "My father", "My mother", "My brother", "My teacher"),
                Wr("Write the number 5 in Chinese characters.", "五"),
                Sp("Say 'mom' in Chinese.", "妈妈|媽媽")));

        yield return Crs("zh", Intermediate, "Chinese Intermediate", "Shopping and asking for directions in Mandarin.",
            Les("Shopping 购物",
                "这个多少钱? = How much is this?\n太贵了 = too expensive\n可以便宜一点吗? = Can it be a bit cheaper?\n我想买 ... = I want to buy ...",
                MC("What does 这个多少钱? mean?", "How much is this?", "Where is this?", "What is this?", "Who is this?"),
                MC("Which phrase means 'too expensive'?", "太贵了", "太好了", "太大了", "太小了"),
                Li("我想买一件红色的衬衫。", "Listen. What does the speaker want to buy?", "A red shirt", "A blue shirt", "Red shoes", "A red hat"),
                Li("可以便宜一点吗?", "Listen. What is the speaker asking for?", "A lower price", "A bigger size", "Another colour", "A bag"),
                Wr("Write 'How much is it?' in Chinese.", "多少钱|这个多少钱|多少錢|這個多少錢"),
                Sp("Say 'It is too expensive.' in Chinese.", "太贵了|太貴了")),
            Les("Directions 问路",
                "左边 = left, 右边 = right, 一直走 = go straight, 对面 = opposite\n向左拐 = turn left, 向右拐 = turn right\n……在哪里? = Where is ...?",
                MC("What does 左边 mean?", "Left", "Right", "Straight", "Behind"),
                MC("What does 你知道地铁站在哪里吗? ask about?", "Where the metro station is", "What time the metro leaves", "How to buy a ticket", "The price of the metro"),
                Li("一直往前走,然后向右拐。", "Listen. How do you get there?", "Go straight, then turn right", "Turn left, then go straight", "Go back and turn right", "Take a taxi"),
                Li("银行在超市的对面。", "Listen. Where is the bank?", "Opposite the supermarket", "Next to the supermarket", "Behind the supermarket", "Inside the supermarket"),
                Wr("Write 'turn left' in Chinese.", "向左拐|左拐|往左拐|向左转|左转"),
                Sp("Say 'Where is the toilet?' in Chinese.", "厕所在哪里|洗手间在哪里|厕所在哪儿|洗手间在哪儿")));

        yield return Crs("zh", Advanced, "Chinese Advanced", "Business Chinese and four-character idioms (成语).",
            Les("Work & Business 工作",
                "谈判 = negotiate, 会议 = meeting, 预算 = budget, 项目 = project, 合作 = cooperate\n我们需要在月底之前完成这个项目。= We need to finish this project before the end of the month.",
                MC("Which word means 'to negotiate'?", "谈判", "面试", "辞职", "加班"),
                MC("What does 我们需要在月底之前完成这个项目 mean?", "We need to finish this project before the end of the month.", "We finished this project last month.", "This project will start at the end of the month.", "This project was cancelled."),
                Li("由于市场竞争激烈,公司决定调整销售策略。", "Listen. Why did the company change its strategy?", "Because competition is intense", "Because profits were very high", "Because many staff left", "Because of a new law"),
                Li("我希望下周能安排一次会议讨论预算。", "Listen. What does the speaker want?", "A meeting about the budget next week", "A holiday next week", "A new job", "A salary raise"),
                Wr("Write 'meeting' in Chinese (two characters).", "会议|會議"),
                Sp("Read aloud: 我希望我们可以合作愉快。", "我希望我们可以合作愉快")),
            Les("Idioms 成语",
                "一石二鸟 = kill two birds with one stone\n半途而废 = give up halfway\n一帆风顺 = smooth sailing\n千里之行,始于足下 = a journey of a thousand miles begins with a single step",
                MC("What does 一石二鸟 mean?", "Kill two birds with one stone", "Throw a stone at a bird", "Two birds in one nest", "A very heavy stone"),
                MC("Which idiom means 'to give up halfway'?", "半途而废", "画蛇添足", "一帆风顺", "守株待兔"),
                Li("他做事总是半途而废。", "Listen. What is said about him?", "He often gives up halfway", "He works very hard", "He is very lucky", "He always finishes early"),
                Li("祝你一帆风顺!", "Listen. What wish is expressed?", "Smooth sailing, all the best", "Good health", "Great wealth", "Happy birthday"),
                Wr("Complete the idiom: 一石二__ (one character)", "鸟|鳥"),
                Sp("Read aloud: 千里之行,始于足下。", "千里之行始于足下")));
    }
}
