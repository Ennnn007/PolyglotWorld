using PolyglotWorld.Models;
using static PolyglotWorld.Data.Qb;
using static PolyglotWorld.Models.CourseLevel;

namespace PolyglotWorld.Data;

public static partial class ContentData
{
    private static IEnumerable<CourseDef> Korean()
    {
        yield return Crs("ko", Beginner, "Korean for Beginners", "Greetings, numbers and food in Korean (Hangul).",
            Les("Greetings 인사",
                "안녕하세요 = hello\n감사합니다 = thank you\n안녕히 가세요 = goodbye (to the person leaving)\n안녕히 계세요 = goodbye (to the person staying)\n저는 ...예요 = I am ...",
                MC("What does 안녕하세요 mean?", "Hello", "Goodbye", "Thank you", "Sorry"),
                MC("How do you say 'thank you' in Korean?", "감사합니다", "안녕히 가세요", "죄송합니다", "안녕하세요"),
                Li("안녕하세요, 저는 민수예요.", "Listen. What is the speaker's name?", "Minsu", "Jisoo", "Hana", "Junho"),
                Li("감사합니다. 안녕히 계세요.", "Listen. What does the speaker say?", "Thank you. Goodbye.", "Hello. Nice to meet you.", "Sorry. See you tomorrow.", "Good morning. Welcome."),
                Wr("Write 'thank you' in Korean (Hangul).", "감사합니다|고맙습니다"),
                Sp("Say 'Hello' in Korean.", "안녕하세요")),
            Les("Numbers & Food 숫자와 음식",
                "일 1, 이 2, 삼 3, 사 4, 오 5 ... 십 10\n물 = water, 밥 = rice, 김치 = kimchi, 차 = tea\n〜 주세요 = please give me ...",
                MC("What does 물 mean?", "Water", "Rice", "Tea", "Milk"),
                MC("What number is 삼 (sam)?", "3", "2", "4", "5"),
                Li("물 주세요.", "Listen. What does the speaker want?", "Water", "Rice", "Tea", "A menu"),
                Li("저는 김치를 좋아해요.", "Listen. What does the speaker like?", "Kimchi", "Bibimbap", "Noodles", "Fruit"),
                Wr("Write 'rice' in Korean (Hangul).", "밥"),
                Sp("Say 'Please give me water.' in Korean.", "물 주세요|물 좀 주세요")));

        yield return Crs("ko", Intermediate, "Korean Intermediate", "Shopping, the past tense and plans in Korean.",
            Les("Shopping 쇼핑",
                "얼마예요? = How much is it?\n비싸요 = expensive, 싸요 = cheap\n할인 = discount\n조금 더 싸게 해 주세요 = Please make it a bit cheaper.",
                MC("What does 얼마예요? mean?", "How much is it?", "Where is it?", "What is it?", "Who is it?"),
                MC("Which word means 'discount'?", "할인", "포장", "영수증", "가격"),
                Li("이 가방은 오만 원이에요.", "Listen. How much is the bag?", "50,000 won", "5,000 won", "15,000 won", "500,000 won"),
                Li("조금 더 싸게 해 주세요.", "Listen. What is the speaker asking?", "A cheaper price", "A bigger size", "A different colour", "A receipt"),
                Wr("Write 'How much is it?' in Korean (Hangul).", "얼마예요|얼마에요|얼마입니까"),
                Sp("Say 'It is too expensive.' in Korean.", "너무 비싸요")),
            Les("Past & Plans 과거와 계획",
                "Past: 먹어요 → 먹었어요 (ate), 봐요 → 봤어요 (watched)\nFuture: 갈 거예요 = will go\n어제 = yesterday, 내일 = tomorrow, 주말 = weekend",
                MC("What does 어제 영화를 봤어요 mean?", "I watched a movie yesterday.", "I will watch a movie tomorrow.", "I am watching a movie now.", "I never watch movies."),
                MC("Which is the past tense of 먹어요?", "먹었어요", "먹을 거예요", "먹고 있어요", "먹지 않아요"),
                Li("주말에 친구를 만났어요.", "Listen. What did the speaker do on the weekend?", "Met a friend", "Went hiking", "Studied", "Slept all day"),
                Li("내일 부산에 갈 거예요.", "Listen. What will the speaker do tomorrow?", "Go to Busan", "Go to Seoul", "Stay at home", "Go to Jeju"),
                Wr("Write 'I ate' in Korean (polite past of 먹다).", "먹었어요|먹었습니다"),
                Sp("Say 'I met a friend yesterday.' in Korean.", "어제 친구를 만났어요")));

        yield return Crs("ko", Advanced, "Korean Advanced", "Honorifics and expressing opinions in Korean.",
            Les("Honorifics 존댓말",
                "Honorific verbs: 먹다 → 드시다, 자다 → 주무시다, 있다 → 계시다\nFormal endings: 〜ㅂ니다 / 〜습니다 / 〜십니까?\n만나서 반갑습니다 = Nice to meet you.",
                MC("Which is the honorific form of 먹다 (to eat)?", "드시다", "먹어요", "주무시다", "계시다"),
                MC("Which sentence is the most respectful?", "선생님, 어디에 가십니까?", "야, 어디 가?", "어디 가요?", "어디 가냐?"),
                Li("사장님은 지금 회의 중이십니다.", "Listen. What is being said?", "The president is in a meeting now.", "The president has left.", "The president is at lunch.", "The president is on a trip."),
                Li("회의는 내일 오후 세 시에 시작합니다.", "Listen. When does the meeting start?", "Tomorrow at 3 pm", "Today at 3 pm", "Tomorrow at 9 am", "Tomorrow at 5 pm"),
                Wr("Write the honorific form of 자다 (to sleep) in dictionary form.", "주무시다"),
                Sp("Read aloud: 만나서 반갑습니다.", "만나서 반갑습니다")),
            Les("Opinions 의견",
                "제 생각에는 ... = In my opinion ...\n반면에 = on the other hand, 예를 들어 = for example, 그래서 = so\n비록 〜지만 = although ...",
                MC("What does 제 생각에는 이 계획이 좋은 것 같아요 mean?", "I think this plan seems good.", "I made this plan.", "This plan is bad.", "I do not know the plan."),
                MC("Which expression means 'on the other hand'?", "반면에", "그래서", "예를 들어", "결국"),
                Li("비록 어렵지만 포기하지 않을 거예요.", "Listen. What does the speaker mean?", "They will not give up although it is hard.", "They will give up because it is hard.", "It is very easy.", "They already finished."),
                Li("환경 보호는 우리 모두의 책임이라고 생각합니다.", "Listen. What is the speaker's opinion?", "Protecting the environment is everyone's responsibility.", "Protecting the environment is only the government's job.", "The environment does not matter.", "Protecting the environment is too expensive."),
                Wr("Complete: 제 ____에는 그 계획이 좋아요. (the word for 'thought / opinion', Hangul)", "생각"),
                Sp("Read aloud: 저는 한국 문화에 관심이 많습니다.", "저는 한국 문화에 관심이 많습니다")));
    }
}
