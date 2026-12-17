using PolyglotWorld.Models;
using static PolyglotWorld.Data.Qb;
using static PolyglotWorld.Models.CourseLevel;

namespace PolyglotWorld.Data;

public static partial class ContentData
{
    private static IEnumerable<CourseDef> Malay()
    {
        yield return Crs("ms", Beginner, "Malay for Beginners", "Greetings, introductions, numbers and food in Bahasa Melayu.",
            Les("Greetings & Introductions",
                "Selamat pagi = good morning, Selamat malam = good night\nApa khabar? = How are you?\nNama saya ... = My name is ...\nTerima kasih = thank you, Jumpa lagi = see you again",
                MC("What does 'Selamat pagi' mean?", "Good morning", "Good night", "Goodbye", "Thank you"),
                MC("How do you say 'thank you' in Malay?", "Terima kasih", "Selamat tinggal", "Maaf", "Apa khabar"),
                Li("Nama saya Aminah.", "Listen. What is the speaker's name?", "Aminah", "Aisyah", "Alia", "Amira"),
                Li("Terima kasih, jumpa lagi.", "Listen. What does the speaker say?", "Thank you, see you again.", "Good morning, how are you?", "Sorry, goodbye.", "Welcome, please sit down."),
                Wr("Write 'Good night' in Malay.", "Selamat malam"),
                Sp("Say 'How are you?' in Malay.", "Apa khabar|Apa kabar")),
            Les("Numbers & Food",
                "satu 1, dua 2, tiga 3, empat 4, lima 5 ... sepuluh 10\nnasi = rice, air = water, teh = tea, roti = bread, telur = egg\nSaya mahu ... = I want ...",
                MC("What does 'tiga' mean?", "3", "2", "4", "10"),
                MC("What does 'nasi' mean?", "Rice", "Water", "Fish", "Egg"),
                Li("Saya mahu dua keping roti.", "Listen. What does the speaker want?", "Two slices of bread", "Two eggs", "Three slices of bread", "A cup of tea"),
                Li("Saya suka minum teh.", "Listen. What does the speaker like to drink?", "Tea", "Coffee", "Milk", "Juice"),
                Wr("Write 'water' in Malay.", "air"),
                Sp("Say 'I want to eat rice.' in Malay.", "Saya mahu makan nasi|Saya nak makan nasi")));

        yield return Crs("ms", Intermediate, "Malay Intermediate", "Shopping and directions in Bahasa Melayu.",
            Les("Shopping & Prices",
                "Berapa harganya? = How much is it?\nmahal = expensive, murah = cheap\nBoleh kurang sikit? = Can you lower the price a bit?",
                MC("What does 'Berapa harganya?' mean?", "How much is it?", "Where is it?", "What is it?", "Who is it?"),
                MC("What does 'mahal' mean?", "Expensive", "Cheap", "Big", "Small"),
                Li("Baju ini harganya dua puluh ringgit.", "Listen. How much is the shirt?", "RM20", "RM12", "RM30", "RM200"),
                Li("Boleh kurang sikit?", "Listen. What does the speaker ask?", "A lower price", "A bigger size", "Another colour", "A bag"),
                Wr("Write 'cheap' in Malay.", "murah"),
                Sp("Say 'It is too expensive.' in Malay.", "Terlalu mahal|Ini terlalu mahal|Mahal sangat")),
            Les("Directions",
                "belok kiri = turn left, belok kanan = turn right, jalan terus = go straight\nDi mana ...? = Where is ...?\nbersebelahan dengan = next to, bertentangan dengan = opposite",
                MC("What does 'belok kiri' mean?", "Turn left", "Turn right", "Go straight", "Stop"),
                MC("What does 'Di mana tandas?' ask?", "Where is the toilet?", "Where is the shop?", "Where is the bus?", "Where is the bank?"),
                Li("Jalan terus, kemudian belok kanan.", "Listen. How do you get there?", "Go straight, then turn right", "Turn left, then go straight", "Turn back", "Take a bus"),
                Li("Bank itu bersebelahan dengan pasar raya.", "Listen. Where is the bank?", "Next to the supermarket", "Opposite the supermarket", "Behind the school", "Inside the mall"),
                Wr("Write the Malay word for 'straight' in 'go straight'.", "terus|lurus"),
                Sp("Say 'Where is the bus stop?' in Malay.", "Di mana perhentian bas")));

        yield return Crs("ms", Advanced, "Malay Advanced", "Formal and business Malay, and proverbs (peribahasa).",
            Les("Formal & Business Malay",
                "mesyuarat = meeting, gaji = salary, syarikat = company, cuti = leave\nDimaklumkan bahawa ... = Please be informed that ...\nTerima kasih atas kerjasama anda. = Thank you for your cooperation.",
                MC("Which word means 'meeting'?", "mesyuarat", "pejabat", "gaji", "cuti"),
                MC("Which phrase is a formal way to say 'Please be informed that'?", "Dimaklumkan bahawa", "Bagitau je", "Eh, dengar sini", "Tahu tak"),
                Li("Mesyuarat akan diadakan pada hari Isnin jam sepuluh pagi.", "Listen. When is the meeting?", "Monday at 10 am", "Tuesday at 10 am", "Monday at 10 pm", "Friday at 9 am"),
                Li("Syarikat kami komited untuk meningkatkan kualiti perkhidmatan.", "Listen. What is the company committed to?", "Improving service quality", "Cutting prices", "Hiring more staff", "Closing branches"),
                Wr("Write 'salary' in Malay.", "gaji"),
                Sp("Read aloud: Terima kasih atas kerjasama anda.", "Terima kasih atas kerjasama anda")),
            Les("Peribahasa (Proverbs)",
                "Bersatu teguh, bercerai roboh = united we stand, divided we fall\nSedikit demi sedikit, lama-lama menjadi bukit = little by little, a hill is formed\nBerat sama dipikul, ringan sama dijinjing = share the burdens and the joys",
                MC("What does 'Alah bisa tegal biasa' teach?", "Habit overcomes difficulty", "Poison is dangerous", "Snakes are common", "Always be careful"),
                MC("'Bagai kucing dengan anjing' describes...", "People who always quarrel", "Best friends", "A big family", "A quiet couple"),
                Li("Sedikit demi sedikit, lama-lama menjadi bukit.", "Listen. What is the meaning of this proverb?", "Small efforts add up over time", "Hills are difficult to climb", "Work as fast as you can", "Rest often"),
                Li("Berat sama dipikul, ringan sama dijinjing.", "Listen. What does it teach?", "Share both burdens and joys together", "Carry only light things", "Work alone", "Avoid heavy work"),
                Wr("Complete the proverb: Bersatu teguh, bercerai ____.", "roboh"),
                Sp("Read aloud: Di mana ada kemahuan, di situ ada jalan.", "Di mana ada kemahuan, di situ ada jalan")));
    }
}
