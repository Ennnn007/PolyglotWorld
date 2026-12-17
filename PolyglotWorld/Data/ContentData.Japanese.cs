using PolyglotWorld.Models;
using static PolyglotWorld.Data.Qb;
using static PolyglotWorld.Models.CourseLevel;

namespace PolyglotWorld.Data;

public static partial class ContentData
{
    private static IEnumerable<CourseDef> Japanese()
    {
        yield return Crs("ja", Beginner, "Japanese for Beginners", "Greetings, numbers and food in Japanese (hiragana).",
            Les("Greetings あいさつ",
                "こんにちは = hello (daytime)\nおはようございます = good morning\nありがとう = thank you\nさようなら = goodbye\nわたしは ... です = I am ...",
                MC("What does こんにちは mean?", "Hello", "Good night", "Thank you", "Goodbye"),
                MC("How do you say 'thank you' in Japanese?", "ありがとう", "さようなら", "すみません", "おはよう"),
                Li("おはようございます。", "Listen. Which greeting is this?", "Good morning", "Good evening", "Good night", "Good afternoon"),
                Li("わたしはたなかです。", "Listen. What is the speaker's name?", "Tanaka", "Suzuki", "Sato", "Yamada"),
                Wr("Write 'thank you' in Japanese (hiragana).", "ありがとう|ありがとうございます"),
                Sp("Say 'Good morning' politely in Japanese.", "おはようございます")),
            Les("Numbers & Food 数字と食べ物",
                "いち 1, に 2, さん 3, よん 4, ご 5 ... じゅう 10\nみず = water, おちゃ = tea, りんご = apple, ごはん = rice\n〜をください = please give me ...",
                MC("What does みず mean?", "Water", "Fire", "Tea", "Rice"),
                MC("What number is さん?", "3", "2", "4", "5"),
                Li("りんごをふたつください。", "Listen. What does the speaker want?", "Two apples", "Three apples", "Two oranges", "One apple"),
                Li("わたしはおちゃがすきです。", "Listen. What does the speaker like?", "Tea", "Coffee", "Water", "Milk"),
                Wr("Write 'water' in Japanese (hiragana).", "みず|水"),
                Sp("Say 'Please give me water.' in Japanese.", "みずをください|水をください")));

        yield return Crs("ja", Intermediate, "Japanese Intermediate", "Transport, hobbies and the past tense in Japanese.",
            Les("Station & Transport 駅",
                "えき = station, でんしゃ = train, きっぷ = ticket\nえきはどこですか = Where is the station?\nいくらですか = How much is it?",
                MC("What does えきはどこですか mean?", "Where is the station?", "What time is the train?", "Is this the station?", "How far is the station?"),
                MC("Which word means 'ticket'?", "きっぷ", "くるま", "かさ", "ほん"),
                Li("つぎのでんしゃは10じにきます。", "Listen. When does the next train come?", "At 10:00", "At 9:00", "At 11:00", "At 12:00"),
                Li("とうきょうえきまでいくらですか。", "Listen. What does the speaker ask?", "The fare to Tokyo Station", "The time to Tokyo Station", "The way to Tokyo Station", "The platform number"),
                Wr("Write 'station' in Japanese (hiragana).", "えき|駅"),
                Sp("Say 'Where is the station?' in Japanese.", "えきはどこですか|駅はどこですか")),
            Les("Hobbies & Past Tense 趣味",
                "しゅみ = hobby, えいが = movie, りょうり = cooking\nPolite past: たべます - たべました (ate), みます - みました (watched)\nきのう = yesterday, しゅうまつ = weekend",
                MC("What does きのう、えいがをみました mean?", "I watched a movie yesterday.", "I will watch a movie tomorrow.", "I watch movies every day.", "I do not like movies."),
                MC("Which is the polite past form of たべます?", "たべました", "たべません", "たべて", "たべる"),
                Li("しゅうまつはともだちとサッカーをしました。", "Listen. What did the speaker do on the weekend?", "Played soccer with a friend", "Watched soccer on TV", "Studied", "Cooked dinner"),
                Li("わたしのしゅみはりょうりです。", "Listen. What is the speaker's hobby?", "Cooking", "Reading", "Swimming", "Painting"),
                Wr("Write 'I watched a movie' in Japanese (polite past).", "えいがをみました|映画を見ました|えいがを見ました"),
                Sp("Say 'I ate sushi yesterday.' in Japanese.", "きのうすしをたべました|昨日寿司を食べました|昨日すしを食べました|きのうおすしをたべました")));

        yield return Crs("ja", Advanced, "Japanese Advanced", "Business keigo and conditional expressions in Japanese.",
            Les("Business Japanese 敬語",
                "Humble (謙譲語): いく → まいります, いう → もうします\nRespectful (尊敬語): いく → いらっしゃいます\nおつかれさまでした = thank you for your hard work\nよろしくおねがいいたします = I look forward to working with you",
                MC("Which is the humble form (謙譲語) of 'to go'?", "まいります", "いらっしゃいます", "いきなさい", "いく"),
                MC("Which expression is the most suitable to say 'Thank you for your hard work' to a colleague?", "おつかれさまでした", "ごくろうさま", "ありがとう", "おつかれ"),
                Li("ただいま、ぶちょうはかいぎちゅうでございます。", "Listen. What is the speaker saying?", "The manager is in a meeting.", "The manager is on holiday.", "The manager has left.", "The manager is sick."),
                Li("あしたのかいぎはごごさんじからでございます。", "Listen. When does tomorrow's meeting start?", "3 pm", "3 am", "2 pm", "5 pm"),
                Wr("Complete: ありがとう____。 (very polite 'thank you')", "ございます"),
                Sp("Read aloud: よろしくおねがいいたします。", "よろしくおねがいいたします|よろしくお願いいたします|よろしくお願い致します")),
            Les("Opinions & Conditionals 条件",
                "〜ば = if (conditional): あめがふれば = if it rains\n〜たら = if / when: じかんがあったら = if I have time\n〜に きょうみが あります = I am interested in ...\n〜ことができます = can do ...",
                MC("What does 雨が降れば、試合は中止になります mean?", "If it rains, the game will be cancelled.", "Because it rained, the game was held.", "Although it rains, the game continues.", "The game was cancelled yesterday."),
                MC("Which particle completes: 私は日本語____勉強しています。", "を", "が", "に", "で"),
                Li("もしじかんがあれば、いっしょにいきませんか。", "Listen. What is the speaker suggesting?", "Going together if there is time", "Going alone", "Staying at home", "Going tomorrow no matter what"),
                Li("わたしは、にほんのぶんかにきょうみがあります。", "Listen. What is the speaker interested in?", "Japanese culture", "Japanese food", "Japanese cars", "Japanese music"),
                Wr("Complete (hiragana): にほんごをはなす____ができます。", "こと"),
                Sp("Read aloud: もっとにほんごがじょうずになりたいです。", "もっとにほんごがじょうずになりたいです|もっと日本語が上手になりたいです|もっと日本語がじょうずになりたいです")));
    }
}
