using PolyglotWorld.Models;
using static PolyglotWorld.Data.Qb;
using static PolyglotWorld.Models.CourseLevel;

namespace PolyglotWorld.Data;

public static partial class ContentData
{
    private static IEnumerable<CourseDef> French()
    {
        yield return Crs("fr", Beginner, "French for Beginners", "Greetings, numbers and family in French.",
            Les("Salutations (Greetings)",
                "Bonjour = hello, Bonsoir = good evening, Bonne nuit = good night\nMerci = thank you, Au revoir = goodbye\nJe m'appelle ... = My name is ...\nComment allez-vous ? = How are you?",
                MC("What does 'Bonjour' mean?", "Hello", "Goodbye", "Thank you", "Sorry"),
                MC("How do you say 'thank you' in French?", "Merci", "Au revoir", "Pardon", "Bonsoir"),
                Li("Bonjour, je m'appelle Marie.", "Listen. What is the speaker's name?", "Marie", "Sophie", "Julie", "Claire"),
                Li("Merci beaucoup, au revoir.", "Listen. What does the speaker say?", "Thank you very much, goodbye.", "Hello, how are you?", "Sorry, see you tomorrow.", "Good evening, welcome."),
                Wr("Write 'Good evening' in French.", "Bonsoir"),
                Sp("Say 'Hello, how are you?' in French.", "Bonjour, comment allez-vous|Bonjour, comment vas-tu|Bonjour, comment ça va|Salut, comment ça va")),
            Les("Numbers & Family",
                "un 1, deux 2, trois 3, quatre 4, cinq 5 ... dix 10\nmère = mother, père = father, frère = brother, sœur = sister\nJ'ai ... = I have ...",
                MC("What does 'trois' mean?", "3", "2", "4", "10"),
                MC("What does 'frère' mean?", "Brother", "Sister", "Father", "Uncle"),
                Li("J'ai deux sœurs.", "Listen. How many sisters does the speaker have?", "2", "1", "3", "4"),
                Li("Ma mère s'appelle Nadia.", "Listen. What is the mother's name?", "Nadia", "Nina", "Nora", "Nathalie"),
                Wr("Write the number 5 in French.", "cinq"),
                Sp("Say 'I have a brother.' in French.", "J'ai un frère")));

        yield return Crs("fr", Intermediate, "French Intermediate", "Café, shopping and the passé composé in French.",
            Les("Au café (At the café)",
                "Je voudrais ... = I would like ...\nC'est combien ? = How much is it?\nL'addition, s'il vous plaît = The bill, please\nun croissant, un jus d'orange, un café",
                MC("What does 'Je voudrais un café' mean?", "I would like a coffee.", "I have a coffee.", "I do not like coffee.", "Where is the café?"),
                MC("Which phrase means 'How much is it?'", "C'est combien ?", "Où est-ce ?", "Qui est-ce ?", "Quelle heure est-il ?"),
                Li("Je voudrais un croissant et un jus d'orange.", "Listen. What does the speaker order?", "A croissant and orange juice", "A baguette and coffee", "A croissant and tea", "Cake and juice"),
                Li("Cette robe coûte quarante euros.", "Listen. How much is the dress?", "40 euros", "14 euros", "50 euros", "400 euros"),
                Wr("Write 'the bill' in French.", "l'addition|addition"),
                Sp("Say 'How much is it?' in French.", "C'est combien|Combien ça coûte|Ça coûte combien")),
            Les("Le passé composé",
                "avoir + past participle: j'ai mangé, j'ai fini, nous avons regardé\nêtre + past participle (for aller, venir, partir...): je suis allé, elle est allée\nhier = yesterday, le week-end dernier = last weekend",
                MC("Which is the passé composé of 'manger' (je)?", "J'ai mangé", "Je mange", "Je mangeais", "Je mangerai"),
                MC("Which auxiliary verb does 'aller' use in the passé composé?", "être", "avoir", "faire", "aller"),
                Li("Hier soir, nous avons regardé un film.", "Listen. What did they do last night?", "Watched a film", "Went out dancing", "Cooked dinner", "Slept early"),
                Li("Elle est allée à Paris le week-end dernier.", "Listen. Where did she go?", "Paris", "Lyon", "Nice", "Marseille"),
                Wr("Write the passé composé of 'finir' for 'je'.", "j'ai fini"),
                Sp("Say 'Yesterday I ate a pizza.' in French.", "Hier, j'ai mangé une pizza")));

        yield return Crs("fr", Advanced, "French Advanced", "The subjunctive, formal French and expressions.",
            Les("Le subjonctif (The subjunctive)",
                "Il faut que + subjunctive: Il faut que tu viennes.\nVouloir que / Il est essentiel que / Bien que + subjunctive\nIrregular: être → que je sois, aller → que j'aille, pouvoir → que je puisse",
                MC("Complete: Il faut que tu ____ à l'heure. (venir)", "viennes", "viens", "viendras", "venais"),
                MC("Which sentence is correct?", "Je veux que tu sois heureux.", "Je veux que tu es heureux.", "Je veux que tu seras heureux.", "Je veux que tu étais heureux."),
                Li("Bien qu'il pleuve, nous allons sortir.", "Listen. What does the speaker mean?", "They will go out even though it is raining.", "They will stay home because of the rain.", "It will rain tomorrow.", "They went out yesterday."),
                Li("Il est essentiel que chacun donne son avis.", "Listen. What is essential?", "That everyone gives an opinion", "That nobody speaks", "That everyone leaves", "That the boss decides alone"),
                Wr("Complete: Il faut que je ____ au travail. (aller, subjunctive)", "aille"),
                Sp("Read aloud: Je souhaite que vous puissiez venir demain.", "Je souhaite que vous puissiez venir demain")),
            Les("Français formel & expressions",
                "avoir le cafard = to feel down\nCe n'est pas la fin du monde = It's not a disaster.\nPetit à petit, l'oiseau fait son nid = little by little, success is built\nVeuillez agréer, Monsieur, l'expression de mes salutations distinguées = formal letter closing",
                MC("What does 'avoir le cafard' mean?", "To feel sad / down", "To be very hungry", "To be angry", "To be in a hurry"),
                MC("Which is the most formal way to end a letter?", "Veuillez agréer, Monsieur, l'expression de mes salutations distinguées.", "Bisous !", "À plus !", "Ciao !"),
                Li("Ce n'est pas la fin du monde.", "Listen. What does the speaker mean?", "It's not a disaster.", "It is the end.", "It is far away.", "It is tomorrow."),
                Li("Je vous écris pour poser ma candidature au poste de directeur.", "Listen. Why is the speaker writing?", "To apply for a job", "To resign", "To complain", "To order a product"),
                Wr("Complete the saying: Petit à ____, l'oiseau fait son nid.", "petit"),
                Sp("Read aloud: Je vous remercie de votre compréhension.", "Je vous remercie de votre compréhension")));
    }
}
